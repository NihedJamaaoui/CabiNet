using System;
using System.Drawing;
using System.Windows.Forms;
using CabiNet.Models.Entities;

namespace CabiNet.Presentation.Controls.Medical
{
    internal partial class ConsultationDetailsForm : Form
    {
        private readonly Consultation _consultation;
        private readonly bool _canEdit;
        private readonly bool _canComplete;

        public ConsultationDetailsForm(
            Consultation consultation,
            string patientName,
            string doctorName,
            string specialtyName,
            bool canEdit,
            bool canComplete)
        {
            if (consultation == null)
                throw new ArgumentNullException("consultation");

            _consultation = consultation;
            _canEdit = canEdit && consultation.Status == "Draft";
            _canComplete = canComplete && consultation.Status == "Draft";

            BuildUi(patientName, doctorName, specialtyName);
        }

        private void BuildUi(
            string patientName,
            string doctorName,
            string specialtyName)
        {
            Text = "Détails de la consultation";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimizeBox = false;
            MaximizeBox = true;
            MinimumSize = new Size(720, 700);
            Size = new Size(850, 900);
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9F);

            Color navy = Color.FromArgb(25, 52, 82);
            Color teal = Color.FromArgb(25, 132, 153);
            Color muted = Color.FromArgb(100, 116, 139);

            // Contenu défilant : les champs ne peuvent pas masquer les boutons.
            var content = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Color.White,
                Padding = new Padding(30, 20, 30, 20)
            };

            var bottomBar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 76,
                BackColor = Color.FromArgb(247, 249, 252),
                Padding = new Padding(20, 12, 20, 12)
            };

            var title = new Label
            {
                Text = "Détails de la consultation",
                Dock = DockStyle.Top,
                Height = 48,
                Font = new Font("Segoe UI", 21F, FontStyle.Bold),
                ForeColor = navy
            };

            var subtitle = new Label
            {
                Text = "Consultation N° " + _consultation.ConsultationId,
                Dock = DockStyle.Top,
                Height = 32,
                Font = new Font("Segoe UI", 9F),
                ForeColor = muted
            };

            content.Controls.Add(subtitle);
            content.Controls.Add(title);

            int y = 100;
            AddSection(content, "Informations générales", ref y, navy);

            AddField(content, "Patient", patientName, ref y);
            AddField(content, "Médecin", doctorName, ref y);
            AddField(content, "Spécialité", specialtyName, ref y);
            AddField(content, "Date et heure",
                _consultation.ConsultationDate.ToString("dd/MM/yyyy HH:mm"), ref y);
            AddField(content, "Rendez-vous associé",
                _consultation.AppointmentId.HasValue
                    ? _consultation.AppointmentId.Value.ToString()
                    : "Aucun", ref y);
            AddField(content, "Statut", GetStatusLabel(_consultation.Status), ref y);

            y += 12;
            AddSection(content, "Informations médicales", ref y, navy);

            AddMultilineField(content, "Motif", _consultation.Reason, ref y);
            AddMultilineField(content, "Symptômes", _consultation.Symptoms, ref y);
            AddMultilineField(content, "Diagnostic", _consultation.Diagnosis, ref y);
            AddMultilineField(content, "Conclusion", _consultation.Conclusion, ref y);

            content.AutoScrollMinSize = new Size(0, y + 20);

            var closeButton = new Button
            {
                Text = "Fermer",
                Width = 110,
                Height = 40,
                Dock = DockStyle.Right,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = navy,
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.Cancel
            };
            closeButton.FlatAppearance.BorderColor = Color.LightGray;

            bottomBar.Controls.Add(closeButton);

            // Le bouton Modifier renvoie DialogResult.OK à l'appelant.
            if (_canEdit)
            {
                var editButton = new Button
                {
                    Text = "Modifier",
                    Width = 125,
                    Height = 40,
                    Dock = DockStyle.Right,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = teal,
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                    Cursor = Cursors.Hand,
                    Margin = new Padding(8, 0, 8, 0)
                };
                editButton.FlatAppearance.BorderSize = 0;
                editButton.Click += (s, e) =>
                {
                    DialogResult = DialogResult.OK;
                    Close();
                };

                bottomBar.Controls.Add(editButton);
                editButton.BringToFront();
            }

            // Le bouton Terminer renvoie DialogResult.Yes à l'appelant.
            if (_canComplete)
            {
                var completeButton = new Button
                {
                    Text = "Terminer",
                    Width = 125,
                    Height = 40,
                    Dock = DockStyle.Right,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(34, 120, 85),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                completeButton.FlatAppearance.BorderSize = 0;
                completeButton.Click += (s, e) =>
                {
                    DialogResult = DialogResult.Yes;
                    Close();
                };

                bottomBar.Controls.Add(completeButton);
                completeButton.BringToFront();
            }

            Controls.Add(content);
            Controls.Add(bottomBar);

            CancelButton = closeButton;
        }

        private static void AddSection(
            Control parent, string text, ref int y, Color color)
        {
            var label = new Label
            {
                Text = text,
                Left = 5,
                Top = y,
                Width = 730,
                Height = 30,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = color
            };

            parent.Controls.Add(label);
            y += 38;
        }

        private static void AddField(
            Control parent, string label, string value, ref int y)
        {
            var name = new Label
            {
                Text = label + " :",
                Left = 7,
                Top = y,
                Width = 175,
                Height = 25,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(65, 75, 85)
            };

            var content = new Label
            {
                Text = Safe(value),
                Left = 190,
                Top = y,
                Width = 550,
                Height = 25,
                AutoEllipsis = true,
                ForeColor = Color.FromArgb(45, 55, 65)
            };

            parent.Controls.Add(name);
            parent.Controls.Add(content);
            y += 32;
        }

        private static void AddMultilineField(
            Control parent, string label, string value, ref int y)
        {
            var name = new Label
            {
                Text = label,
                Left = 7,
                Top = y,
                Width = 730,
                Height = 22,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(65, 75, 85)
            };

            var content = new TextBox
            {
                Text = Safe(value),
                Left = 7,
                Top = y + 24,
                Width = 730,
                Height = 82,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(247, 249, 252),
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9F),
                TabStop = false
            };

            parent.Controls.Add(name);
            parent.Controls.Add(content);
            y += 118;
        }

        private static string Safe(string value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? "Non renseigné"
                : value;
        }

        private static string GetStatusLabel(string status)
        {
            switch (status)
            {
                case "Draft":
                    return "Brouillon";
                case "Completed":
                    return "Terminée";
                case "Cancelled":
                    return "Annulée";
                default:
                    return status ?? "Inconnu";
            }
        }
    }
}
