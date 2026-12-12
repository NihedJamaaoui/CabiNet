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
        "reception_appointments.view",
        "Rendez-vous & disponibilités",
        "Agenda de tous les médecins : créneaux libres, prise de rendez-vous sans conflit, report, arrivée, annulation.",
        "Secrétariat")]
    public class ReceptionAppointmentsControl : UserControl, IParameterizedModule
    {
        private readonly UserSession _session;
        private readonly ReceptionAppointmentService _service = new ReceptionAppointmentService();

        private readonly DateTimePicker _day = new DateTimePicker();
        private readonly ComboBox _doctor = new ComboBox();
        private readonly ComboBox _status = new ComboBox();
        private readonly TextBox _search = new TextBox();
        private readonly DataGridView _grid = UiKit.Grid();
        private readonly ListBox _slots = new ListBox();
        private readonly Label _slotsTitle = new Label();
        private readonly Label _summary = new Label();

        private Button _new, _edit, _confirm, _checkIn, _noShow, _cancel, _history;
        private List<ReceptionAppointmentRow> _rows = new List<ReceptionAppointmentRow>();
        private bool _ready;

        public ReceptionAppointmentsControl(UserSession session)
        {
            _session = session ?? throw new ArgumentNullException("session");
            Dock = DockStyle.Fill;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9F);
            BuildUi();
            Load += (s, e) => Initialize();
        }

        /// <summary>Paramètre int = identifiant patient : ouvre directement la prise de RDV pour ce patient.</summary>
        public void ApplyParameter(object parameter)
        {
            Initialize();
            if (parameter is int)
                OpenEditor(null, null, null, (int)parameter);
        }

        // ==========================================
        // INTERFACE
        // ==========================================

        private void BuildUi()
        {
            var filters = UiKit.Toolbar();
            _day.Width = 190;
            _day.Format = DateTimePickerFormat.Custom;
            _day.CustomFormat = "dddd dd MMMM yyyy";
            var prev = UiKit.Button("◀", UiKit.ButtonKind.Secondary, 40);
            var today = UiKit.Button("Aujourd'hui", UiKit.ButtonKind.Secondary, 100);
            var next = UiKit.Button("▶", UiKit.ButtonKind.Secondary, 40);
            prev.Click += (s, e) => _day.Value = _day.Value.AddDays(-1);
            next.Click += (s, e) => _day.Value = _day.Value.AddDays(1);
            today.Click += (s, e) => _day.Value = DateTime.Today;

            _doctor.Width = 230;
            _doctor.DropDownStyle = ComboBoxStyle.DropDownList;
            _status.Width = 150;
            _status.DropDownStyle = ComboBoxStyle.DropDownList;
            _status.Items.AddRange(new object[] { "Tous", "Planifié", "Confirmé", "En salle d'attente", "Terminé", "Annulé", "Absent" });
            _status.SelectedIndex = 0;
            _search.Width = 160;

            var refresh = UiKit.Button("↻ Actualiser", UiKit.ButtonKind.Secondary, 105);
            refresh.Click += (s, e) => Reload();

            filters.Controls.AddRange(new Control[]
            {
                prev, _day, next, today,
                UiKit.Caption("Médecin"), _doctor,
                UiKit.Caption("Statut"), _status,
                UiKit.Caption("Recherche"), _search, refresh
            });

            var actions = UiKit.Toolbar(DockStyle.Bottom);
            actions.Height = 48;
            _new = UiKit.Button("+ Nouveau rendez-vous", UiKit.ButtonKind.Primary);
            _edit = UiKit.Button("Modifier / Reporter");
            _confirm = UiKit.Button("Confirmer");
            _checkIn = UiKit.Button("Patient arrivé", UiKit.ButtonKind.Success);
            _noShow = UiKit.Button("Absent", UiKit.ButtonKind.Warning);
            _cancel = UiKit.Button("Annuler le RDV", UiKit.ButtonKind.Danger);
            _history = UiKit.Button("Historique");
            actions.Controls.AddRange(new Control[] { _new, _edit, _confirm, _checkIn, _noShow, _cancel, _history });

            _new.Click += (s, e) => OpenEditor(null, SelectedDoctorId > 0 ? (int?)SelectedDoctorId : null, null, null);
            _edit.Click += (s, e) => EditSelected();
            _confirm.Click += (s, e) => RunOnSelected(r => _service.Confirm(_session.UserId, r.AppointmentId));
            _checkIn.Click += (s, e) => RunOnSelected(r => _service.CheckIn(_session.UserId, r.AppointmentId));
            _noShow.Click += (s, e) => RunOnSelected(r =>
            {
                if (UiKit.Confirm(this, "Déclarer « " + r.PatientName + " » absent à ce rendez-vous ?"))
                    _service.MarkNoShow(_session.UserId, r.AppointmentId);
            });
            _cancel.Click += (s, e) => RunOnSelected(r =>
            {
                string reason = UiKit.Prompt(this, "Annulation",
                    "Motif d'annulation du rendez-vous de " + r.PatientName + " (" + r.AppointmentDate.ToString("dd/MM HH:mm") + ") :");
                if (reason != null)
                    _service.Cancel(_session.UserId, r.AppointmentId, reason);
            });
            _history.Click += (s, e) => ShowHistory();

            bool canManage = _session.HasPermission(ReceptionAppointmentService.PermissionManage);
            _new.Visible = _edit.Visible = _confirm.Visible = _checkIn.Visible = _noShow.Visible = canManage;
            _cancel.Visible = _session.HasPermission(ReceptionAppointmentService.PermissionCancel);

            // Colonne gauche : créneaux du médecin sélectionné.
            var left = new Panel { Dock = DockStyle.Left, Width = 320, Padding = new Padding(0, 6, 12, 0), BackColor = Color.White };
            _slotsTitle.Dock = DockStyle.Top;
            _slotsTitle.Height = 44;
            _slotsTitle.ForeColor = UiKit.Navy;
            _slotsTitle.Font = new Font("Segoe UI Semibold", 10F);
            var legend = new Label
            {
                Dock = DockStyle.Bottom, Height = 40, ForeColor = UiKit.Muted,
                Text = "Double-clic sur un créneau libre pour y placer un rendez-vous."
            };
            _slots.Dock = DockStyle.Fill;
            _slots.BorderStyle = BorderStyle.FixedSingle;
            _slots.DrawMode = DrawMode.OwnerDrawFixed;
            _slots.ItemHeight = 28;
            _slots.DrawItem += Slots_DrawItem;
            _slots.DoubleClick += Slots_DoubleClick;
            left.Controls.Add(_slots);
            left.Controls.Add(legend);
            left.Controls.Add(_slotsTitle);

            // Zone droite : grille du jour.
            _summary.Dock = DockStyle.Top;
            _summary.Height = 30;
            _summary.ForeColor = UiKit.Muted;
            _summary.TextAlign = ContentAlignment.MiddleLeft;

            _grid.Columns.Add(UiKit.Column("TimeRange", "Horaire", 14));
            _grid.Columns.Add(UiKit.Column("PatientName", "Patient", 24));
            _grid.Columns.Add(UiKit.Column("MedicalRecordNumber", "N° dossier", 14));
            _grid.Columns.Add(UiKit.Column("PatientPhone", "Téléphone", 14));
            _grid.Columns.Add(UiKit.Column("DoctorName", "Médecin", 14));
            _grid.Columns.Add(UiKit.Column("Reason", "Motif", 22));
            _grid.Columns.Add(UiKit.Column("StatusLabel", "Statut", 16));
            _grid.Columns.Add(UiKit.Column("WaitingText", "Attente", 9));
            _grid.CellFormatting += Grid_CellFormatting;
            _grid.SelectionChanged += (s, e) => UpdateButtons();
            _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) EditSelected(); };

            var right = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            right.Controls.Add(_grid);
            right.Controls.Add(_summary);

            Controls.Add(right);
            Controls.Add(left);
            Controls.Add(actions);
            Controls.Add(filters);
        }

        private void Initialize()
        {
            if (_ready) return;
            _ready = true;

            try
            {
                var doctors = _service.GetDoctors(_session.UserId);
                var items = new List<DoctorOption> { new DoctorOption { DoctorId = 0, FullName = "Tous les médecins", IsAvailable = true } };
                items.AddRange(doctors);
                _doctor.DataSource = items;
                _doctor.DisplayMember = "DisplayName";
                _doctor.ValueMember = "DoctorId";
                if (doctors.Count == 1) _doctor.SelectedIndex = 1;
            }
            catch (Exception ex)
            {
                UiKit.ShowError(this, ex);
            }

            _day.Value = DateTime.Today;
            _day.ValueChanged += (s, e) => Reload();
            _doctor.SelectedIndexChanged += (s, e) => Reload();
            _status.SelectedIndexChanged += (s, e) => Reload();
            var searchTimer = new Timer { Interval = 350 };
            searchTimer.Tick += (s, e) => { searchTimer.Stop(); Reload(); };
            _search.TextChanged += (s, e) => { searchTimer.Stop(); searchTimer.Start(); };

            Reload();
        }

        // ==========================================
        // DONNÉES
        // ==========================================

        private int SelectedDoctorId
        {
            get
            {
                var d = _doctor.SelectedItem as DoctorOption;
                return d == null ? 0 : d.DoctorId;
            }
        }

        private string SelectedStatusCode
        {
            get
            {
                switch (_status.SelectedIndex)
                {
                    case 1: return AppointmentStatus.Scheduled;
                    case 2: return AppointmentStatus.Confirmed;
                    case 3: return AppointmentStatus.CheckedIn;
                    case 4: return AppointmentStatus.Completed;
                    case 5: return AppointmentStatus.Cancelled;
                    case 6: return AppointmentStatus.NoShow;
                    default: return null;
                }
            }
        }

        private void Reload()
        {
            if (!_ready) return;

            int? selectedId = SelectedRow == null ? (int?)null : SelectedRow.AppointmentId;

            try
            {
                DateTime day = _day.Value.Date;
                _rows = _service.GetAppointments(_session.UserId, day, day.AddDays(1),
                    SelectedDoctorId > 0 ? (int?)SelectedDoctorId : null, SelectedStatusCode, _search.Text);
                _grid.DataSource = null;
                _grid.DataSource = _rows;

                int active = _rows.Count(r => r.Status != AppointmentStatus.Cancelled);
                _summary.Text = active + " rendez-vous actif(s)  •  " +
                    _rows.Count(r => r.Status == AppointmentStatus.CheckedIn) + " en salle d'attente  •  " +
                    _rows.Count(r => r.Status == AppointmentStatus.Completed) + " terminé(s)  •  " +
                    _rows.Count(r => r.Status == AppointmentStatus.Cancelled) + " annulé(s)";

                if (selectedId.HasValue)
                    foreach (DataGridViewRow row in _grid.Rows)
                        if (((ReceptionAppointmentRow)row.DataBoundItem).AppointmentId == selectedId.Value)
                        {
                            row.Selected = true;
                            _grid.CurrentCell = row.Cells[0];
                        }

                LoadSlots(day);
            }
            catch (Exception ex)
            {
                UiKit.ShowError(this, ex);
            }

            UpdateButtons();
        }

        private void LoadSlots(DateTime day)
        {
            _slots.Items.Clear();

            if (SelectedDoctorId <= 0)
            {
                _slotsTitle.Text = "Créneaux\r\nChoisissez un médecin pour voir ses disponibilités.";
                return;
            }

            var slots = _service.GetDaySlots(_session.UserId, SelectedDoctorId, day);
            int free = slots.Count(s => s.IsFree);
            _slotsTitle.Text = "Créneaux du " + day.ToString("dd/MM") + "\r\n" +
                (slots.Count == 0 ? "Pas de consultation ce jour." : free + " libre(s) sur " + slots.Count);

            foreach (var slot in slots) _slots.Items.Add(slot);
        }

        private ReceptionAppointmentRow SelectedRow
        {
            get
            {
                if (_grid.CurrentRow == null) return null;
                return _grid.CurrentRow.DataBoundItem as ReceptionAppointmentRow;
            }
        }

        private void UpdateButtons()
        {
            var r = SelectedRow;
            string st = r == null ? null : r.Status;
            bool open = st == AppointmentStatus.Scheduled || st == AppointmentStatus.Confirmed;

            _edit.Enabled = open;
            _confirm.Enabled = st == AppointmentStatus.Scheduled;
            _checkIn.Enabled = open && r.AppointmentDate.Date == DateTime.Today;
            _noShow.Enabled = open && r.AppointmentDate <= DateTime.Now;
            _cancel.Enabled = open || st == AppointmentStatus.CheckedIn;
            _history.Enabled = r != null;
        }

        // ==========================================
        // ACTIONS
        // ==========================================

        private void RunOnSelected(Action<ReceptionAppointmentRow> action)
        {
            var r = SelectedRow;
            if (r == null) return;
            try
            {
                action(r);
                Reload();
            }
            catch (Exception ex)
            {
                UiKit.ShowError(this, ex);
            }
        }

        private void EditSelected()
        {
            var r = SelectedRow;
            if (r == null || !_edit.Enabled || !_edit.Visible) return;
            try
            {
                var appointment = _service.GetById(_session.UserId, r.AppointmentId);
                OpenEditor(appointment, null, null, null);
            }
            catch (Exception ex)
            {
                UiKit.ShowError(this, ex);
            }
        }

        private void OpenEditor(Models.Entities.Appointment existing, int? doctorId, DateTime? start, int? patientId)
        {
            if (!_session.HasPermission(ReceptionAppointmentService.PermissionManage))
                return;

            using (var form = new ReceptionAppointmentEditorForm(_session, existing, doctorId, start, patientId))
            {
                if (form.ShowDialog(this) == DialogResult.OK)
                    Reload();
            }
        }

        private void ShowHistory()
        {
            var r = SelectedRow;
            if (r == null) return;
            try
            {
                var history = _service.GetHistory(_session.UserId, r.AppointmentId);
                UiKit.ShowGridDialog(this, "Historique — " + r.PatientName + " (" + r.AppointmentDate.ToString("dd/MM/yyyy HH:mm") + ")",
                    history,
                    UiKit.Column("ChangedAt", "Date", 18, "dd/MM/yyyy HH:mm"),
                    UiKit.Column("Action", "Action", 14),
                    UiKit.Column("Details", "Détail", 50),
                    UiKit.Column("ChangedBy", "Par", 18));
            }
            catch (Exception ex)
            {
                UiKit.ShowError(this, ex);
            }
        }

        private void Slots_DoubleClick(object sender, EventArgs e)
        {
            var slot = _slots.SelectedItem as TimeSlot;
            if (slot == null) return;

            if (slot.IsFree)
            {
                OpenEditor(null, SelectedDoctorId, slot.Start, null);
            }
            else if (slot.AppointmentId.HasValue)
            {
                foreach (DataGridViewRow row in _grid.Rows)
                    if (((ReceptionAppointmentRow)row.DataBoundItem).AppointmentId == slot.AppointmentId.Value)
                    {
                        _grid.ClearSelection();
                        row.Selected = true;
                        _grid.CurrentCell = row.Cells[0];
                    }
            }
        }

        // ==========================================
        // RENDU
        // ==========================================

        private void Slots_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            var slot = (TimeSlot)_slots.Items[e.Index];
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;

            Color back, fore;
            switch (slot.State)
            {
                case TimeSlot.Free: back = UiKit.SuccessSoft; fore = UiKit.Success; break;
                case TimeSlot.Busy: back = UiKit.InfoSoft; fore = UiKit.Info; break;
                case TimeSlot.Absent: back = UiKit.WarningSoft; fore = UiKit.Warning; break;
                default: back = UiKit.NeutralSoft; fore = UiKit.Muted; break;
            }
            if (selected) back = Color.FromArgb(207, 236, 241);

            using (var b = new SolidBrush(back)) e.Graphics.FillRectangle(b, e.Bounds);
            using (var b = new SolidBrush(fore))
            using (var f = new Font("Segoe UI", 9F, slot.IsFree ? FontStyle.Bold : FontStyle.Regular))
                e.Graphics.DrawString(slot.Label, f, b, e.Bounds.X + 8, e.Bounds.Y + 6);
            using (var p = new Pen(Color.White)) e.Graphics.DrawLine(p, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
        }

        private void Grid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= _rows.Count) return;
            var row = _grid.Rows[e.RowIndex].DataBoundItem as ReceptionAppointmentRow;
            if (row == null) return;

            if (_grid.Columns[e.ColumnIndex].Name == "StatusLabel")
                UiKit.ColorAppointmentStatus(e.CellStyle, row.Status);

            if (_grid.Columns[e.ColumnIndex].Name == "MedicalRecordNumber" && string.IsNullOrEmpty(row.MedicalRecordNumber))
            {
                e.Value = "sans dossier";
                e.CellStyle.ForeColor = UiKit.Warning;
            }

            if (row.Status == AppointmentStatus.Cancelled)
                e.CellStyle.Font = UiKit.StrikeFont;
        }
    }
}
