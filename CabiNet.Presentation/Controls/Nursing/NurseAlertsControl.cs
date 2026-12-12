using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using CabiNet.Business.Services;
using CabiNet.Models;
using CabiNet.Models.DTOs;
using CabiNet.Presentation.Infrastructure;

namespace CabiNet.Presentation.Controls.Nursing
{
    [ModulePage(
        "nursing.alerts.view",
        "Alertes patients",
        "Toutes les alertes générées par les constantes : prise en charge, clôture tracée, accès au suivi.",
        "Soins infirmiers")]
    public class NurseAlertsControl : UserControl, INavigatingModule
    {
        private readonly UserSession _session;
        private readonly NursingService _service = new NursingService();
        private readonly Timer _refresh = new Timer { Interval = 30000 };

        private readonly CheckBox _openOnly = new CheckBox();
        private readonly ComboBox _priority = new ComboBox();
        private readonly TextBox _search = new TextBox();
        private readonly DataGridView _grid = UiKit.Grid();
        private readonly TextBox _description = new TextBox();
        private readonly Label _summary = new Label();
        private Button _take, _close, _open;
        private List<NurseAlertRow> _rows = new List<NurseAlertRow>();

        public event EventHandler<ModuleNavigationEventArgs> NavigationRequested;

        public NurseAlertsControl(UserSession session)
        {
            _session = session ?? throw new ArgumentNullException("session");
            Dock = DockStyle.Fill;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9F);
            BuildUi();
            Load += (s, e) => { Reload(); _refresh.Start(); };
            _refresh.Tick += (s, e) => Reload();
        }

        private void BuildUi()
        {
            var filters = UiKit.Toolbar();
            _openOnly.Text = "Alertes ouvertes uniquement";
            _openOnly.Checked = true;
            _openOnly.AutoSize = true;
            _openOnly.Margin = new Padding(8, 12, 8, 0);
            _priority.DropDownStyle = ComboBoxStyle.DropDownList;
            _priority.Width = 130;
            _priority.Items.AddRange(new object[] { "Toutes", "Critique", "Élevée", "Moyenne", "Faible" });
            _priority.SelectedIndex = 0;
            _search.Width = 200;
            var refresh = UiKit.Button("↻ Actualiser", UiKit.ButtonKind.Secondary, 105);
            refresh.Click += (s, e) => Reload();
            filters.Controls.AddRange(new Control[]
            {
                _openOnly, UiKit.Caption("Priorité"), _priority, UiKit.Caption("Patient / alerte"), _search, refresh
            });
            _openOnly.CheckedChanged += (s, e) => Reload();
            _priority.SelectedIndexChanged += (s, e) => Reload();
            var searchTimer = new Timer { Interval = 350 };
            searchTimer.Tick += (s, e) => { searchTimer.Stop(); Reload(); };
            _search.TextChanged += (s, e) => { searchTimer.Stop(); searchTimer.Start(); };

            var actions = UiKit.Toolbar(DockStyle.Bottom);
            _take = UiKit.Button("Prendre en charge", UiKit.ButtonKind.Primary);
            _close = UiKit.Button("Clôturer (avec action réalisée)", UiKit.ButtonKind.Success);
            _open = UiKit.Button("Ouvrir le suivi du patient");
            actions.Controls.AddRange(new Control[] { _take, _close, _open });
            _take.Visible = _session.HasPermission("medical_alerts.review");
            _close.Visible = _session.HasPermission("medical_alerts.close");
            _take.Click += (s, e) => Take();
            _close.Click += (s, e) => CloseAlert();
            _open.Click += (s, e) => OpenFollowUp();

            _summary.Dock = DockStyle.Top;
            _summary.Height = 28;
            _summary.ForeColor = UiKit.Muted;
            _summary.TextAlign = ContentAlignment.MiddleLeft;

            _grid.Columns.Add(UiKit.Column("CreatedAt", "Date", 13, "dd/MM HH:mm"));
            _grid.Columns.Add(UiKit.Column("PatientName", "Patient", 18));
            _grid.Columns.Add(UiKit.Column("MedicalRecordNumber", "N° dossier", 12));
            _grid.Columns.Add(UiKit.Column("Title", "Alerte", 25));
            _grid.Columns.Add(UiKit.Column("PriorityLabel", "Priorité", 10));
            _grid.Columns.Add(UiKit.Column("StatusLabel", "Statut", 12));
            _grid.Columns.Add(UiKit.Column("ReviewedByName", "Suivie par", 14));
            _grid.CellFormatting += Grid_CellFormatting;
            _grid.SelectionChanged += (s, e) => UpdateSelection();
            _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) OpenFollowUp(); };

            _description.Dock = DockStyle.Bottom;
            _description.Height = 70;
            _description.Multiline = true;
            _description.ReadOnly = true;
            _description.BackColor = UiKit.Background;
            _description.BorderStyle = BorderStyle.None;
            _description.ScrollBars = ScrollBars.Vertical;

            Controls.Add(_grid);
            Controls.Add(_summary);
            Controls.Add(_description);
            Controls.Add(actions);
            Controls.Add(filters);
        }

        private string PriorityCode
        {
            get
            {
                switch (_priority.SelectedIndex)
                {
                    case 1: return "Critical";
                    case 2: return "High";
                    case 3: return "Medium";
                    case 4: return "Low";
                    default: return null;
                }
            }
        }

        private NurseAlertRow Selected
        {
            get { return _grid.CurrentRow == null ? null : _grid.CurrentRow.DataBoundItem as NurseAlertRow; }
        }

        private void Reload()
        {
            long? selected = Selected == null ? (long?)null : Selected.MedicalAlertId;
            try
            {
                _rows = _service.GetAlerts(_session.UserId, _openOnly.Checked, PriorityCode, _search.Text);
                _grid.DataSource = null;
                _grid.DataSource = _rows;

                _summary.Text = _rows.Count + " alerte(s)  •  " +
                    _rows.Count(r => r.Priority == "Critical" && r.Status != "Closed") + " critique(s) ouverte(s)  •  " +
                    _rows.Count(r => r.Status == "New") + " non prise(s) en charge  •  " +
                    _rows.Count(r => r.Status == "Reviewed" && r.ReviewedByUserId == _session.UserId) + " suivie(s) par vous";

                if (selected.HasValue)
                    foreach (DataGridViewRow row in _grid.Rows)
                        if (((NurseAlertRow)row.DataBoundItem).MedicalAlertId == selected.Value)
                        {
                            row.Selected = true;
                            _grid.CurrentCell = row.Cells[0];
                        }
            }
            catch (Exception ex)
            {
                _refresh.Stop();
                UiKit.ShowError(this, ex);
            }
            UpdateSelection();
        }

        private void UpdateSelection()
        {
            var a = Selected;
            _description.Text = a == null ? "" : a.Title + Environment.NewLine + a.Description;
            _take.Enabled = a != null && a.Status == "New";
            _close.Enabled = a != null && a.Status == "Reviewed" && a.ReviewedByUserId == _session.UserId;
            _open.Enabled = a != null;
        }

        private void Take()
        {
            var a = Selected;
            if (a == null) return;
            try
            {
                _service.TakeAlert(_session.UserId, a.MedicalAlertId);
                Reload();
            }
            catch (Exception ex)
            {
                UiKit.ShowError(this, ex);
            }
        }

        private void CloseAlert()
        {
            var a = Selected;
            if (a == null) return;
            string comment = UiKit.Prompt(this, "Clôturer l'alerte",
                "Action réalisée pour « " + a.Title + " » (" + a.PatientName + ") — sera tracée dans les notes de soins :", 500);
            if (comment == null) return;

            try
            {
                _service.CloseAlert(_session.UserId, a, comment);
                Reload();
            }
            catch (Exception ex)
            {
                UiKit.ShowError(this, ex);
            }
        }

        private void OpenFollowUp()
        {
            var a = Selected;
            if (a != null && NavigationRequested != null)
                NavigationRequested(this, new ModuleNavigationEventArgs("nursing.followup.view", a.PatientId));
        }

        private void Grid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = _grid.Rows[e.RowIndex].DataBoundItem as NurseAlertRow;
            if (row == null) return;

            string col = _grid.Columns[e.ColumnIndex].Name;
            if (col == "PriorityLabel")
            {
                e.CellStyle.BackColor = UiKit.LevelSoftColor(row.Priority);
                e.CellStyle.ForeColor = UiKit.LevelColor(row.Priority);
                e.CellStyle.Font = UiKit.BoldFont;
            }
            else if (col == "StatusLabel")
            {
                e.CellStyle.ForeColor = row.Status == "New" ? UiKit.Danger
                    : row.Status == "Reviewed" ? UiKit.Info : UiKit.Muted;
                e.CellStyle.Font = UiKit.BoldFont;
            }

            if (row.Status == "Closed")
                e.CellStyle.ForeColor = UiKit.Muted;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _refresh.Stop();
                _refresh.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
