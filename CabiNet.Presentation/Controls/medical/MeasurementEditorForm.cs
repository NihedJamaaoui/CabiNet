using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using CabiNet.Models.Entities;

namespace CabiNet.Presentation.Controls.Medical
{
    /// <summary>Fenêtre de saisie d'une mesure médicale.</summary>
    internal sealed class MeasurementEditorForm : Form
    {
        private readonly ComboBox _typeCombo;
        private readonly NumericUpDown _valueInput;
        private readonly DateTimePicker _dateInput;
        private readonly TextBox _notesInput;

        public int SelectedMeasurementTypeId
        {
            get
            {
                var selected = _typeCombo.SelectedItem as MeasurementType;
                return selected == null ? 0 : selected.MeasurementTypeId;
            }
        }

        public decimal MeasurementValue { get { return _valueInput.Value; } }
        public DateTime RecordedAt { get { return _dateInput.Value; } }
        public string Notes { get { return _notesInput.Text.Trim(); } }

        // Le type actuellement affiché dans le dossier est présélectionné.
        public MeasurementEditorForm(List<MeasurementType> types, int selectedTypeId)
        {
            if (types == null) throw new ArgumentNullException("types");

            Text = "Nouvelle mesure médicale";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(520, 440);
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9F);

            Color navy = Color.FromArgb(25, 52, 82);
            Color teal = Color.FromArgb(25, 132, 153);

            var title = new Label
            {
                Text = "Enregistrer une mesure",
                Left = 24,
                Top = 20,
                Width = 460,
                Height = 36,
                Font = new Font("Segoe UI", 17F, FontStyle.Bold),
                ForeColor = navy
            };
            Controls.Add(title);

            AddLabel("Type de mesure", 28, 82, navy);
            _typeCombo = new ComboBox
            {
                Left = 28,
                Top = 106,
                Width = 455,
                Height = 32,
                DropDownStyle = ComboBoxStyle.DropDownList,
                DataSource = types,
                DisplayMember = "Name",
                ValueMember = "MeasurementTypeId"
            };
            Controls.Add(_typeCombo);

            // Sélectionner le type transmis par PatientMedicalRecordControl.
            if (selectedTypeId > 0 &&
                types.Any(t => t.MeasurementTypeId == selectedTypeId))
            {
                _typeCombo.SelectedValue = selectedTypeId;
            }
            else if (_typeCombo.Items.Count > 0)
            {
                _typeCombo.SelectedIndex = 0;
            }

            AddLabel("Valeur mesurée", 28, 158, navy);
            _valueInput = new NumericUpDown
            {
                Left = 28,
                Top = 182,
                Width = 455,
                Height = 32,
                DecimalPlaces = 3,
                Minimum = 0.001m,
                Maximum = 999999999.999m,
                Increment = 0.1m,
                ThousandsSeparator = true
            };
            Controls.Add(_valueInput);

            AddLabel("Date et heure de mesure", 28, 234, navy);
            _dateInput = new DateTimePicker
            {
                Left = 28,
                Top = 258,
                Width = 455,
                Height = 32,
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "dd/MM/yyyy HH:mm",
                ShowUpDown = true,
                Value = DateTime.Now
            };
            Controls.Add(_dateInput);

            AddLabel("Notes (facultatif — 500 caractères maximum)", 28, 310, navy);
            _notesInput = new TextBox
            {
                Left = 28,
                Top = 334,
                Width = 455,
                Height = 48,
                Multiline = true,
                MaxLength = 500,
                ScrollBars = ScrollBars.Vertical
            };
            Controls.Add(_notesInput);

            var cancel = new Button
            {
                Text = "Annuler",
                Left = 282,
                Top = 395,
                Width = 95,
                Height = 32,
                DialogResult = DialogResult.Cancel,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = navy,
                Cursor = Cursors.Hand
            };
            var save = new Button
            {
                Text = "Enregistrer",
                Left = 388,
                Top = 395,
                Width = 95,
                Height = 32,
                FlatStyle = FlatStyle.Flat,
                BackColor = teal,
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            save.FlatAppearance.BorderSize = 0;
            save.Click += (s, e) =>
            {
                if (SelectedMeasurementTypeId <= 0)
                {
                    MessageBox.Show("Sélectionnez un type de mesure.", "Validation",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (_dateInput.Value > DateTime.Now.AddMinutes(5))
                {
                    MessageBox.Show("La date ne peut pas être dans le futur.", "Validation",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            };
            Controls.Add(cancel);
            Controls.Add(save);
            AcceptButton = save;
            CancelButton = cancel;
        }

        // Compatibilité avec les éventuels autres appels existants.
        public MeasurementEditorForm(List<MeasurementType> types)
            : this(types, 0)
        {
        }

        private void AddLabel(string text, int left, int top, Color color)
        {
            Controls.Add(new Label
            {
                Text = text,
                Left = left,
                Top = top,
                Width = 455,
                Height = 21,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = color
            });
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            // 
            // MeasurementEditorForm
            // 
            this.ClientSize = new System.Drawing.Size(282, 253);
            this.Name = "MeasurementEditorForm";
            this.Load += new System.EventHandler(this.MeasurementEditorForm_Load);
            this.ResumeLayout(false);

        }

        private void MeasurementEditorForm_Load(object sender, EventArgs e)
        {

        }
    }
}
