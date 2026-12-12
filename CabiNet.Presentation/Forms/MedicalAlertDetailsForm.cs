
using System;
using System.Drawing;
using System.Windows.Forms;
using CabiNet.Models.Entities;
using CabiNet.Presentation.Controllers;

namespace CabiNet.Presentation.Forms
{
    public partial class MedicalAlertDetailsForm : Form
    {
        private readonly MedicalNotificationController _controller;
        private readonly long _notificationId;
        private readonly MedicalAlertDetails _details;

        private readonly Button _resolveButton;

        public MedicalAlertDetailsForm(
            MedicalNotificationController controller,
            long notificationId)
        {
            _controller = controller;
            _notificationId = notificationId;

            _details = _controller.GetDetails(notificationId);

            if (_details == null)
                throw new InvalidOperationException(
                    "Impossible de charger les détails de cette alerte.");

            Text = "Détails de l'alerte médicale";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(620, 590);
            MinimumSize = new Size(560, 520);
            BackColor = Color.FromArgb(244, 247, 250);
            Font = new Font("Segoe UI", 9F);

            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 85,
                BackColor = Color.FromArgb(25, 52, 82),
                Padding = new Padding(22, 14, 15, 10)
            };

            var title = new Label
            {
                Text = "Détails de l'alerte médicale",
                Dock = DockStyle.Top,
                Height = 32,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 16F, FontStyle.Bold)
            };

            var subtitle = new Label
            {
                Text = "Informations du patient et de l'alerte",
                Dock = DockStyle.Top,
                Height = 22,
                ForeColor = Color.FromArgb(210, 220, 230)
            };

            header.Controls.Add(subtitle);
            header.Controls.Add(title);

            var content = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(22),
                BackColor = Color.FromArgb(244, 247, 250)
            };

            int y = 12;

            AddSection(content, "PATIENT", ref y);
            AddInfo(content, "Nom complet", _details.PatientName, ref y);
            AddInfo(content, "Numéro de dossier",
                _details.MedicalRecordNumber, ref y);

            AddSection(content, "ALERTE MÉDICALE", ref y);
            AddInfo(content, "Titre", _details.AlertTitle, ref y);
            AddInfo(content, "Priorité", _details.Priority, ref y);
            AddInfo(content, "Statut", _details.Status, ref y);
            AddInfo(content, "Date",
                _details.AlertDate.ToString("dd/MM/yyyy HH:mm"), ref y);

            AddSection(content, "MESURE", ref y);
            AddInfo(content, "Type", _details.MeasurementName, ref y);
            AddInfo(content, "Valeur",
                _details.MeasurementValue.HasValue
                    ? _details.MeasurementValue.Value.ToString("0.###")
                        + " " + _details.MeasurementUnit
                    : "Non disponible", ref y);

            AddInfo(content, "Date de mesure",
                _details.MeasurementDate.HasValue
                    ? _details.MeasurementDate.Value.ToString("dd/MM/yyyy HH:mm")
                    : "Non disponible", ref y);

            AddSection(content, "DESCRIPTION", ref y);

            var description = new Label
            {
                Text = String.IsNullOrWhiteSpace(_details.Description)
                    ? "Aucune description disponible."
                    : _details.Description,
                Location = new Point(5, y),
                Size = new Size(530, 100),
                AutoSize = false,
                ForeColor = Color.FromArgb(51, 65, 85),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(10)
            };

            content.Controls.Add(description);

            var footer = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 65,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(12),
                BackColor = Color.White
            };

            var closeButton = new Button
            {
                Text = "Fermer",
                Width = 100,
                Height = 34,
                DialogResult = DialogResult.Cancel
            };

            _resolveButton = new Button
            {
                Text = "✓ Résolu",
                Width = 120,
                Height = 34,
                BackColor = Color.FromArgb(22, 163, 106),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Enabled = _details.Status != "Closed"
            };

            _resolveButton.FlatAppearance.BorderSize = 0;
            _resolveButton.Click += ResolveButton_Click;

            footer.Controls.Add(closeButton);
            footer.Controls.Add(_resolveButton);

            Controls.Add(content);
            Controls.Add(footer);
            Controls.Add(header);

            CancelButton = closeButton;
        }

        private void AddSection(Panel panel, string text, ref int y)
        {
            var label = new Label
            {
                Text = text,
                Location = new Point(5, y),
                Size = new Size(520, 25),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(25, 132, 153)
            };

            panel.Controls.Add(label);
            y += 30;
        }

        private void AddInfo(
            Panel panel, string name, string value, ref int y)
        {
            var label = new Label
            {
                Text = name + " :",
                Location = new Point(8, y),
                Size = new Size(145, 24),
                ForeColor = Color.FromArgb(100, 116, 139)
            };

            var data = new Label
            {
                Text = String.IsNullOrWhiteSpace(value) ? "-" : value,
                Location = new Point(155, y),
                Size = new Size(380, 24),
                ForeColor = Color.FromArgb(30, 41, 59),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };

            panel.Controls.Add(label);
            panel.Controls.Add(data);
            y += 28;
        }

        private void ResolveButton_Click(object sender, EventArgs e)
        {
            var result = MessageBox.Show(
                "Voulez-vous vraiment marquer cette alerte comme résolue ?",
                "Confirmation",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result != DialogResult.Yes)
                return;

            try
            {
                _controller.ResolveAlert(_notificationId);

                MessageBox.Show(
                    "L'alerte a été clôturée avec succès.",
                    "Alerte résolue",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Impossible de clôturer l'alerte :\n" + ex.Message,
                    "Erreur",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }
}
