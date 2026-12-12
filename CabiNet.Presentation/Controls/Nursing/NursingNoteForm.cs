using System;
using System.Drawing;
using System.Windows.Forms;
using CabiNet.Business.Services;
using CabiNet.Presentation.Infrastructure;

namespace CabiNet.Presentation.Controls.Nursing
{
    /// <summary>Saisie d'une note de soins ou d'une transmission.</summary>
    internal sealed class NursingNoteForm : Form
    {
        private readonly ComboBox _category = new ComboBox();
        private readonly TextBox _content = new TextBox();
        private readonly CheckBox _handover = new CheckBox();
        private readonly Label _counter = new Label();

        public string Category { get { return _category.SelectedItem as string; } }
        public string Content { get { return _content.Text; } }
        public bool IsHandover { get { return _handover.Checked; } }

        public NursingNoteForm(string patientName, bool handover)
        {
            Text = handover ? "Transmission d'équipe" : "Note de soins";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(560, 380);
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9.5F);

            Controls.Add(new Label
            {
                Text = (handover ? "Transmission — " : "Note de soins — ") + patientName,
                Left = 20, Top = 14, Width = 520, Height = 30,
                Font = new Font("Segoe UI", 14F, FontStyle.Bold), ForeColor = UiKit.Navy
            });

            Controls.Add(new Label { Text = "Catégorie", Left = 20, Top = 54, Width = 200, ForeColor = UiKit.Navy, Font = UiKit.BoldFont });
            _category.SetBounds(20, 76, 300, 26);
            _category.DropDownStyle = ComboBoxStyle.DropDownList;
            _category.Items.AddRange(NursingService.NoteCategories);
            _category.SelectedItem = handover ? "Transmission" : "Soin réalisé";
            Controls.Add(_category);

            _handover.Text = "Visible comme transmission pour l'équipe suivante";
            _handover.SetBounds(20, 110, 520, 24);
            _handover.Checked = handover;
            Controls.Add(_handover);
            _category.SelectedIndexChanged += (s, e) => { if (Category == "Transmission") _handover.Checked = true; };

            _content.SetBounds(20, 140, 520, 170);
            _content.Multiline = true;
            _content.ScrollBars = ScrollBars.Vertical;
            _content.MaxLength = 2000;
            _content.TextChanged += (s, e) => _counter.Text = _content.Text.Length + " / 2000";
            Controls.Add(_content);

            _counter.SetBounds(20, 314, 200, 20);
            _counter.ForeColor = UiKit.Muted;
            _counter.Text = "0 / 2000";
            Controls.Add(_counter);

            var save = UiKit.Button("Enregistrer", UiKit.ButtonKind.Primary, 120);
            var cancel = UiKit.Button("Annuler", UiKit.ButtonKind.Secondary, 100);
            save.Location = new Point(420, 334);
            cancel.Location = new Point(310, 334);
            cancel.DialogResult = DialogResult.Cancel;
            save.Click += (s, e) =>
            {
                if (_content.Text.Trim().Length < 3)
                {
                    MessageBox.Show(this, "Le contenu de la note est obligatoire.", "Note", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            };
            Controls.Add(save);
            Controls.Add(cancel);
            CancelButton = cancel;
        }
    }
}
