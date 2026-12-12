using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using CabiNet.Business.Services;
using CabiNet.Models;
using CabiNet.Models.DTOs;
using CabiNet.Presentation.Infrastructure;

namespace CabiNet.Presentation.Controls.Reception
{
    [ModulePage(
        "patients.manage",
        "Gestion des patients",
        "Création, modification et archivage des dossiers administratifs des patients.",
        "Secrétariat")]
    public class PatientsManagementControl : UserControl, INavigatingModule
    {
        private readonly UserSession _session;
        private readonly PatientManagementService _service = new PatientManagementService();

        private readonly TextBox _search = new TextBox();
        private readonly CheckBox _archived = new CheckBox();
        private readonly DataGridView _grid = UiKit.Grid();
        private readonly Label _count = new Label();
        private Button _add, _edit, _archive, _book, _history;
        private List<PatientListRow> _rows = new List<PatientListRow>();

        public event EventHandler<ModuleNavigationEventArgs> NavigationRequested;

        public PatientsManagementControl(UserSession session)
        {
            _session = session ?? throw new ArgumentNullException("session");
            Dock = DockStyle.Fill;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9F);
            BuildUi();
            Load += (s, e) => Reload();
        }

        private void BuildUi()
        {
            var toolbar = UiKit.Toolbar();
            _search.Width = 260;
            _archived.Text = "Afficher les dossiers archivés";
            _archived.AutoSize = true;
            _archived.Margin = new Padding(12, 12, 4, 0);
            var refresh = UiKit.Button("↻ Actualiser", UiKit.ButtonKind.Secondary, 105);
            refresh.Click += (s, e) => Reload();
            toolbar.Controls.AddRange(new Control[]
            {
                UiKit.Caption("Rechercher (nom, n° dossier, téléphone, e-mail)"), _search, _archived, refresh
            });

            var searchTimer = new Timer { Interval = 350 };
            searchTimer.Tick += (s, e) => { searchTimer.Stop(); Reload(); };
            _search.TextChanged += (s, e) => { searchTimer.Stop(); searchTimer.Start(); };
            _archived.CheckedChanged += (s, e) => Reload();

            var actions = UiKit.Toolbar(DockStyle.Bottom);
            actions.Height = 48;
            _add = UiKit.Button("+ Nouveau patient", UiKit.ButtonKind.Primary);
            _edit = UiKit.Button("Modifier");
            _archive = UiKit.Button("Archiver", UiKit.ButtonKind.Danger);
            _book = UiKit.Button("Prendre rendez-vous", UiKit.ButtonKind.Success);
            _history = UiKit.Button("Rendez-vous du patient");
            actions.Controls.AddRange(new Control[] { _add, _edit, _archive, _book, _history });

            _add.Visible = _session.HasPermission(PatientManagementService.PermissionCreate);
            _edit.Visible = _session.HasPermission(PatientManagementService.PermissionEdit);
            _archive.Visible = _session.HasPermission(PatientManagementService.PermissionArchive);
            _book.Visible = _session.HasPermission(ReceptionAppointmentService.PermissionManage);

            _add.Click += (s, e) => OpenEditor(null);
            _edit.Click += (s, e) => EditSelected();
            _archive.Click += (s, e) => ToggleArchive();
            _book.Click += (s, e) =>
            {
                var r = Selected;
                if (r != null && NavigationRequested != null)
                    NavigationRequested(this, new ModuleNavigationEventArgs("reception_appointments.view", r.PatientId));
            };
            _history.Click += (s, e) => ShowAppointments();

            _count.Dock = DockStyle.Top;
            _count.Height = 28;
            _count.ForeColor = UiKit.Muted;
            _count.TextAlign = ContentAlignment.MiddleLeft;

            _grid.Columns.Add(UiKit.Column("MedicalRecordNumber", "N° dossier", 13));
            _grid.Columns.Add(UiKit.Column("FullName", "Nom et prénom", 22));
            _grid.Columns.Add(UiKit.Column("AgeText", "Âge", 7));
            _grid.Columns.Add(UiKit.Column("Gender", "Genre", 8));
            _grid.Columns.Add(UiKit.Column("Phone", "Téléphone", 12));
            _grid.Columns.Add(UiKit.Column("Email", "E-mail", 17));
            _grid.Columns.Add(UiKit.Column("NextAppointment", "Prochain RDV", 13, "dd/MM/yyyy HH:mm"));
            _grid.Columns.Add(UiKit.Column("LastVisit", "Dernière visite", 11, "dd/MM/yyyy"));
            _grid.Columns.Add(UiKit.Column("StateText", "État", 8));
            _grid.SelectionChanged += (s, e) => UpdateButtons();
            _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) EditSelected(); };
            _grid.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                var row = _grid.Rows[e.RowIndex].DataBoundItem as PatientListRow;
                if (row == null) return;
                if (!row.IsActive) e.CellStyle.ForeColor = UiKit.Muted;
                if (_grid.Columns[e.ColumnIndex].Name == "StateText")
                {
                    e.CellStyle.ForeColor = row.IsActive ? UiKit.Success : UiKit.Muted;
                    e.CellStyle.Font = UiKit.BoldFont;
                }
            };

            Controls.Add(_grid);
            Controls.Add(_count);
            Controls.Add(actions);
            Controls.Add(toolbar);
        }

        private PatientListRow Selected
        {
            get { return _grid.CurrentRow == null ? null : _grid.CurrentRow.DataBoundItem as PatientListRow; }
        }

        private void Reload()
        {
            try
            {
                _rows = _service.Search(_session.UserId, _search.Text, _archived.Checked);
                _grid.DataSource = null;
                _grid.DataSource = _rows;
                _count.Text = _rows.Count + " patient(s)" + (_rows.Count >= 500 ? " — affinez la recherche" : "") +
                              "  •  " + _rows.Count(r => r.NextAppointment.HasValue) + " avec un rendez-vous à venir";
            }
            catch (Exception ex)
            {
                UiKit.ShowError(this, ex);
            }
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            var r = Selected;
            _edit.Enabled = r != null && r.IsActive;
            _archive.Enabled = r != null;
            _archive.Text = r != null && !r.IsActive ? "Réactiver" : "Archiver";
            _archive.BackColor = r != null && !r.IsActive ? UiKit.Success : UiKit.Danger;
            _book.Enabled = r != null && r.IsActive;
            _history.Enabled = r != null;
        }

        private void EditSelected()
        {
            var r = Selected;
            if (r == null || !r.IsActive || !_edit.Visible) return;
            try
            {
                OpenEditor(_service.GetById(_session.UserId, r.PatientId));
            }
            catch (Exception ex)
            {
                UiKit.ShowError(this, ex);
            }
        }

        private void OpenEditor(Models.Entities.Patient patient)
        {
            using (var form = new PatientEditorForm(_session, patient))
            {
                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    Reload();
                    SelectPatient(form.SavedPatientId);
                }
            }
        }

        private void ToggleArchive()
        {
            var r = Selected;
            if (r == null) return;

            try
            {
                if (r.IsActive)
                {
                    int future = _service.CountFutureAppointments(_session.UserId, r.PatientId);
                    string msg = "Archiver le dossier de " + r.FullName + " (" + r.MedicalRecordNumber + ") ?" +
                                 Environment.NewLine + Environment.NewLine +
                                 "Le dossier médical est conservé mais n'apparaîtra plus dans les recherches." +
                                 (future > 0
                                     ? Environment.NewLine + "⚠ " + future + " rendez-vous à venir seront automatiquement annulés."
                                     : "");
                    if (!UiKit.Confirm(this, msg, "Archiver le patient")) return;

                    int cancelled = _service.Archive(_session.UserId, r.PatientId);
                    MessageBox.Show(this, "Dossier archivé." +
                        (cancelled > 0 ? " " + cancelled + " rendez-vous annulé(s)." : ""),
                        "CabiNet", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    if (!UiKit.Confirm(this, "Réactiver le dossier de " + r.FullName + " ?")) return;
                    _service.Reactivate(_session.UserId, r.PatientId);
                }

                Reload();
            }
            catch (Exception ex)
            {
                UiKit.ShowError(this, ex);
            }
        }

        private void ShowAppointments()
        {
            var r = Selected;
            if (r == null) return;
            try
            {
                var data = _service.GetAppointments(_session.UserId, r.PatientId)
                    .Select(a => new
                    {
                        a.AppointmentDate,
                        a.DurationMinutes,
                        a.Reason,
                        Status = AppointmentStatus.ToFrench(a.Status),
                        a.Notes
                    }).ToList();

                UiKit.ShowGridDialog(this, "Rendez-vous de " + r.FullName, data,
                    UiKit.Column("AppointmentDate", "Date", 18, "dd/MM/yyyy HH:mm"),
                    UiKit.Column("DurationMinutes", "Durée", 8),
                    UiKit.Column("Reason", "Motif", 28),
                    UiKit.Column("Status", "Statut", 14),
                    UiKit.Column("Notes", "Notes", 32));
            }
            catch (Exception ex)
            {
                UiKit.ShowError(this, ex);
            }
        }

        private void SelectPatient(int patientId)
        {
            foreach (DataGridViewRow row in _grid.Rows)
            {
                var item = row.DataBoundItem as PatientListRow;
                if (item != null && item.PatientId == patientId)
                {
                    _grid.ClearSelection();
                    row.Selected = true;
                    _grid.CurrentCell = row.Cells[0];
                    return;
                }
            }
        }
    }
}
