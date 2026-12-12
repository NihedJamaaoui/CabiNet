
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using CabiNet.Models.Entities;

namespace CabiNet.Presentation.Controls.Medical
{
    internal class ConsultationEditorForm : Form
    {
        private readonly List<Patient> _patients;
        private readonly Consultation _existing;

        // Contexte transmis depuis le dossier médical ou le rendez-vous.
        private readonly int? _patientId;
        private readonly int? _appointmentId;

        private ComboBox _patient;
        private DateTimePicker _date;

        private TextBox _reason;
        private TextBox _symptoms;
        private TextBox _diagnosis;
        private TextBox _conclusion;
        private TextBox _appointmentIdText;

        public Consultation Result { get; private set; }

        // Constructeur conservé pour les anciens appels.
        public ConsultationEditorForm(
            List<Patient> patients,
            Consultation existing)
            : this(patients, existing, null, null)
        {
        }

        // Nouveau constructeur pour le dossier médical et les rendez-vous.
        public ConsultationEditorForm(
            List<Patient> patients,
            Consultation existing,
            int? patientId,
            int? appointmentId)
        {
            _patients = patients ?? new List<Patient>();
            _existing = existing;

            if (patientId.HasValue && patientId.Value <= 0)
                throw new ArgumentException("Identifiant patient invalide.");

            if (appointmentId.HasValue && appointmentId.Value <= 0)
                throw new ArgumentException("Identifiant rendez-vous invalide.");

            // En modification, les identifiants viennent de la consultation.
            if (_existing != null)
            {
                if (patientId.HasValue &&
                    patientId.Value != _existing.PatientId)
                {
                    throw new InvalidOperationException(
                        "Le patient transmis ne correspond pas à la consultation.");
                }

                if (appointmentId.HasValue &&
                    appointmentId != _existing.AppointmentId)
                {
                    throw new InvalidOperationException(
                        "Le rendez-vous transmis ne correspond pas à la consultation.");
                }

                _patientId = _existing.PatientId;
                _appointmentId = _existing.AppointmentId;
            }
            else
            {
                _patientId = patientId;
                _appointmentId = appointmentId;
            }

            // Vérifier que le patient transmis existe dans la liste.
            if (_patientId.HasValue &&
                !_patients.Any(p => p.PatientId == _patientId.Value))
            {
                throw new InvalidOperationException(
                    "Le patient demandé est absent de la liste des patients actifs.");
            }

            BuildUi();
            LoadValues();
        }

        // =========================================================
        // CONSTRUCTION DE L'INTERFACE
        // =========================================================
        private void BuildUi()
        {
            Text = _existing == null
                ? "Nouvelle consultation"
                : "Modifier la consultation";

            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            ClientSize = new Size(720, 735);
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9F);

            var navy = Color.FromArgb(25, 52, 82);
            var teal = Color.FromArgb(25, 132, 153);

            // Titre
            var title = new Label
            {
                Text = Text,
                Left = 24,
                Top = 18,
                Width = 660,
                Height = 38,
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = navy
            };

            Controls.Add(title);

            int y = 72;

            // -----------------------------------------------------
            // PATIENT
            // -----------------------------------------------------
            AddLabel("Patient *", 24, y);

            _patient = new ComboBox
            {
                Left = 24,
                Top = y + 23,
                Width = 660,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10F),
                DataSource = _patients,
                DisplayMember = "LastName",
                ValueMember = "PatientId",
                FormattingEnabled = true
            };

            _patient.Format += (sender, args) =>
            {
                var patient = args.ListItem as Patient;

                if (patient != null)
                {
                    args.Value =
                        patient.LastName + " " +
                        patient.FirstName + " — " +
                        patient.MedicalRecordNumber;
                }
            };

            Controls.Add(_patient);

            // Patient verrouillé si le formulaire vient du dossier
            // ou si une consultation existante est modifiée.
            if (_patientId.HasValue || _existing != null)
                _patient.Enabled = false;

            y += 72;

            // -----------------------------------------------------
            // DATE ET HEURE
            // -----------------------------------------------------
            AddLabel("Date et heure", 24, y);

            _date = new DateTimePicker
            {
                Left = 24,
                Top = y + 23,
                Width = 250,
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "dd/MM/yyyy HH:mm",
                ShowUpDown = true,
                Font = new Font("Segoe UI", 10F)
            };

            Controls.Add(_date);

            // -----------------------------------------------------
            // RENDEZ-VOUS
            // -----------------------------------------------------
            AddLabel("Rendez-vous associé", 320, y);

            _appointmentIdText = new TextBox
            {
                Left = 320,
                Top = y + 23,
                Width = 250,
                Font = new Font("Segoe UI", 10F),
                ReadOnly = true,
                BackColor = Color.FromArgb(245, 247, 250),
                TabStop = false
            };

            Controls.Add(_appointmentIdText);

            y += 72;

            // -----------------------------------------------------
            // MOTIF
            // -----------------------------------------------------
            AddLabel("Motif de consultation *", 24, y);

            _reason = AddTextBox(y + 23, 660, 54);

            y += 94;

            // -----------------------------------------------------
            // SYMPTÔMES
            // -----------------------------------------------------
            AddLabel("Symptômes", 24, y);

            _symptoms = AddTextBox(y + 23, 660, 74, true);

            y += 114;

            // -----------------------------------------------------
            // DIAGNOSTIC
            // -----------------------------------------------------
            AddLabel("Diagnostic", 24, y);

            _diagnosis = AddTextBox(y + 23, 660, 74, true);

            y += 114;

            // -----------------------------------------------------
            // CONCLUSION
            // -----------------------------------------------------
            AddLabel("Conclusion / conduite à tenir", 24, y);

            _conclusion = AddTextBox(y + 23, 660, 74, true);

            // -----------------------------------------------------
            // INFORMATION
            // -----------------------------------------------------
            var hint = new Label
            {
                Text =
                    "La consultation est enregistrée en brouillon. " +
                    "Le diagnostic est obligatoire pour la terminer.",
                Left = 24,
                Top = 642,
                Width = 660,
                Height = 24,
                ForeColor = Color.DimGray,
                Font = new Font("Segoe UI", 8.5F)
            };

            Controls.Add(hint);

            // -----------------------------------------------------
            // BOUTONS
            // -----------------------------------------------------
            var save = new Button
            {
                Text = "Enregistrer le brouillon",
                Left = 390,
                Top = 680,
                Width = 175,
                Height = 34,
                BackColor = teal,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            save.FlatAppearance.BorderSize = 0;

            var cancel = new Button
            {
                Text = "Annuler",
                Left = 575,
                Top = 680,
                Width = 109,
                Height = 34,
                DialogResult = DialogResult.Cancel,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };

            Controls.AddRange(new Control[] { save, cancel });

            save.Click += (sender, args) => SaveResult();

            AcceptButton = save;
            CancelButton = cancel;
        }

        // =========================================================
        // LABEL
        // =========================================================
        private void AddLabel(string text, int x, int y)
        {
            Controls.Add(new Label
            {
                Text = text,
                Left = x,
                Top = y,
                Width = 660,
                Height = 20,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(65, 75, 85)
            });
        }

        // =========================================================
        // TEXTBOX
        // =========================================================
        private TextBox AddTextBox(
            int top,
            int width,
            int height,
            bool multiline = false)
        {
            var box = new TextBox
            {
                Left = 24,
                Top = top,
                Width = width,
                Height = height,
                Multiline = multiline,
                ScrollBars = multiline
                    ? ScrollBars.Vertical
                    : ScrollBars.None,
                Font = new Font("Segoe UI", 9.5F)
            };

            Controls.Add(box);

            return box;
        }

        // =========================================================
        // CHARGER LES VALEURS
        // =========================================================
        private void LoadValues()
        {
            // Consultation existante.
            if (_existing != null)
            {
                _patient.SelectedValue = _existing.PatientId;

                _date.Value = _existing.ConsultationDate;

                _reason.Text = _existing.Reason ?? "";
                _symptoms.Text = _existing.Symptoms ?? "";
                _diagnosis.Text = _existing.Diagnosis ?? "";
                _conclusion.Text = _existing.Conclusion ?? "";

                _appointmentIdText.Text =
                    _existing.AppointmentId.HasValue
                        ? _existing.AppointmentId.Value.ToString()
                        : "Aucun rendez-vous";

                return;
            }

            // Nouvelle consultation.
            _date.Value = DateTime.Now;

            if (_patientId.HasValue)
                _patient.SelectedValue = _patientId.Value;

            _appointmentIdText.Text =
                _appointmentId.HasValue
                    ? _appointmentId.Value.ToString()
                    : "Aucun rendez-vous";
        }

        // =========================================================
        // CONSTRUIRE LE RÉSULTAT
        // =========================================================
        private void SaveResult()
        {
            if (_patient.SelectedValue == null)
            {
                MessageBox.Show(
                    "Sélectionnez un patient.",
                    "Consultation",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            int selectedPatientId =
                Convert.ToInt32(_patient.SelectedValue);

            // Vérification supplémentaire du patient verrouillé.
            if (_patientId.HasValue &&
                selectedPatientId != _patientId.Value)
            {
                MessageBox.Show(
                    "Le patient sélectionné ne correspond pas au dossier ouvert.",
                    "Consultation",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            string reason = _reason.Text.Trim();

            if (string.IsNullOrWhiteSpace(reason))
            {
                MessageBox.Show(
                    "Le motif de consultation est obligatoire.",
                    "Consultation",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                _reason.Focus();
                return;
            }

            if (reason.Length > 500)
            {
                MessageBox.Show(
                    "Le motif ne doit pas dépasser 500 caractères.",
                    "Consultation",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                _reason.Focus();
                return;
            }

            // Les identifiants proviennent uniquement du contexte
            // ou de la consultation existante, jamais d'une saisie libre.
            Result = new Consultation
            {
                ConsultationId = _existing == null
                    ? 0
                    : _existing.ConsultationId,

                PatientId = selectedPatientId,

                AppointmentId = _appointmentId,

                ConsultationDate = _date.Value,

                Reason = reason,

                Symptoms = _symptoms.Text.Trim(),

                Diagnosis = _diagnosis.Text.Trim(),

                Conclusion = _conclusion.Text.Trim(),

                Status = "Draft"
            };

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
