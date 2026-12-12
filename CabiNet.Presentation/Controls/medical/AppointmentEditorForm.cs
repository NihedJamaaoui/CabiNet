using System;
using System.Drawing;
using System.Windows.Forms;
using CabiNet.Models.Entities;

namespace CabiNet.Presentation.Controls.Medical
{
    /// <summary>Fenêtre de saisie d'un rendez-vous. Elle ne crée/modifie jamais un patient.</summary>
    internal class AppointmentEditorForm : Form
    {
        private readonly TextBox _patientName, _phone, _patientId, _reason, _notes;
        private readonly DateTimePicker _date;
        private readonly NumericUpDown _duration;

        public Appointment Result { get; private set; }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            // 
            // AppointmentEditorForm
            // 
            this.ClientSize = new System.Drawing.Size(282, 253);
            this.Name = "AppointmentEditorForm";
            this.Load += new System.EventHandler(this.AppointmentEditorForm_Load);
            this.ResumeLayout(false);

        }

        private void AppointmentEditorForm_Load(object sender, EventArgs e)
        {

        }

        public AppointmentEditorForm(Appointment source)
        {
            bool editing = source != null;
            Text = editing ? "Modifier le rendez-vous" : "Nouveau rendez-vous";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            ShowInTaskbar = false; ClientSize = new Size(560, 540);
            BackColor = Color.FromArgb(244, 247, 250);
            Font = new Font("Segoe UI", 9F);

            var title = new Label {
                Text = editing ? "Modifier les informations" : "Planifier un rendez-vous",
                Dock = DockStyle.Top, Height = 58, Padding = new Padding(20, 0, 0, 0),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI Semibold", 16F),
                ForeColor = Color.FromArgb(20, 43, 74),
                BackColor = Color.White
            };

            var layout = new TableLayoutPanel {
                Dock = DockStyle.Fill, Padding = new Padding(22, 16, 22, 12),
                ColumnCount = 2, RowCount = 8, BackColor = Color.FromArgb(244, 247, 250)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            _patientName = AddText(layout, 0, "Nom du patient *");
            _phone = AddText(layout, 1, "Téléphone");
            _patientId = AddText(layout, 2, "ID patient (facultatif)");
            _date = new DateTimePicker {
                Dock = DockStyle.Fill, Format = DateTimePickerFormat.Custom,
                CustomFormat = "dd/MM/yyyy HH:mm", Value = DateTime.Now.AddHours(1),
                Margin = new Padding(3, 6, 3, 6)
            };
            AddRow(layout, 3, "Date et heure", _date);

            _duration = new NumericUpDown {
                Minimum = 5, Maximum = 480, Increment = 5, Value = 30,
                Dock = DockStyle.Left, Width = 120, Margin = new Padding(3, 6, 3, 6)
            };
            AddRow(layout, 4, "Durée (minutes)", _duration);
            _reason = AddText(layout, 5, "Motif");
            _notes = AddText(layout, 6, "Notes");

            var hint = new Label {
                Text = "* Obligatoire. L'ID patient est facultatif : une réservation peut être saisie avant l'ouverture du dossier.",
                Dock = DockStyle.Fill, ForeColor = Color.FromArgb(100, 116, 139),
                AutoSize = false, Padding = new Padding(2, 7, 2, 0)
            };
            layout.Controls.Add(hint, 0, 7);
            layout.SetColumnSpan(hint, 2);

            var buttons = new FlowLayoutPanel {
                Dock = DockStyle.Bottom, Height = 58, FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(12), BackColor = Color.White
            };
            var save = new Button {
                Text = "Enregistrer", Width = 115, Height = 34,
                BackColor = Color.FromArgb(22, 125, 154), ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat, DialogResult = DialogResult.None
            };
            var cancel = new Button {
                Text = "Annuler", Width = 100, Height = 34,
                BackColor = Color.White, ForeColor = Color.FromArgb(20, 43, 74),
                FlatStyle = FlatStyle.Flat, DialogResult = DialogResult.Cancel
            };
            save.Click += Save_Click;
            buttons.Controls.Add(save); buttons.Controls.Add(cancel);

            Controls.Add(layout); Controls.Add(buttons); Controls.Add(title);
            AcceptButton = save; CancelButton = cancel;

            if (editing)
            {
                _patientName.Text = source.PatientNameSnapshot;
                _phone.Text = source.PatientPhoneSnapshot ?? "";
                _patientId.Text = source.PatientId.HasValue ? source.PatientId.Value.ToString() : "";
                _date.Value = source.AppointmentDate;
                _duration.Value = Math.Max(5, Math.Min(480, source.DurationMinutes));
                _reason.Text = source.Reason ?? "";
                _notes.Text = source.Notes ?? "";
            }
        }

        private TextBox AddText(TableLayoutPanel layout, int row, string label)
        {
            var box = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(3, 6, 3, 6) };
            AddRow(layout, row, label, box);
            return box;
        }

        private static void AddRow(TableLayoutPanel layout, int row, string label, Control control)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            var l = new Label {
                Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.FromArgb(51, 65, 85)
            };
            layout.Controls.Add(l, 0, row);
            layout.Controls.Add(control, 1, row);
        }

        private void Save_Click(object sender, EventArgs e)
        {
            int? patientId = null;
            if (!string.IsNullOrWhiteSpace(_patientId.Text))
            {
                int parsed;
                if (!int.TryParse(_patientId.Text.Trim(), out parsed) || parsed <= 0)
                {
                    MessageBox.Show("L'ID patient doit être un entier positif.",
                        "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    _patientId.Focus(); return;
                }
                patientId = parsed;
            }

            Result = new Appointment {
                PatientId = patientId,
                PatientNameSnapshot = _patientName.Text,
                PatientPhoneSnapshot = _phone.Text,
                AppointmentDate = _date.Value,
                DurationMinutes = Decimal.ToInt32(_duration.Value),
                Reason = _reason.Text,
                Notes = _notes.Text
            };

            if (string.IsNullOrWhiteSpace(Result.PatientNameSnapshot))
            {
                MessageBox.Show("Le nom du patient est obligatoire.",
                    "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _patientName.Focus(); return;
            }

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
