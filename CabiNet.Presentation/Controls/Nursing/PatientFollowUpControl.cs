using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using CabiNet.Business.Services;
using CabiNet.Models;
using CabiNet.Models.DTOs;
using CabiNet.Models.Entities;
using CabiNet.Presentation.Controls.Medical;
using CabiNet.Presentation.Infrastructure;

namespace CabiNet.Presentation.Controls.Nursing
{
    [ModulePage(
        "nursing.followup.view",
        "Suivi des patients",
        "Constantes, niveau de risque, historique, notes de soins et transmissions de chaque patient.",
        "Soins infirmiers")]
    public class PatientFollowUpControl : UserControl, IParameterizedModule
    {
        private readonly UserSession _session;
        private readonly NursingService _service = new NursingService();

        private readonly TextBox _search = new TextBox();
        private readonly ListBox _patients = new ListBox();

        private readonly Panel _detail = new Panel();
        private readonly Label _empty = new Label();
        private readonly Label _name = new Label();
        private readonly Label _identity = new Label();
        private readonly Label _risk = new Label();
        private readonly FlowLayoutPanel _vitalCards = new FlowLayoutPanel();

        private readonly ComboBox _typeFilter = new ComboBox();
        private readonly DataGridView _history = UiKit.Grid();
        private readonly TrendChartView _chart = new TrendChartView();
        private readonly DataGridView _notes = UiKit.Grid();
        private readonly DataGridView _alerts = UiKit.Grid();

        private Button _vitalsButton, _noteButton, _handoverButton;
        private List<MeasurementType> _types = new List<MeasurementType>();
        private List<VitalSignStatus> _vitals = new List<VitalSignStatus>();
        private PatientFollowUpSummary _current;
        private int? _pendingPatientId;
        private bool _ready;

        public PatientFollowUpControl(UserSession session)
        {
            _session = session ?? throw new ArgumentNullException("session");
            Dock = DockStyle.Fill;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9F);
            BuildUi();
            Load += (s, e) => Initialize();
        }

        public void ApplyParameter(object parameter)
        {
            if (!(parameter is int)) return;
            _pendingPatientId = (int)parameter;
            if (_ready) OpenPatient(_pendingPatientId.Value);
            else Initialize();
        }

        // ==========================================
        // INTERFACE
        // ==========================================

        private void BuildUi()
        {
            // ---------- Liste des patients ----------
            var left = new Panel { Dock = DockStyle.Left, Width = 290, Padding = new Padding(0, 0, 12, 0) };
            _search.Dock = DockStyle.Top;
            var searchHint = new Label { Dock = DockStyle.Top, Height = 24, Text = "Rechercher un patient", ForeColor = UiKit.Navy, Font = UiKit.BoldFont };
            var legend = new Label
            {
                Dock = DockStyle.Bottom, Height = 36, ForeColor = UiKit.Muted,
                Text = "● Critique  ● Élevé  ● Surveillance  ● Stable"
            };
            _patients.Dock = DockStyle.Fill;
            _patients.DrawMode = DrawMode.OwnerDrawFixed;
            _patients.ItemHeight = 40;
            _patients.BorderStyle = BorderStyle.FixedSingle;
            _patients.DrawItem += Patients_DrawItem;
            _patients.SelectedIndexChanged += (s, e) =>
            {
                var p = _patients.SelectedItem as NursePatientRow;
                if (p != null && (_current == null || _current.PatientId != p.PatientId))
                    OpenPatient(p.PatientId);
            };
            left.Controls.Add(_patients);
            left.Controls.Add(legend);
            left.Controls.Add(_search);
            left.Controls.Add(searchHint);

            var searchTimer = new Timer { Interval = 350 };
            searchTimer.Tick += (s, e) => { searchTimer.Stop(); SearchPatients(); };
            _search.TextChanged += (s, e) => { searchTimer.Stop(); searchTimer.Start(); };

            // ---------- En-tête patient ----------
            var header = new Panel { Dock = DockStyle.Top, Height = 74, BackColor = UiKit.Background, Padding = new Padding(14, 8, 14, 8) };
            _risk.Dock = DockStyle.Right;
            _risk.Width = 190;
            _risk.TextAlign = ContentAlignment.MiddleCenter;
            _risk.Font = new Font("Segoe UI Semibold", 11F);
            _name.Dock = DockStyle.Top;
            _name.Height = 30;
            _name.Font = new Font("Segoe UI Semibold", 14F);
            _name.ForeColor = UiKit.Navy;
            _identity.Dock = DockStyle.Top;
            _identity.Height = 24;
            _identity.ForeColor = UiKit.Muted;
            header.Controls.Add(_identity);
            header.Controls.Add(_name);
            header.Controls.Add(_risk);

            // ---------- Actions ----------
            var actions = UiKit.Toolbar();
            _vitalsButton = UiKit.Button("♡  Prise de constantes", UiKit.ButtonKind.Primary);
            _noteButton = UiKit.Button("+ Note de soins");
            _handoverButton = UiKit.Button("Transmission d'équipe");
            var refresh = UiKit.Button("↻", UiKit.ButtonKind.Secondary, 40);
            actions.Controls.AddRange(new Control[] { _vitalsButton, _noteButton, _handoverButton, refresh });
            _vitalsButton.Visible = _session.HasPermission(NursingService.PermissionMeasureCreate);
            _noteButton.Visible = _handoverButton.Visible = _session.HasPermission(NursingService.PermissionNotes);
            _vitalsButton.Click += (s, e) => TakeVitals();
            _noteButton.Click += (s, e) => AddNote(false);
            _handoverButton.Click += (s, e) => AddNote(true);
            refresh.Click += (s, e) => { if (_current != null) OpenPatient(_current.PatientId); };

            // ---------- Cartes des constantes ----------
            _vitalCards.Dock = DockStyle.Top;
            _vitalCards.Height = 128;
            _vitalCards.AutoScroll = true;
            _vitalCards.WrapContents = false;
            _vitalCards.Padding = new Padding(0, 8, 0, 0);

            // ---------- Onglets ----------
            var tabs = new TabControl { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9.5F) };

            var historyTab = new TabPage("Historique et tendance");
            var historyBar = UiKit.Toolbar();
            _typeFilter.Width = 240;
            _typeFilter.DropDownStyle = ComboBoxStyle.DropDownList;
            _typeFilter.SelectedIndexChanged += (s, e) => LoadHistory();
            historyBar.Controls.Add(UiKit.Caption("Constante"));
            historyBar.Controls.Add(_typeFilter);
            _history.Columns.Add(UiKit.Column("RecordedAt", "Date", 30, "dd/MM/yyyy HH:mm"));
            _history.Columns.Add(UiKit.Column("MeasurementName", "Constante", 30));
            _history.Columns.Add(UiKit.Column("Value", "Valeur", 18, "0.##"));
            _history.Columns.Add(UiKit.Column("Unit", "Unité", 14));
            _history.Columns.Add(UiKit.Column("Notes", "Observation", 30));
            _chart.Dock = DockStyle.Right;
            _chart.Width = 460;
            historyTab.Controls.Add(_history);
            historyTab.Controls.Add(_chart);
            historyTab.Controls.Add(historyBar);

            var notesTab = new TabPage("Notes de soins et transmissions");
            _notes.Columns.Add(UiKit.Column("CreatedAt", "Date", 16, "dd/MM/yyyy HH:mm"));
            _notes.Columns.Add(UiKit.Column("Category", "Catégorie", 16));
            _notes.Columns.Add(UiKit.Column("HandoverLabel", "Type", 11));
            _notes.Columns.Add(UiKit.Column("Content", "Contenu", 45));
            _notes.Columns.Add(UiKit.Column("AuthorName", "Auteur", 14));
            _notes.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            _notes.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            notesTab.Controls.Add(_notes);

            var alertsTab = new TabPage("Alertes du patient");
            _alerts.Columns.Add(UiKit.Column("CreatedAt", "Date", 16, "dd/MM/yyyy HH:mm"));
            _alerts.Columns.Add(UiKit.Column("Title", "Alerte", 30));
            _alerts.Columns.Add(UiKit.Column("PriorityLabel", "Priorité", 12));
            _alerts.Columns.Add(UiKit.Column("StatusLabel", "Statut", 14));
            _alerts.Columns.Add(UiKit.Column("ReviewedByName", "Pris en charge par", 18));
            _alerts.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0 || _alerts.Columns[e.ColumnIndex].Name != "PriorityLabel") return;
                var row = _alerts.Rows[e.RowIndex].DataBoundItem as NurseAlertRow;
                if (row == null) return;
                e.CellStyle.ForeColor = UiKit.LevelColor(row.Priority);
                e.CellStyle.Font = UiKit.BoldFont;
            };
            alertsTab.Controls.Add(_alerts);

            tabs.TabPages.Add(historyTab);
            tabs.TabPages.Add(notesTab);
            if (_session.HasPermission(NursingService.PermissionAlerts))
                tabs.TabPages.Add(alertsTab);

            _detail.Dock = DockStyle.Fill;
            _detail.Controls.Add(tabs);
            _detail.Controls.Add(_vitalCards);
            _detail.Controls.Add(actions);
            _detail.Controls.Add(header);
            _detail.Visible = false;

            _empty.Dock = DockStyle.Fill;
            _empty.TextAlign = ContentAlignment.MiddleCenter;
            _empty.ForeColor = UiKit.Muted;
            _empty.Font = new Font("Segoe UI", 11F);
            _empty.Text = "Sélectionnez un patient dans la liste pour afficher son suivi.";

            Controls.Add(_detail);
            Controls.Add(_empty);
            Controls.Add(left);
        }

        private void Initialize()
        {
            if (_ready)
                return;
            _ready = true;

            try
            {
                _types = _service.GetMeasurementTypes(_session.UserId);
                var items = new List<MeasurementType> { new MeasurementType { MeasurementTypeId = 0, Name = "Toutes les constantes" } };
                items.AddRange(_types);
                _typeFilter.DataSource = items;
                _typeFilter.DisplayMember = "Name";
                _typeFilter.ValueMember = "MeasurementTypeId";
            }
            catch (Exception ex)
            {
                UiKit.ShowError(this, ex);
            }

            SearchPatients();

            if (_pendingPatientId.HasValue)
                OpenPatient(_pendingPatientId.Value);
        }

        // ==========================================
        // DONNÉES
        // ==========================================

        private void SearchPatients()
        {
            try
            {
                var rows = _service.SearchPatients(_session.UserId, _search.Text)
                    .OrderByDescending(r => RiskRank(r.RiskLevel))
                    .ThenBy(r => r.FullName)
                    .ToList();
                _patients.BeginUpdate();
                _patients.Items.Clear();
                foreach (var r in rows) _patients.Items.Add(r);
                _patients.EndUpdate();
            }
            catch (Exception ex)
            {
                UiKit.ShowError(this, ex);
            }
        }

        private void OpenPatient(int patientId)
        {
            try
            {
                _current = _service.GetFollowUp(_session.UserId, patientId, out _vitals);
                _pendingPatientId = null;

                _name.Text = _current.FullName + "   —   " + _current.MedicalRecordNumber;
                _identity.Text = _current.AgeText +
                    (string.IsNullOrEmpty(_current.Gender) ? "" : "  •  " + _current.Gender) +
                    (string.IsNullOrEmpty(_current.Phone) ? "" : "  •  ☎ " + _current.Phone) +
                    (_current.EmergencyContact == null ? "" : "  •  Urgence : " + _current.EmergencyContact) +
                    "  •  Dernière mesure : " + (_current.LastMeasurementAt.HasValue ? _current.LastMeasurementAt.Value.ToString("dd/MM HH:mm") : "aucune");

                _risk.Text = "Risque : " + _current.RiskLevel +
                    (_current.OpenAlerts > 0 ? "\r\n" + _current.OpenAlerts + " alerte(s) ouverte(s)" : "");
                _risk.BackColor = UiKit.LevelSoftColor(_current.RiskLevel);
                _risk.ForeColor = UiKit.LevelColor(_current.RiskLevel);

                BuildVitalCards();
                LoadHistory();
                LoadNotes();
                LoadAlerts();

                _empty.Visible = false;
                _detail.Visible = true;

                for (int i = 0; i < _patients.Items.Count; i++)
                    if (((NursePatientRow)_patients.Items[i]).PatientId == patientId && _patients.SelectedIndex != i)
                        _patients.SelectedIndex = i;
            }
            catch (Exception ex)
            {
                UiKit.ShowError(this, ex);
            }
        }

        private void BuildVitalCards()
        {
            _vitalCards.SuspendLayout();
            foreach (Control c in _vitalCards.Controls) c.Dispose();
            _vitalCards.Controls.Clear();

            foreach (var v in _vitals)
            {
                Color accent = UiKit.LevelColor(v.Level);
                var card = new Panel
                {
                    Width = 178, Height = 108, Margin = new Padding(0, 0, 10, 0),
                    BackColor = v.Level == VitalLevel.NoData ? Color.White : UiKit.LevelSoftColor(v.Level),
                    Cursor = Cursors.Hand, Tag = v.MeasurementTypeId
                };
                card.Paint += (s, e) =>
                {
                    using (var pen = new Pen(accent, 2)) e.Graphics.DrawRectangle(pen, 1, 1, card.Width - 3, card.Height - 3);
                };

                var title = new Label { Text = v.Name, Left = 10, Top = 8, Width = 160, Height = 20, ForeColor = UiKit.Navy, Font = UiKit.BoldFont };
                var value = new Label
                {
                    Text = v.ValueText + " " + v.Trend, Left = 10, Top = 28, Width = 160, Height = 32,
                    ForeColor = accent, Font = new Font("Segoe UI Semibold", 15F)
                };
                var level = new Label
                {
                    Text = v.Level + (v.LastRecordedAt.HasValue ? "  •  " + v.LastRecordedAt.Value.ToString("dd/MM HH:mm") : ""),
                    Left = 10, Top = 62, Width = 160, Height = 18, ForeColor = accent
                };
                var reference = new Label { Text = v.ReferenceText, Left = 10, Top = 82, Width = 160, Height = 18, ForeColor = UiKit.Muted, Font = new Font("Segoe UI", 8F) };
                card.Controls.AddRange(new Control[] { title, value, level, reference });

                // Clic sur une carte : affiche l'historique et la courbe de cette constante.
                EventHandler select = (s, e) => _typeFilter.SelectedValue = v.MeasurementTypeId;
                card.Click += select;
                foreach (Control child in card.Controls) child.Click += select;

                _vitalCards.Controls.Add(card);
            }

            if (_vitals.Count == 0)
                _vitalCards.Controls.Add(new Label { Text = "Aucun type de mesure configuré.", AutoSize = true, ForeColor = UiKit.Muted });

            _vitalCards.ResumeLayout();
        }

        private void LoadHistory()
        {
            if (_current == null) return;
            try
            {
                int typeId = _typeFilter.SelectedValue is int ? (int)_typeFilter.SelectedValue : 0;
                _history.DataSource = _service.GetMeasurementHistory(_session.UserId, _current.PatientId,
                    typeId > 0 ? (int?)typeId : null);

                _chart.Visible = typeId > 0;
                if (typeId > 0)
                    _chart.SetData(_service.GetTrend(_session.UserId, _current.PatientId, typeId));
            }
            catch (Exception ex)
            {
                UiKit.ShowError(this, ex);
            }
        }

        private void LoadNotes()
        {
            if (_current == null) return;
            _notes.DataSource = _service.GetNotes(_session.UserId, _current.PatientId);
            _notes.CellFormatting -= Notes_CellFormatting;
            _notes.CellFormatting += Notes_CellFormatting;
        }

        private void Notes_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = _notes.Rows[e.RowIndex].DataBoundItem as NursingNoteRow;
            if (row != null && row.IsHandover) e.CellStyle.BackColor = UiKit.InfoSoft;
        }

        private void LoadAlerts()
        {
            if (_current == null || !_session.HasPermission(NursingService.PermissionAlerts)) return;
            _alerts.DataSource = _service.GetAlerts(_session.UserId, false, null, null)
                .Where(a => a.PatientId == _current.PatientId)
                .ToList();
        }

        // ==========================================
        // ACTIONS
        // ==========================================

        private void TakeVitals()
        {
            if (_current == null) return;
            try
            {
                var rules = _service.GetActiveRules(_session.UserId);
                using (var form = new VitalSignsEntryForm(_current.FullName, _types, rules, _vitals))
                {
                    if (form.ShowDialog(this) != DialogResult.OK) return;

                    var result = _service.RecordVitals(_session.UserId, _current.PatientId,
                        form.Inputs, form.RecordedAt, form.Notes);

                    string message = result.SavedCount + " constante(s) enregistrée(s).";
                    if (result.AlertsCreated > 0)
                        message += Environment.NewLine + "⚠ " + result.AlertsCreated +
                                   " alerte(s) générée(s) et notifiée(s) aux médecins et à l'équipe infirmière.";
                    if (result.Errors.Count > 0)
                        message += Environment.NewLine + Environment.NewLine + "Erreurs :" + Environment.NewLine +
                                   string.Join(Environment.NewLine, result.Errors);

                    MessageBox.Show(this, message, "Prise de constantes", MessageBoxButtons.OK,
                        result.AlertsCreated > 0 || result.Errors.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);

                    OpenPatient(_current.PatientId);
                    SearchPatients();
                }
            }
            catch (Exception ex)
            {
                UiKit.ShowError(this, ex);
            }
        }

        private void AddNote(bool handover)
        {
            if (_current == null) return;
            using (var form = new NursingNoteForm(_current.FullName, handover))
            {
                if (form.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    _service.AddNote(_session.UserId, _current.PatientId, form.Category, form.Content, form.IsHandover);
                    LoadNotes();
                }
                catch (Exception ex)
                {
                    UiKit.ShowError(this, ex);
                }
            }
        }

        // ==========================================
        // RENDU
        // ==========================================

        private static int RiskRank(string risk)
        {
            switch (risk)
            {
                case "Critique": return 4;
                case "Élevé": return 3;
                case "Surveillance": return 2;
                default: return 1;
            }
        }

        private void Patients_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            var p = (NursePatientRow)_patients.Items[e.Index];
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;

            using (var back = new SolidBrush(selected ? Color.FromArgb(207, 236, 241) : Color.White))
                e.Graphics.FillRectangle(back, e.Bounds);
            using (var dot = new SolidBrush(UiKit.LevelColor(p.RiskLevel)))
                e.Graphics.FillEllipse(dot, e.Bounds.X + 8, e.Bounds.Y + 14, 12, 12);
            using (var nameBrush = new SolidBrush(UiKit.Navy))
                e.Graphics.DrawString(p.FullName, UiKit.BoldFont, nameBrush, e.Bounds.X + 28, e.Bounds.Y + 4);
            using (var mutedBrush = new SolidBrush(UiKit.Muted))
            using (var small = new Font("Segoe UI", 8F))
                e.Graphics.DrawString(p.MedicalRecordNumber + "  •  " + p.RiskLevel, small, mutedBrush, e.Bounds.X + 28, e.Bounds.Y + 21);
        }
    }
}
