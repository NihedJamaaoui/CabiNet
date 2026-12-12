using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using CabiNet.Business.Services;
using CabiNet.Models;
using CabiNet.Models.DTOs;
using CabiNet.Models.Entities;
using CabiNet.Presentation.Infrastructure;

namespace CabiNet.Presentation.Controls.Reception
{
    /// <summary>
    /// Prise / modification de rendez-vous par le secrétariat.
    /// La disponibilité est vérifiée en direct à chaque changement
    /// (médecin, date, heure, durée, patient) et le bouton
    /// « Prochains créneaux libres » propose des alternatives.
    /// </summary>
    internal sealed class ReceptionAppointmentEditorForm : Form
    {
        private static readonly string[] CommonReasons =
        {
            "Consultation", "Première consultation", "Consultation de contrôle",
            "Résultats d'analyses", "Renouvellement d'ordonnance", "Certificat médical",
            "Vaccination", "Suivi maladie chronique"
        };

        private readonly UserSession _session;
        private readonly Appointment _existing;
        private readonly ReceptionAppointmentService _service = new ReceptionAppointmentService();
        private readonly PatientManagementService _patients = new PatientManagementService();

        private readonly RadioButton _knownPatient = new RadioButton();
        private readonly RadioButton _newPatient = new RadioButton();
        private readonly TextBox _patientSearch = new TextBox();
        private readonly ListBox _patientResults = new ListBox();
        private readonly Button _createPatient;
        private readonly TextBox _freeName = new TextBox();
        private readonly TextBox _freePhone = new TextBox();
        private readonly Label _selectedPatient = new Label();

        private readonly ComboBox _doctor = new ComboBox();
        private readonly DateTimePicker _date = new DateTimePicker();
        private readonly DateTimePicker _time = new DateTimePicker();
        private readonly NumericUpDown _duration = new NumericUpDown();
        private readonly ComboBox _reason = new ComboBox();
        private readonly TextBox _notes = new TextBox();
        private readonly CheckBox _confirmed = new CheckBox();
        private readonly Label _availability = new Label();
        private readonly ListBox _suggestions = new ListBox();
        private readonly Timer _debounce = new Timer { Interval = 350 };

        private int? _patientId;
        private bool _loading;
        private bool _binding;

        public int SavedAppointmentId { get; private set; }

        public ReceptionAppointmentEditorForm(
            UserSession session, Appointment existing, int? presetDoctorId, DateTime? presetStart, int? presetPatientId)
        {
            _session = session ?? throw new ArgumentNullException("session");
            _existing = existing;

            Text = existing == null ? "Nouveau rendez-vous" : "Modifier / reporter le rendez-vous";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(900, 600);
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9.5F);

            Controls.Add(new Label
            {
                Text = existing == null ? "Prendre un rendez-vous" : "Rendez-vous n° " + existing.AppointmentId,
                Left = 24, Top = 14, Width = 600, Height = 34,
                Font = new Font("Segoe UI", 16F, FontStyle.Bold), ForeColor = UiKit.Navy
            });

            // ---------------- PATIENT (colonne gauche) ----------------
            int x = 24, y = 58;
            Controls.Add(Heading("1. Patient", x, y));
            y += 30;

            _knownPatient.Text = "Patient enregistré";
            _knownPatient.SetBounds(x, y, 160, 24);
            _knownPatient.Checked = true;
            _newPatient.Text = "Sans dossier (1er contact)";
            _newPatient.SetBounds(x + 170, y, 220, 24);
            _knownPatient.CheckedChanged += (s, e) => TogglePatientMode();
            Controls.Add(_knownPatient);
            Controls.Add(_newPatient);
            y += 30;

            _patientSearch.SetBounds(x, y, 270, 26);
            _createPatient = UiKit.Button("+ Dossier", UiKit.ButtonKind.Secondary, 110);
            _createPatient.Location = new Point(x + 280, y - 4);
            _createPatient.Click += CreatePatient_Click;
            _createPatient.Enabled = session.HasPermission(PatientManagementService.PermissionCreate);
            Controls.Add(_patientSearch);
            Controls.Add(_createPatient);
            y += 32;

            _patientResults.SetBounds(x, y, 390, 150);
            _patientResults.SelectedIndexChanged += (s, e) => SelectPatientFromList();
            Controls.Add(_patientResults);

            var searchTimer = new Timer { Interval = 300 };
            searchTimer.Tick += (s, e) => { searchTimer.Stop(); SearchPatients(); };
            _patientSearch.TextChanged += (s, e) => { searchTimer.Stop(); searchTimer.Start(); };

            y += 156;
            _selectedPatient.SetBounds(x, y, 390, 22);
            _selectedPatient.ForeColor = UiKit.Teal;
            _selectedPatient.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            Controls.Add(_selectedPatient);

            y += 30;
            Controls.Add(SmallLabel("Nom complet (patient sans dossier)", x, y));
            _freeName.SetBounds(x, y + 22, 230, 26);
            _freeName.MaxLength = 201;
            Controls.Add(SmallLabel("Téléphone", x + 240, y));
            _freePhone.SetBounds(x + 240, y + 22, 150, 26);
            _freePhone.MaxLength = 30;
            Controls.Add(_freeName);
            Controls.Add(_freePhone);

            y += 60;
            Controls.Add(Heading("Motif et notes", x, y));
            y += 28;
            _reason.SetBounds(x, y, 390, 26);
            _reason.DropDownStyle = ComboBoxStyle.DropDown;
            _reason.Items.AddRange(CommonReasons);
            _reason.MaxLength = 500;
            Controls.Add(_reason);
            y += 32;
            _notes.SetBounds(x, y, 390, 50);
            _notes.Multiline = true;
            _notes.MaxLength = 500;
            Controls.Add(_notes);

            // ---------------- CRÉNEAU (colonne droite) ----------------
            x = 450; y = 58;
            Controls.Add(Heading("2. Médecin et créneau", x, y));
            y += 30;
            Controls.Add(SmallLabel("Médecin", x, y));
            _doctor.SetBounds(x, y + 22, 420, 26);
            _doctor.DropDownStyle = ComboBoxStyle.DropDownList;
            Controls.Add(_doctor);
            y += 56;

            Controls.Add(SmallLabel("Date", x, y));
            _date.SetBounds(x, y + 22, 200, 26);
            _date.Format = DateTimePickerFormat.Custom;
            _date.CustomFormat = "ddd dd/MM/yyyy";
            Controls.Add(_date);

            Controls.Add(SmallLabel("Heure", x + 210, y));
            _time.SetBounds(x + 210, y + 22, 100, 26);
            _time.Format = DateTimePickerFormat.Custom;
            _time.CustomFormat = "HH:mm";
            _time.ShowUpDown = true;
            Controls.Add(_time);

            Controls.Add(SmallLabel("Durée (min)", x + 320, y));
            _duration.SetBounds(x + 320, y + 22, 100, 26);
            _duration.Minimum = 10; _duration.Maximum = 240; _duration.Increment = 5; _duration.Value = 30;
            Controls.Add(_duration);
            y += 58;

            _availability.SetBounds(x, y, 420, 46);
            _availability.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            _availability.Padding = new Padding(8, 4, 8, 4);
            Controls.Add(_availability);
            y += 54;

            var suggest = UiKit.Button("🔍  Prochains créneaux libres", UiKit.ButtonKind.Secondary, 230);
            suggest.Location = new Point(x - 4, y);
            suggest.Click += (s, e) => LoadSuggestions();
            Controls.Add(suggest);
            y += 40;

            _suggestions.SetBounds(x, y, 420, 170);
            _suggestions.DoubleClick += (s, e) => ApplySuggestion();
            _suggestions.Click += (s, e) => ApplySuggestion();
            Controls.Add(_suggestions);
            y += 176;

            _confirmed.Text = "Rendez-vous déjà confirmé auprès du patient";
            _confirmed.SetBounds(x, y, 420, 24);
            _confirmed.Visible = existing == null;
            Controls.Add(_confirmed);

            var save = UiKit.Button("Enregistrer", UiKit.ButtonKind.Primary, 140);
            var cancel = UiKit.Button("Annuler", UiKit.ButtonKind.Secondary, 110);
            save.Location = new Point(740, 548);
            cancel.Location = new Point(620, 548);
            cancel.DialogResult = DialogResult.Cancel;
            save.Click += Save_Click;
            Controls.Add(save);
            Controls.Add(cancel);
            CancelButton = cancel;

            // ---------------- ÉVÉNEMENTS ----------------
            _debounce.Tick += (s, e) => { _debounce.Stop(); RefreshAvailability(); };
            EventHandler changed = (s, e) => { if (!_loading) { _debounce.Stop(); _debounce.Start(); } };
            _doctor.SelectedIndexChanged += changed;
            _date.ValueChanged += changed;
            _time.ValueChanged += changed;
            _duration.ValueChanged += changed;

            LoadInitial(presetDoctorId, presetStart, presetPatientId);
        }

        // ==========================================
        // INITIALISATION
        // ==========================================

        private void LoadInitial(int? presetDoctorId, DateTime? presetStart, int? presetPatientId)
        {
            _loading = true;
            try
            {
                var doctors = _service.GetDoctors(_session.UserId);
                _doctor.DataSource = doctors;
                _doctor.DisplayMember = "DisplayName";
                _doctor.ValueMember = "DoctorId";

                DateTime start = presetStart ?? NextQuarter(DateTime.Now.AddMinutes(30));
                int? doctorId = presetDoctorId;

                if (_existing != null)
                {
                    doctorId = _existing.DoctorId;
                    start = _existing.AppointmentDate;
                    _duration.Value = Math.Max(_duration.Minimum, Math.Min(_duration.Maximum, _existing.DurationMinutes));
                    _reason.Text = _existing.Reason;
                    _notes.Text = _existing.Notes;

                    if (_existing.PatientId.HasValue)
                        SetPatient(_existing.PatientId.Value, _existing.PatientNameSnapshot);
                    else
                    {
                        _newPatient.Checked = true;
                        _freeName.Text = _existing.PatientNameSnapshot;
                        _freePhone.Text = _existing.PatientPhoneSnapshot;
                    }
                }
                else if (presetPatientId.HasValue)
                {
                    var p = _patients.GetById(_session.UserId, presetPatientId.Value);
                    if (p != null) SetPatient(p.PatientId, p.LastName + " " + p.FirstName);
                }

                if (doctorId.HasValue && doctors.Any(d => d.DoctorId == doctorId.Value))
                    _doctor.SelectedValue = doctorId.Value;

                _date.Value = start.Date;
                _time.Value = DateTime.Today + start.TimeOfDay;
                TogglePatientMode();
                SearchPatients();
            }
            catch (Exception ex)
            {
                UiKit.ShowError(this, ex);
            }
            finally
            {
                _loading = false;
            }

            RefreshAvailability();
        }

        // ==========================================
        // PATIENT
        // ==========================================

        private void TogglePatientMode()
        {
            bool known = _knownPatient.Checked;
            _patientSearch.Enabled = known;
            _patientResults.Enabled = known;
            _createPatient.Enabled = known && _session.HasPermission(PatientManagementService.PermissionCreate);
            _freeName.Enabled = !known;
            _freePhone.Enabled = !known;
            if (!known) { _patientId = null; _selectedPatient.Text = "Le dossier sera créé à l'arrivée du patient."; }
            else if (!_patientId.HasValue) _selectedPatient.Text = "Aucun patient sélectionné.";
            if (!_loading) { _debounce.Stop(); _debounce.Start(); }
        }

        private void SearchPatients()
        {
            try
            {
                var rows = _patients.Search(_session.UserId, _patientSearch.Text, false).Take(80).ToList();
                _binding = true;
                _patientResults.DataSource = null;
                _patientResults.DisplayMember = "Display";
                _patientResults.DataSource = rows.Select(r => new PatientItem(r)).ToList();
                _patientResults.ClearSelected();
                if (_patientId.HasValue)
                {
                    for (int i = 0; i < _patientResults.Items.Count; i++)
                        if (((PatientItem)_patientResults.Items[i]).Row.PatientId == _patientId.Value)
                            _patientResults.SelectedIndex = i;
                }
            }
            catch (Exception ex)
            {
                _selectedPatient.Text = ex.Message;
            }
            finally
            {
                _binding = false;
            }
        }

        private void SelectPatientFromList()
        {
            if (_binding) return;
            var item = _patientResults.SelectedItem as PatientItem;
            if (item == null) return;
            SetPatient(item.Row.PatientId, item.Row.FullName);
            if (!_loading) { _debounce.Stop(); _debounce.Start(); }
        }

        private void SetPatient(int id, string name)
        {
            _patientId = id;
            _knownPatient.Checked = true;
            _selectedPatient.Text = "✔ Patient : " + name;
        }

        private void CreatePatient_Click(object sender, EventArgs e)
        {
            using (var form = new PatientEditorForm(_session, null))
            {
                if (form.ShowDialog(this) == DialogResult.OK && form.SavedPatientId > 0)
                {
                    var p = _patients.GetById(_session.UserId, form.SavedPatientId);
                    _patientSearch.Text = p == null ? "" : p.MedicalRecordNumber;
                    SetPatient(form.SavedPatientId, p == null ? "nouveau patient" : p.LastName + " " + p.FirstName);
                    SearchPatients();
                }
            }
        }

        // ==========================================
        // DISPONIBILITÉ
        // ==========================================

        private int SelectedDoctorId
        {
            get
            {
                var d = _doctor.SelectedItem as DoctorOption;
                return d == null ? 0 : d.DoctorId;
            }
        }

        private DateTime SelectedStart
        {
            get { return _date.Value.Date + new TimeSpan(_time.Value.Hour, _time.Value.Minute, 0); }
        }

        private void RefreshAvailability()
        {
            if (SelectedDoctorId <= 0)
            {
                SetAvailability(false, "Sélectionnez un médecin.");
                return;
            }

            try
            {
                var result = _service.CheckAvailability(_session.UserId, SelectedDoctorId, SelectedStart,
                    (int)_duration.Value, _knownPatient.Checked ? _patientId : null,
                    _existing == null ? (int?)null : _existing.AppointmentId);
                SetAvailability(result.IsAvailable, result.Message);
            }
            catch (Exception ex)
            {
                SetAvailability(false, ex.Message);
            }
        }

        private void SetAvailability(bool ok, string message)
        {
            _availability.Text = (ok ? "✔  " : "✖  ") + message;
            _availability.ForeColor = ok ? UiKit.Success : UiKit.Danger;
            _availability.BackColor = ok ? UiKit.SuccessSoft : UiKit.DangerSoft;
        }

        private void LoadSuggestions()
        {
            if (SelectedDoctorId <= 0)
            {
                SetAvailability(false, "Sélectionnez un médecin.");
                return;
            }

            try
            {
                DateTime from = SelectedStart < DateTime.Now ? DateTime.Now : SelectedStart;
                List<DateTime> slots = _service.FindNextAvailableSlots(_session.UserId, SelectedDoctorId, from,
                    (int)_duration.Value, _knownPatient.Checked ? _patientId : null, 12);

                _suggestions.Items.Clear();
                foreach (var s in slots) _suggestions.Items.Add(new SlotItem(s));

                if (slots.Count == 0)
                    _suggestions.Items.Add("Aucun créneau libre dans les 60 prochains jours.");
            }
            catch (Exception ex)
            {
                UiKit.ShowError(this, ex);
            }
        }

        private void ApplySuggestion()
        {
            var item = _suggestions.SelectedItem as SlotItem;
            if (item == null) return;
            _loading = true;
            _date.Value = item.Start.Date;
            _time.Value = DateTime.Today + item.Start.TimeOfDay;
            _loading = false;
            RefreshAvailability();
        }

        // ==========================================
        // ENREGISTREMENT
        // ==========================================

        private void Save_Click(object sender, EventArgs e)
        {
            if (_knownPatient.Checked && !_patientId.HasValue)
            {
                MessageBox.Show(this, "Sélectionnez un patient dans la liste ou choisissez « Sans dossier ».",
                    "Patient", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var appointment = new Appointment
            {
                AppointmentId = _existing == null ? 0 : _existing.AppointmentId,
                PatientId = _knownPatient.Checked ? _patientId : null,
                PatientNameSnapshot = _knownPatient.Checked ? null : _freeName.Text,
                PatientPhoneSnapshot = _knownPatient.Checked ? null : _freePhone.Text,
                DoctorId = SelectedDoctorId,
                AppointmentDate = SelectedStart,
                DurationMinutes = (int)_duration.Value,
                Reason = _reason.Text,
                Notes = _notes.Text
            };

            try
            {
                if (_existing == null)
                {
                    SavedAppointmentId = _service.Create(_session.UserId, appointment, _confirmed.Checked);
                }
                else
                {
                    _service.Update(_session.UserId, appointment);
                    SavedAppointmentId = appointment.AppointmentId;
                }

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                UiKit.ShowError(this, ex);
                RefreshAvailability();
            }
        }

        // ==========================================
        // OUTILS
        // ==========================================

        private static Label Heading(string text, int x, int y)
        {
            return new Label
            {
                Text = text, Left = x, Top = y, Width = 400, Height = 26,
                Font = new Font("Segoe UI Semibold", 11F), ForeColor = UiKit.Teal
            };
        }

        private static Label SmallLabel(string text, int x, int y)
        {
            return new Label
            {
                Text = text, Left = x, Top = y, Width = 230, Height = 20,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = UiKit.Navy
            };
        }

        private static DateTime NextQuarter(DateTime value)
        {
            int add = (15 - value.Minute % 15) % 15;
            var r = value.AddMinutes(add);
            return new DateTime(r.Year, r.Month, r.Day, r.Hour, r.Minute, 0);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _debounce.Dispose();
            base.OnFormClosed(e);
        }

        private sealed class PatientItem
        {
            public PatientItem(PatientListRow row) { Row = row; }
            public PatientListRow Row { get; private set; }
            public string Display
            {
                get { return Row.FullName + "  •  " + Row.MedicalRecordNumber + "  •  " + Row.AgeText + "  •  " + Row.Phone; }
            }
            public override string ToString() { return Display; }
        }

        private sealed class SlotItem
        {
            public SlotItem(DateTime start) { Start = start; }
            public DateTime Start { get; private set; }
            public override string ToString()
            {
                return Start.ToString("dddd dd MMMM yyyy  —  HH:mm");
            }
        }
    }
}
