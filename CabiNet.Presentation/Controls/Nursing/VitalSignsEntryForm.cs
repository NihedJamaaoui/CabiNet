using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using CabiNet.Business.Services;
using CabiNet.Models.DTOs;
using CabiNet.Models.Entities;
using CabiNet.Presentation.Infrastructure;

namespace CabiNet.Presentation.Controls.Nursing
{
    /// <summary>
    /// « Prise de constantes » : saisie de plusieurs mesures en une fois.
    /// Chaque valeur est comparée en direct aux seuils configurés
    /// (Normal / Hors seuil / Critique) avant même l'enregistrement.
    /// </summary>
    internal sealed class VitalSignsEntryForm : Form
    {
        private sealed class Row
        {
            public MeasurementType Type;
            public CheckBox Include;
            public NumericUpDown Value;
            public Label Hint;
            public List<AlertRule> Rules;
        }

        private readonly List<Row> _rows = new List<Row>();
        private readonly DateTimePicker _recordedAt = new DateTimePicker();
        private readonly TextBox _notes = new TextBox();

        public List<VitalInput> Inputs { get; private set; }
        public DateTime RecordedAt { get { return _recordedAt.Value; } }
        public string Notes { get { return _notes.Text; } }

        public VitalSignsEntryForm(string patientName, List<MeasurementType> types, List<AlertRule> rules,
            List<VitalSignStatus> lastValues)
        {
            Text = "Prise de constantes";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9.5F);
            Inputs = new List<VitalInput>();

            int rowHeight = 40;
            int listHeight = Math.Max(1, types.Count) * rowHeight;
            ClientSize = new Size(760, Math.Min(760, 250 + listHeight));

            Controls.Add(new Label
            {
                Text = "Prise de constantes — " + patientName,
                Left = 20, Top = 14, Width = 720, Height = 32,
                Font = new Font("Segoe UI", 15F, FontStyle.Bold), ForeColor = UiKit.Navy
            });
            Controls.Add(new Label
            {
                Text = "Cochez les constantes mesurées. Elles sont enregistrées avec la même heure, " +
                       "ce qui permet de déclencher les règles d'alerte combinées.",
                Left = 20, Top = 48, Width = 720, Height = 22, ForeColor = UiKit.Muted
            });

            var list = new Panel { Left = 20, Top = 78, Width = 720, Height = Math.Min(listHeight + 4, 500), AutoScroll = true };
            Controls.Add(list);

            int y = 0;
            foreach (var type in types)
            {
                var last = lastValues == null ? null : lastValues.FirstOrDefault(v => v.MeasurementTypeId == type.MeasurementTypeId);
                var row = new Row
                {
                    Type = type,
                    Rules = rules.Where(r => r.MeasurementTypeId == type.MeasurementTypeId).ToList(),
                    Include = new CheckBox
                    {
                        Text = type.Name + " (" + type.Unit + ")",
                        Left = 4, Top = y + 8, Width = 270,
                        Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), ForeColor = UiKit.Navy
                    },
                    Value = new NumericUpDown
                    {
                        Left = 280, Top = y + 6, Width = 120,
                        DecimalPlaces = 2, Minimum = 0, Maximum = 99999, Increment = 0.1m,
                        Enabled = false
                    },
                    Hint = new Label { Left = 412, Top = y + 9, Width = 290, Height = 24 }
                };

                if (last != null && last.LastValue.HasValue)
                    row.Value.Value = Math.Min(row.Value.Maximum, Math.Max(row.Value.Minimum, last.LastValue.Value));

                var captured = row;
                row.Include.CheckedChanged += (s, e) =>
                {
                    captured.Value.Enabled = captured.Include.Checked;
                    UpdateHint(captured);
                    if (captured.Include.Checked) captured.Value.Focus();
                };
                row.Value.ValueChanged += (s, e) => UpdateHint(captured);
                row.Value.KeyUp += (s, e) => UpdateHint(captured);

                list.Controls.Add(row.Include);
                list.Controls.Add(row.Value);
                list.Controls.Add(row.Hint);
                _rows.Add(row);
                UpdateHint(row);
                y += rowHeight;
            }

            if (types.Count == 0)
                list.Controls.Add(new Label { Text = "Aucun type de mesure actif n'est configuré.", Left = 4, Top = 8, Width = 600 });

            int bottom = list.Bottom + 12;
            Controls.Add(new Label { Text = "Heure de la mesure", Left = 20, Top = bottom, Width = 200, ForeColor = UiKit.Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold) });
            _recordedAt.SetBounds(20, bottom + 22, 220, 26);
            _recordedAt.Format = DateTimePickerFormat.Custom;
            _recordedAt.CustomFormat = "dd/MM/yyyy HH:mm";
            _recordedAt.ShowUpDown = true;
            _recordedAt.Value = DateTime.Now;
            Controls.Add(_recordedAt);

            Controls.Add(new Label { Text = "Observation (facultatif)", Left = 260, Top = bottom, Width = 300, ForeColor = UiKit.Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold) });
            _notes.SetBounds(260, bottom + 22, 480, 26);
            _notes.MaxLength = 500;
            Controls.Add(_notes);

            var save = UiKit.Button("Enregistrer les constantes", UiKit.ButtonKind.Primary, 210);
            var cancel = UiKit.Button("Annuler", UiKit.ButtonKind.Secondary, 100);
            save.Location = new Point(530, bottom + 62);
            cancel.Location = new Point(420, bottom + 62);
            cancel.DialogResult = DialogResult.Cancel;
            save.Click += Save_Click;
            Controls.Add(save);
            Controls.Add(cancel);
            CancelButton = cancel;
            ClientSize = new Size(760, save.Bottom + 16);
        }

        private static void UpdateHint(Row row)
        {
            if (!row.Include.Checked)
            {
                row.Hint.Text = row.Rules.Count == 0 ? "Aucun seuil configuré" : "";
                row.Hint.ForeColor = UiKit.Muted;
                row.Hint.BackColor = Color.White;
                return;
            }

            string level = row.Rules.Count == 0 ? VitalLevel.NoData : NursingService.Classify(row.Rules, CurrentValue(row));
            row.Hint.Text = level == VitalLevel.NoData ? "  Aucun seuil configuré" : "  " + level;
            row.Hint.ForeColor = UiKit.LevelColor(level);
            row.Hint.BackColor = UiKit.LevelSoftColor(level);
            row.Hint.Font = UiKit.BoldFont;
        }

        /// <summary>
        /// Valeur en cours de frappe : on lit le texte pour ne pas forcer la
        /// validation du NumericUpDown (qui reformaterait la saisie).
        /// </summary>
        private static decimal CurrentValue(Row row)
        {
            decimal typed;
            if (decimal.TryParse(row.Value.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out typed))
                return typed;
            return row.Value.Value;
        }

        private void Save_Click(object sender, EventArgs e)
        {
            Inputs = _rows
                .Where(r => r.Include.Checked)
                .Select(r => new VitalInput { MeasurementTypeId = r.Type.MeasurementTypeId, Value = r.Value.Value })
                .ToList();

            if (Inputs.Count == 0)
            {
                MessageBox.Show(this, "Cochez au moins une constante.", "Prise de constantes",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (Inputs.Any(i => i.Value <= 0))
            {
                MessageBox.Show(this, "Une valeur cochée est à zéro : corrigez-la ou décochez-la.", "Prise de constantes",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var critical = _rows.Where(r => r.Include.Checked && r.Hint.Text.Contains(VitalLevel.Critical))
                                .Select(r => r.Type.Name).ToList();
            if (critical.Count > 0 && !UiKit.Confirm(this,
                    "Valeur(s) critique(s) : " + string.Join(", ", critical) + "." + Environment.NewLine +
                    "Vérifiez la mesure. Confirmer l'enregistrement ? (une alerte sera générée)", "Valeur critique"))
                return;

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
