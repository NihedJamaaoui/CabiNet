using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using CabiNet.Business.Services;
using CabiNet.Models;
using CabiNet.Models.DTOs;
using CabiNet.Models.Entities;
using CabiNet.Presentation.Infrastructure;

namespace CabiNet.Presentation.Controls.Reception
{
    [ModulePage(
        "doctor_schedules.view",
        "Disponibilités des médecins",
        "Horaires hebdomadaires de consultation et absences (congés, formations) utilisés pour éviter les conflits.",
        "Secrétariat")]
    public class DoctorScheduleControl : UserControl
    {
        private readonly UserSession _session;
        private readonly DoctorScheduleService _service = new DoctorScheduleService();
        private readonly bool _canManage;

        private readonly ComboBox _doctor = new ComboBox();
        private readonly DataGridView _hours = UiKit.Grid();
        private readonly DataGridView _absences = UiKit.Grid();
        private readonly Label _hoursInfo = new Label();
        private bool _ready;

        public DoctorScheduleControl(UserSession session)
        {
            _session = session ?? throw new ArgumentNullException("session");
            _canManage = session.HasPermission(DoctorScheduleService.PermissionManage);
            Dock = DockStyle.Fill;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9F);
            BuildUi();
            Load += (s, e) => Initialize();
        }

        private void BuildUi()
        {
            var toolbar = UiKit.Toolbar();
            _doctor.Width = 340;
            _doctor.DropDownStyle = ComboBoxStyle.DropDownList;
            toolbar.Controls.Add(UiKit.Caption("Médecin"));
            toolbar.Controls.Add(_doctor);

            // ---------------- HORAIRES ----------------
            _hours.ReadOnly = !_canManage;
            _hours.EditMode = DataGridViewEditMode.EditOnEnter;
            _hours.SelectionMode = DataGridViewSelectionMode.CellSelect;
            var day = new DataGridViewComboBoxColumn
            {
                Name = "Day",
                HeaderText = "Jour",
                FillWeight = 30,
                DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton,
                FlatStyle = FlatStyle.Flat
            };
            for (int d = 1; d <= 7; d++) day.Items.Add(DoctorScheduleService.DayName(d));
            _hours.Columns.Add(day);
            _hours.Columns.Add(new DataGridViewTextBoxColumn { Name = "Start", HeaderText = "Début (HH:mm)", FillWeight = 22 });
            _hours.Columns.Add(new DataGridViewTextBoxColumn { Name = "End", HeaderText = "Fin (HH:mm)", FillWeight = 22 });
            _hours.Columns.Add(new DataGridViewTextBoxColumn { Name = "Slot", HeaderText = "Créneau (min)", FillWeight = 20 });

            _hoursInfo.Dock = DockStyle.Top;
            _hoursInfo.Height = 40;
            _hoursInfo.ForeColor = UiKit.Muted;

            var hoursActions = UiKit.Toolbar(DockStyle.Bottom);
            var addRange = UiKit.Button("+ Plage");
            var removeRange = UiKit.Button("Supprimer la plage");
            var defaults = UiKit.Button("Horaires types");
            var saveHours = UiKit.Button("Enregistrer les horaires", UiKit.ButtonKind.Primary);
            hoursActions.Controls.AddRange(new Control[] { addRange, removeRange, defaults, saveHours });
            hoursActions.Visible = _canManage;

            addRange.Click += (s, e) => _hours.Rows.Add(DoctorScheduleService.DayName(1), "08:00", "12:00", "30");
            removeRange.Click += (s, e) =>
            {
                if (_hours.CurrentRow != null && !_hours.CurrentRow.IsNewRow)
                    _hours.Rows.Remove(_hours.CurrentRow);
            };
            defaults.Click += (s, e) =>
            {
                _hours.Rows.Clear();
                for (int d = 1; d <= 5; d++)
                {
                    _hours.Rows.Add(DoctorScheduleService.DayName(d), "08:00", "12:00", "30");
                    _hours.Rows.Add(DoctorScheduleService.DayName(d), "14:00", "18:00", "30");
                }
                _hours.Rows.Add(DoctorScheduleService.DayName(6), "08:00", "12:00", "30");
            };
            saveHours.Click += (s, e) => SaveHours();

            var hoursPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 12, 0) };
            hoursPanel.Controls.Add(_hours);
            hoursPanel.Controls.Add(hoursActions);
            hoursPanel.Controls.Add(_hoursInfo);
            hoursPanel.Controls.Add(UiKit.Section("Horaires hebdomadaires de consultation"));

            // ---------------- ABSENCES ----------------
            _absences.Columns.Add(UiKit.Column("StartDate", "Du", 25, "ddd dd/MM/yyyy HH:mm"));
            _absences.Columns.Add(UiKit.Column("EndDate", "Au", 25, "ddd dd/MM/yyyy HH:mm"));
            _absences.Columns.Add(UiKit.Column("Reason", "Motif", 50));

            var absenceActions = UiKit.Toolbar(DockStyle.Bottom);
            var addAbsence = UiKit.Button("+ Déclarer une absence", UiKit.ButtonKind.Primary);
            var deleteAbsence = UiKit.Button("Supprimer", UiKit.ButtonKind.Danger);
            absenceActions.Controls.AddRange(new Control[] { addAbsence, deleteAbsence });
            absenceActions.Visible = _canManage;
            addAbsence.Click += (s, e) => AddAbsence();
            deleteAbsence.Click += (s, e) => DeleteAbsence();

            var absencePanel = new Panel { Dock = DockStyle.Fill };
            absencePanel.Controls.Add(_absences);
            absencePanel.Controls.Add(absenceActions);
            absencePanel.Controls.Add(UiKit.Section("Absences à venir"));

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
            layout.Controls.Add(hoursPanel, 0, 0);
            layout.Controls.Add(absencePanel, 1, 0);

            Controls.Add(layout);
            Controls.Add(toolbar);
        }

        private void Initialize()
        {
            if (_ready) return;
            _ready = true;
            try
            {
                _doctor.DataSource = _service.GetDoctors(_session.UserId);
                _doctor.DisplayMember = "DisplayName";
                _doctor.ValueMember = "DoctorId";
                _doctor.SelectedIndexChanged += (s, e) => LoadDoctor();
                LoadDoctor();
            }
            catch (Exception ex)
            {
                UiKit.ShowError(this, ex);
            }
        }

        private int DoctorId
        {
            get
            {
                var d = _doctor.SelectedItem as DoctorOption;
                return d == null ? 0 : d.DoctorId;
            }
        }

        private void LoadDoctor()
        {
            _hours.Rows.Clear();
            _absences.DataSource = null;
            if (DoctorId <= 0) return;

            try
            {
                bool isDefault;
                var hours = _service.GetWeeklyHours(_session.UserId, DoctorId, out isDefault);
                foreach (var h in hours)
                    _hours.Rows.Add(DoctorScheduleService.DayName(h.DayOfWeek),
                        h.StartTime.ToString(@"hh\:mm"), h.EndTime.ToString(@"hh\:mm"), h.SlotMinutes.ToString());

                _hoursInfo.Text = isDefault
                    ? "Aucun horaire personnalisé : l'horaire type ci-dessous est appliqué. Modifiez-le puis enregistrez."
                    : "Horaires personnalisés. Les créneaux de prise de rendez-vous sont calculés à partir de ces plages.";
                _hoursInfo.ForeColor = isDefault ? UiKit.Warning : UiKit.Muted;

                _absences.DataSource = _service.GetUpcomingAbsences(_session.UserId, DoctorId);
            }
            catch (Exception ex)
            {
                UiKit.ShowError(this, ex);
            }
        }

        private void SaveHours()
        {
            _hours.EndEdit();
            var list = new List<DoctorWorkingHours>();

            foreach (DataGridViewRow row in _hours.Rows)
            {
                if (row.IsNewRow) continue;
                string dayName = Convert.ToString(row.Cells["Day"].Value);
                int day = Enumerable.Range(1, 7).FirstOrDefault(d => DoctorScheduleService.DayName(d) == dayName);
                TimeSpan start, end;
                int slot;

                if (day == 0 ||
                    !TimeSpan.TryParseExact(Convert.ToString(row.Cells["Start"].Value), @"hh\:mm", CultureInfo.InvariantCulture, out start) ||
                    !TimeSpan.TryParseExact(Convert.ToString(row.Cells["End"].Value), @"hh\:mm", CultureInfo.InvariantCulture, out end) ||
                    !int.TryParse(Convert.ToString(row.Cells["Slot"].Value), out slot))
                {
                    MessageBox.Show(this, "Ligne " + (row.Index + 1) + " invalide : jour, heures au format HH:mm et durée en minutes.",
                        "Horaires", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                list.Add(new DoctorWorkingHours { DayOfWeek = day, StartTime = start, EndTime = end, SlotMinutes = slot });
            }

            try
            {
                _service.SaveWeeklyHours(_session.UserId, DoctorId, list);
                MessageBox.Show(this, "Horaires enregistrés.", "CabiNet", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadDoctor();
            }
            catch (Exception ex)
            {
                UiKit.ShowError(this, ex);
            }
        }

        private void AddAbsence()
        {
            if (DoctorId <= 0) return;

            using (var form = new Form
            {
                Text = "Déclarer une absence",
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ClientSize = new Size(440, 260),
                BackColor = Color.White,
                Font = new Font("Segoe UI", 9.5F)
            })
            {
                var start = new DateTimePicker { Left = 20, Top = 40, Width = 400, Format = DateTimePickerFormat.Custom, CustomFormat = "dddd dd/MM/yyyy HH:mm", Value = DateTime.Today.AddDays(1).AddHours(8) };
                var end = new DateTimePicker { Left = 20, Top = 100, Width = 400, Format = DateTimePickerFormat.Custom, CustomFormat = "dddd dd/MM/yyyy HH:mm", Value = DateTime.Today.AddDays(1).AddHours(18) };
                var reason = new ComboBox { Left = 20, Top = 160, Width = 400, DropDownStyle = ComboBoxStyle.DropDown };
                reason.Items.AddRange(new object[] { "Congé", "Formation", "Congrès", "Maladie", "Garde hospitalière", "Raison personnelle" });
                var ok = UiKit.Button("Enregistrer", UiKit.ButtonKind.Primary, 120);
                var cancel = UiKit.Button("Annuler", UiKit.ButtonKind.Secondary, 100);
                ok.Location = new Point(300, 208); cancel.Location = new Point(190, 208);
                ok.DialogResult = DialogResult.OK; cancel.DialogResult = DialogResult.Cancel;
                form.Controls.AddRange(new Control[]
                {
                    new Label { Text = "Début", Left = 20, Top = 16, Width = 200 }, start,
                    new Label { Text = "Fin", Left = 20, Top = 76, Width = 200 }, end,
                    new Label { Text = "Motif", Left = 20, Top = 136, Width = 200 }, reason, ok, cancel
                });
                form.AcceptButton = ok; form.CancelButton = cancel;

                if (form.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    var impacted = _service.AddAbsence(_session.UserId, new DoctorAbsence
                    {
                        DoctorId = DoctorId,
                        StartDate = start.Value,
                        EndDate = end.Value,
                        Reason = reason.Text
                    });

                    if (impacted.Count > 0)
                    {
                        UiKit.ShowGridDialog(this,
                            "⚠ " + impacted.Count + " rendez-vous déjà planifié(s) pendant cette absence — à reporter",
                            impacted,
                            UiKit.Column("AppointmentDate", "Date", 22, "dd/MM/yyyy HH:mm"),
                            UiKit.Column("PatientName", "Patient", 30),
                            UiKit.Column("PatientPhone", "Téléphone", 20),
                            UiKit.Column("Reason", "Motif", 28));
                    }

                    LoadDoctor();
                }
                catch (Exception ex)
                {
                    UiKit.ShowError(this, ex);
                }
            }
        }

        private void DeleteAbsence()
        {
            var a = _absences.CurrentRow == null ? null : _absences.CurrentRow.DataBoundItem as DoctorAbsence;
            if (a == null) return;
            if (!UiKit.Confirm(this, "Supprimer l'absence du " + a.StartDate.ToString("dd/MM/yyyy") + " ?")) return;

            try
            {
                _service.DeleteAbsence(_session.UserId, a.DoctorAbsenceId);
                LoadDoctor();
            }
            catch (Exception ex)
            {
                UiKit.ShowError(this, ex);
            }
        }
    }
}
