using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using CabiNet.Models.DTOs;
using CabiNet.Presentation.Infrastructure;

namespace CabiNet.Presentation.Forms
{
    /// <summary>Fenêtre d'alerte affichée automatiquement à l'infirmière.</summary>
    public sealed class CriticalAlertPopupForm : Form
    {
        private readonly ListBox _list;
        private readonly List<NurseAlertRow> _alerts;

        public int? SelectedPatientId { get; private set; }
        public bool OpenAlertsRequested { get; private set; }

        public CriticalAlertPopupForm(List<NurseAlertRow> alerts)
        {
            _alerts = alerts ?? new List<NurseAlertRow>();
            bool critical = _alerts.Any(a => a.Priority == "Critical");

            Text = "CabiNet — Alerte patient";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            TopMost = true;
            ClientSize = new Size(620, 360);
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9.5F);

            var banner = new Label
            {
                Dock = DockStyle.Top,
                Height = 64,
                BackColor = critical ? UiKit.Danger : UiKit.Warning,
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 15F),
                TextAlign = ContentAlignment.MiddleCenter,
                Text = (critical ? "⚠  ALERTE CRITIQUE" : "⚠  Alerte prioritaire") +
                       "  —  " + _alerts.Count + " nouvelle(s)"
            };

            var info = new Label
            {
                Dock = DockStyle.Top,
                Height = 34,
                Padding = new Padding(16, 8, 16, 0),
                ForeColor = UiKit.Muted,
                Text = "Double-cliquez sur une alerte pour ouvrir le suivi du patient. Vérification clinique requise."
            };

            _list = new ListBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 10F),
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 52
            };
            foreach (var a in _alerts) _list.Items.Add(a);
            if (_list.Items.Count > 0) _list.SelectedIndex = 0;

            _list.DrawItem += (s, e) =>
            {
                if (e.Index < 0) return;
                var a = (NurseAlertRow)_list.Items[e.Index];
                bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
                e.Graphics.FillRectangle(new SolidBrush(selected ? UiKit.LevelSoftColor(a.Priority) : Color.White), e.Bounds);
                e.Graphics.FillRectangle(new SolidBrush(UiKit.LevelColor(a.Priority)), e.Bounds.X + 8, e.Bounds.Y + 8, 6, e.Bounds.Height - 16);
                e.Graphics.DrawString(a.PatientName + "  •  " + a.MedicalRecordNumber + "  •  " + a.PriorityLabel,
                    new Font("Segoe UI", 10F, FontStyle.Bold), new SolidBrush(UiKit.Navy), e.Bounds.X + 22, e.Bounds.Y + 6);
                e.Graphics.DrawString(a.Title + "  (" + a.ElapsedText + ")",
                    new Font("Segoe UI", 9F), new SolidBrush(UiKit.Muted), e.Bounds.X + 22, e.Bounds.Y + 28);
            };
            _list.DoubleClick += (s, e) => OpenSelected();

            var footer = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 56,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(10),
                BackColor = UiKit.Background
            };
            var open = UiKit.Button("Ouvrir le suivi du patient", UiKit.ButtonKind.Primary);
            var all = UiKit.Button("Voir toutes les alertes");
            var later = UiKit.Button("Plus tard");
            open.Click += (s, e) => OpenSelected();
            all.Click += (s, e) => { OpenAlertsRequested = true; DialogResult = DialogResult.Cancel; Close(); };
            later.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            footer.Controls.AddRange(new Control[] { open, all, later });

            Controls.Add(_list);
            Controls.Add(info);
            Controls.Add(banner);
            Controls.Add(footer);
        }

        private void OpenSelected()
        {
            var a = _list.SelectedItem as NurseAlertRow;
            if (a == null) return;
            SelectedPatientId = a.PatientId;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
