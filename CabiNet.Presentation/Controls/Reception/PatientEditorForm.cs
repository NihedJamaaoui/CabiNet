using System;
using System.Drawing;
using System.Windows.Forms;
using CabiNet.Business.Services;
using CabiNet.Models;
using CabiNet.Models.Entities;
using CabiNet.Presentation.Infrastructure;

namespace CabiNet.Presentation.Controls.Reception
{
    /// <summary>Création / modification d'une fiche patient par le secrétariat.</summary>
    internal sealed class PatientEditorForm : Form
    {
        private readonly UserSession _session;
        private readonly Patient _existing;
        private readonly PatientManagementService _service = new PatientManagementService();

        private readonly TextBox _lastName = new TextBox();
        private readonly TextBox _firstName = new TextBox();
        private readonly DateTimePicker _birth = new DateTimePicker();
        private readonly ComboBox _gender = new ComboBox();
        private readonly TextBox _phone = new TextBox();
        private readonly TextBox _email = new TextBox();
        private readonly TextBox _address = new TextBox();
        private readonly TextBox _emergencyName = new TextBox();
        private readonly TextBox _emergencyPhone = new TextBox();
        private readonly Label _ageHint = new Label();

        public int SavedPatientId { get; private set; }

        public PatientEditorForm(UserSession session, Patient existing)
        {
            _session = session ?? throw new ArgumentNullException("session");
            _existing = existing;

            Text = existing == null ? "Nouveau patient" : "Modifier le patient";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(720, 520);
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9.5F);

            var title = new Label
            {
                Text = existing == null ? "Créer un dossier patient" : "Dossier " + existing.MedicalRecordNumber,
                Left = 24, Top = 16, Width = 660, Height = 36,
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = UiKit.Navy
            };
            var subtitle = new Label
            {
                Text = existing == null
                    ? "Le numéro de dossier est attribué automatiquement. Les champs marqués * sont obligatoires."
                    : "Les modifications sont enregistrées avec la date de mise à jour.",
                Left = 24, Top = 52, Width = 660, Height = 22,
                ForeColor = UiKit.Muted
            };
            Controls.Add(title);
            Controls.Add(subtitle);

            _birth.Format = DateTimePickerFormat.Custom;
            _birth.CustomFormat = "dd/MM/yyyy";
            _birth.MaxDate = DateTime.Today;
            _birth.MinDate = DateTime.Today.AddYears(-130);
            _birth.Value = DateTime.Today.AddYears(-30);
            _birth.ValueChanged += (s, e) => UpdateAgeHint();

            _gender.DropDownStyle = ComboBoxStyle.DropDownList;
            _gender.Items.Add("");
            _gender.Items.AddRange(PatientManagementService.Genders);
            _gender.SelectedIndex = 0;

            _address.Multiline = true;
            _lastName.MaxLength = 100; _firstName.MaxLength = 100;
            _phone.MaxLength = 20; _email.MaxLength = 150; _address.MaxLength = 300;
            _emergencyName.MaxLength = 150; _emergencyPhone.MaxLength = 20;

            int left1 = 24, left2 = 372, w = 324, y = 90;
            AddField("Nom *", _lastName, left1, y, w);
            AddField("Prénom *", _firstName, left2, y, w);
            y += 62;
            AddField("Date de naissance *", _birth, left1, y, 200);
            _ageHint.SetBounds(left1 + 210, y + 26, 110, 24);
            _ageHint.ForeColor = UiKit.Teal;
            _ageHint.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            Controls.Add(_ageHint);
            AddField("Genre", _gender, left2, y, w);
            y += 62;
            AddField("Téléphone *", _phone, left1, y, w);
            AddField("E-mail", _email, left2, y, w);
            y += 62;
            AddField("Adresse", _address, left1, y, 672, 50);
            y += 86;

            var emergency = new Label
            {
                Text = "Contact d'urgence (obligatoire pour un patient mineur)",
                Left = left1, Top = y, Width = 660, Height = 22,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = UiKit.Teal
            };
            Controls.Add(emergency);
            y += 26;
            AddField("Nom du contact", _emergencyName, left1, y, w);
            AddField("Téléphone du contact", _emergencyPhone, left2, y, w);

            var save = UiKit.Button("Enregistrer", UiKit.ButtonKind.Primary, 130);
            var cancel = UiKit.Button("Annuler", UiKit.ButtonKind.Secondary, 110);
            save.Location = new Point(566, 466);
            cancel.Location = new Point(446, 466);
            cancel.DialogResult = DialogResult.Cancel;
            save.Click += Save_Click;
            Controls.Add(save);
            Controls.Add(cancel);
            AcceptButton = save;
            CancelButton = cancel;

            if (existing != null) Fill(existing);
            UpdateAgeHint();
        }

        private void AddField(string label, Control field, int left, int top, int width, int height = 0)
        {
            Controls.Add(new Label
            {
                Text = label, Left = left, Top = top, Width = width, Height = 22,
                ForeColor = UiKit.Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            });
            field.Left = left;
            field.Top = top + 24;
            field.Width = width;
            if (height > 0) field.Height = height;
            Controls.Add(field);
        }

        private void Fill(Patient p)
        {
            _lastName.Text = p.LastName;
            _firstName.Text = p.FirstName;
            if (p.DateOfBirth.HasValue && p.DateOfBirth.Value >= _birth.MinDate && p.DateOfBirth.Value <= _birth.MaxDate)
                _birth.Value = p.DateOfBirth.Value;
            int g = string.IsNullOrEmpty(p.Gender) ? 0 : _gender.Items.IndexOf(p.Gender);
            _gender.SelectedIndex = g < 0 ? 0 : g;
            _phone.Text = p.Phone;
            _email.Text = p.Email;
            _address.Text = p.Address;
            _emergencyName.Text = p.EmergencyContactName;
            _emergencyPhone.Text = p.EmergencyContactPhone;
        }

        private void UpdateAgeHint()
        {
            int age = Models.DTOs.PatientAge.Compute(_birth.Value);
            _ageHint.Text = age + " ans" + (age < 18 ? " (mineur)" : "");
            _ageHint.ForeColor = age < 18 ? UiKit.Warning : UiKit.Teal;
        }

        private Patient BuildPatient()
        {
            return new Patient
            {
                PatientId = _existing == null ? 0 : _existing.PatientId,
                MedicalRecordNumber = _existing == null ? null : _existing.MedicalRecordNumber,
                LastName = _lastName.Text,
                FirstName = _firstName.Text,
                DateOfBirth = _birth.Value.Date,
                Gender = _gender.SelectedItem as string == "" ? null : _gender.SelectedItem as string,
                Phone = _phone.Text,
                Email = _email.Text,
                Address = _address.Text,
                EmergencyContactName = _emergencyName.Text,
                EmergencyContactPhone = _emergencyPhone.Text
            };
        }

        private void Save_Click(object sender, EventArgs e)
        {
            try
            {
                var patient = BuildPatient();

                // Détection de doublon avant enregistrement.
                var duplicate = _service.FindProbableDuplicate(patient);
                if (duplicate != null)
                {
                    string msg = "Un dossier très proche existe déjà :" + Environment.NewLine + Environment.NewLine +
                        duplicate.LastName + " " + duplicate.FirstName + " — " + duplicate.MedicalRecordNumber +
                        (duplicate.DateOfBirth.HasValue ? " — né(e) le " + duplicate.DateOfBirth.Value.ToString("dd/MM/yyyy") : "") +
                        (duplicate.IsActive ? "" : " (archivé)") + Environment.NewLine + Environment.NewLine +
                        "Voulez-vous quand même enregistrer cette fiche ?";
                    if (!UiKit.Confirm(this, msg, "Doublon probable"))
                        return;
                }

                if (_existing == null)
                {
                    SavedPatientId = _service.Create(_session.UserId, patient);
                }
                else
                {
                    _service.Update(_session.UserId, patient);
                    SavedPatientId = patient.PatientId;
                }

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                UiKit.ShowError(this, ex);
            }
        }
    }
}
