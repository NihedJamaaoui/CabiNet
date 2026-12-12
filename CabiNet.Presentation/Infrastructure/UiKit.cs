using System;
using System.Drawing;
using System.Windows.Forms;
using CabiNet.Models.DTOs;

namespace CabiNet.Presentation.Infrastructure
{
    /// <summary>
    /// Petit kit graphique partagé par les écrans Secrétariat et Soins infirmiers,
    /// aligné sur la palette CabiNet déjà utilisée (navy / teal / fond gris clair).
    /// </summary>
    internal static class UiKit
    {
        public static readonly Color Navy = Color.FromArgb(25, 52, 82);
        public static readonly Color Teal = Color.FromArgb(25, 132, 153);
        public static readonly Color Background = Color.FromArgb(244, 247, 250);
        public static readonly Color Border = Color.FromArgb(226, 232, 240);
        public static readonly Color Muted = Color.FromArgb(100, 116, 139);
        public static readonly Color Danger = Color.FromArgb(200, 40, 50);
        public static readonly Color Warning = Color.FromArgb(214, 120, 20);
        public static readonly Color Success = Color.FromArgb(22, 140, 90);
        public static readonly Color Info = Color.FromArgb(37, 99, 235);

        public static readonly Color DangerSoft = Color.FromArgb(254, 226, 226);
        public static readonly Color WarningSoft = Color.FromArgb(255, 237, 213);
        public static readonly Color SuccessSoft = Color.FromArgb(220, 252, 231);
        public static readonly Color InfoSoft = Color.FromArgb(219, 234, 254);
        public static readonly Color NeutralSoft = Color.FromArgb(241, 245, 249);

        public enum ButtonKind { Primary, Secondary, Danger, Success, Warning }

        public static Button Button(string text, ButtonKind kind = ButtonKind.Secondary, int width = 0)
        {
            var b = new Button
            {
                Text = text,
                Height = 34,
                Width = width > 0 ? width : Math.Max(90, TextRenderer.MeasureText(text, new Font("Segoe UI", 9F, FontStyle.Bold)).Width + 28),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(4, 4, 4, 4)
            };

            switch (kind)
            {
                case ButtonKind.Primary: b.BackColor = Teal; b.ForeColor = Color.White; b.FlatAppearance.BorderSize = 0; break;
                case ButtonKind.Danger: b.BackColor = Danger; b.ForeColor = Color.White; b.FlatAppearance.BorderSize = 0; break;
                case ButtonKind.Success: b.BackColor = Success; b.ForeColor = Color.White; b.FlatAppearance.BorderSize = 0; break;
                case ButtonKind.Warning: b.BackColor = Warning; b.ForeColor = Color.White; b.FlatAppearance.BorderSize = 0; break;
                default:
                    b.BackColor = Color.White; b.ForeColor = Navy;
                    b.FlatAppearance.BorderColor = Border; b.FlatAppearance.BorderSize = 1;
                    break;
            }
            return b;
        }

        public static Label Caption(string text)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                ForeColor = Navy,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Margin = new Padding(8, 12, 2, 0)
            };
        }

        public static Label Section(string text)
        {
            return new Label
            {
                Text = text,
                Dock = DockStyle.Top,
                Height = 32,
                ForeColor = Navy,
                Font = new Font("Segoe UI Semibold", 11.5F),
                TextAlign = ContentAlignment.MiddleLeft
            };
        }

        public static FlowLayoutPanel Toolbar(DockStyle dock = DockStyle.Top)
        {
            return new FlowLayoutPanel
            {
                Dock = dock,
                Height = 46,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Color.White,
                Padding = new Padding(0, 2, 0, 0)
            };
        }

        public static DataGridView Grid()
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                GridColor = Border,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = 36
            };
            g.RowTemplate.Height = 32;
            g.ColumnHeadersDefaultCellStyle.BackColor = NeutralSoft;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Navy;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = NeutralSoft;
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(207, 236, 241);
            g.DefaultCellStyle.SelectionForeColor = Navy;
            g.DefaultCellStyle.Font = new Font("Segoe UI", 9F);
            g.DefaultCellStyle.Padding = new Padding(4, 0, 4, 0);
            return g;
        }

        public static DataGridViewTextBoxColumn Column(string property, string header, float weight, string format = null)
        {
            var c = new DataGridViewTextBoxColumn
            {
                DataPropertyName = property,
                Name = property,
                HeaderText = header,
                FillWeight = weight,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            if (format != null) c.DefaultCellStyle.Format = format;
            return c;
        }

        /// <summary>Carte d'indicateur (KPI) : grand chiffre + libellé.</summary>
        public static Panel KpiCard(string title, out Label value, Color accent)
        {
            var card = new Panel
            {
                Width = 190,
                Height = 92,
                BackColor = Color.White,
                Margin = new Padding(0, 0, 12, 12),
                Padding = new Padding(14, 10, 10, 8)
            };
            card.Paint += (s, e) =>
            {
                using (var pen = new Pen(Border))
                    e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
                using (var brush = new SolidBrush(accent))
                    e.Graphics.FillRectangle(brush, 0, 0, 5, card.Height);
            };

            value = new Label
            {
                Text = "—",
                Dock = DockStyle.Top,
                Height = 44,
                Font = new Font("Segoe UI Semibold", 22F),
                ForeColor = accent
            };
            var caption = new Label
            {
                Text = title,
                Dock = DockStyle.Top,
                Height = 24,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Muted
            };
            card.Controls.Add(caption);
            card.Controls.Add(value);
            return card;
        }

        // ==========================================
        // COULEURS MÉTIER
        // ==========================================

        public static readonly Font BoldFont = new Font("Segoe UI", 9F, FontStyle.Bold);
        public static readonly Font StrikeFont = new Font("Segoe UI", 9F, FontStyle.Strikeout);

        /// <summary>À appeler dans CellFormatting avec e.CellStyle (jamais cell.Style).</summary>
        public static void ColorAppointmentStatus(DataGridViewCellStyle style, string status)
        {
            Color back, fore;
            switch (status)
            {
                case AppointmentStatus.Confirmed: back = InfoSoft; fore = Info; break;
                case AppointmentStatus.CheckedIn: back = WarningSoft; fore = Warning; break;
                case AppointmentStatus.Completed: back = SuccessSoft; fore = Success; break;
                case AppointmentStatus.Cancelled: back = NeutralSoft; fore = Muted; break;
                case AppointmentStatus.NoShow: back = DangerSoft; fore = Danger; break;
                default: back = Color.White; fore = Navy; break;
            }
            style.BackColor = back;
            style.ForeColor = fore;
            style.Font = BoldFont;
        }

        public static Color LevelColor(string level)
        {
            switch (level)
            {
                case VitalLevel.Critical: // « Critique » (constante ou niveau de risque)
                case "Critical": return Danger;
                case VitalLevel.OutOfRange:
                case "Élevé":
                case "Élevée":
                case "High": return Warning;
                case "Surveillance":
                case "Moyenne":
                case "Medium": return Info;
                case VitalLevel.Normal:
                case "Stable": return Success;
                default: return Muted;
            }
        }

        public static Color LevelSoftColor(string level)
        {
            Color c = LevelColor(level);
            if (c == Danger) return DangerSoft;
            if (c == Warning) return WarningSoft;
            if (c == Info) return InfoSoft;
            if (c == Success) return SuccessSoft;
            return NeutralSoft;
        }

        public static void ShowError(IWin32Window owner, Exception ex)
        {
            string message = ex.Message;
            // Erreurs EF : remonter au message SQL utile.
            var inner = ex.InnerException;
            while (inner != null)
            {
                message = inner.Message;
                inner = inner.InnerException;
            }

            MessageBox.Show(owner, message, "CabiNet",
                MessageBoxButtons.OK,
                ex is UnauthorizedAccessException || ex is ArgumentException || ex is InvalidOperationException
                    ? MessageBoxIcon.Warning : MessageBoxIcon.Error);
        }

        public static bool Confirm(IWin32Window owner, string message, string title = "Confirmation")
        {
            return MessageBox.Show(owner, message, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question)
                   == DialogResult.Yes;
        }

        /// <summary>Petite boîte de saisie de texte (motif, commentaire...).</summary>
        public static string Prompt(IWin32Window owner, string title, string label, int maxLength = 200)
        {
            using (var form = new Form
            {
                Text = title,
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ClientSize = new Size(460, 210),
                BackColor = Color.White,
                Font = new Font("Segoe UI", 9F)
            })
            {
                var lbl = new Label { Text = label, Left = 20, Top = 18, Width = 420, Height = 40, ForeColor = Navy };
                var box = new TextBox { Left = 20, Top = 60, Width = 420, Height = 80, Multiline = true, MaxLength = maxLength };
                var ok = Button("Valider", ButtonKind.Primary, 110);
                var cancel = Button("Annuler", ButtonKind.Secondary, 110);
                ok.Left = 330; ok.Top = 158; cancel.Left = 212; cancel.Top = 158;
                ok.DialogResult = DialogResult.OK; cancel.DialogResult = DialogResult.Cancel;
                form.Controls.AddRange(new Control[] { lbl, box, ok, cancel });
                form.AcceptButton = ok; form.CancelButton = cancel;
                return form.ShowDialog(owner) == DialogResult.OK ? box.Text.Trim() : null;
            }
        }

        public static void ShowGridDialog(IWin32Window owner, string title, object data, params DataGridViewColumn[] columns)
        {
            using (var form = new Form
            {
                Text = title,
                StartPosition = FormStartPosition.CenterParent,
                ClientSize = new Size(760, 420),
                BackColor = Color.White,
                Font = new Font("Segoe UI", 9F),
                MinimizeBox = false
            })
            {
                var grid = Grid();
                grid.Columns.AddRange(columns);
                grid.DataSource = data;
                form.Controls.Add(grid);
                form.ShowDialog(owner);
            }
        }
    }
}
