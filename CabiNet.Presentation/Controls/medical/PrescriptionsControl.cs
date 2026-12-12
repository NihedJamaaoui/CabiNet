
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Linq;
using System.Windows.Forms;
using CabiNet.Business.Services;
using CabiNet.Models;
using CabiNet.Models.DTOs;
using CabiNet.Presentation.Infrastructure;

namespace CabiNet.Presentation.Controls.Medical
{
    [ModulePage("prescriptions.view", "Prescriptions",
        "Création, historique et suivi des ordonnances et traitements.", "Médical")]
    public class PrescriptionsControl : UserControl
    {
        private readonly UserSession _session;
        private readonly int? _patientId;
        private readonly PrescriptionService _service =
            new PrescriptionService();

        private readonly Color Navy = Color.FromArgb(25, 52, 82);
        private readonly Color Teal = Color.FromArgb(25, 132, 153);

        private DataGridView _grid;
        private TextBox _search;
        private ComboBox _status;
        private Label _count;
        private bool _isResettingFilters;

        private List<PrescriptionHistoryRow> _rows =
            new List<PrescriptionHistoryRow>();

        public PrescriptionsControl(UserSession session, int? patientId = null)
        {
            if (session == null)
                throw new ArgumentNullException("session");

            if (patientId.HasValue && patientId.Value <= 0)
                throw new ArgumentException("Patient invalide.");

            _session = session;
            _patientId = patientId;

            Dock = DockStyle.Fill;
            BackColor = Color.FromArgb(244, 247, 250);

            BuildUi();

            Load += (s, e) => RefreshRows();
        }
        public PrescriptionsControl(UserSession session)
            : this(session, null)
        {
        }

        // =====================================================
        // INTERFACE
        // =====================================================

        private void BuildUi()
        {
            Dock = DockStyle.Fill;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9F);

            // Même organisation compacte que Planning médical :
            // filtres en haut, actions/compteur ensuite, tableau dans l'espace restant.
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = Color.White,
                Padding = new Padding(0, 2, 0, 0),
                Margin = Padding.Empty
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            Controls.Add(layout);

            // FILTRES
            var filters = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Color.White,
                Padding = new Padding(4, 7, 4, 0),
                Margin = Padding.Empty
            };
            filters.Controls.Add(MakeFilterLabel("Recherche"));
            _search = new TextBox
            {
                Width = 225,
                Height = 30,
                Font = new Font("Segoe UI", 9F),
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(3, 2, 14, 0)
            };
            _search.TextChanged += (s, e) => RefreshRows();
            filters.Controls.Add(_search);

            filters.Controls.Add(MakeFilterLabel("Statut"));
            _status = new ComboBox
            {
                Width = 135,
                Height = 30,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9F),
                Margin = new Padding(3, 1, 14, 0)
            };
            _status.Items.AddRange(new object[]
            {
                "Tous", "En cours", "Terminée", "Annulée"
            });
            _status.SelectedIndex = 0;
            _status.SelectedIndexChanged += (s, e) =>
            {
                if (!_isResettingFilters)
                    RefreshRows();
            };
            filters.Controls.Add(_status);

            var reset = Button("Réinitialiser", Navy);
            reset.Width = 125;
            reset.Margin = new Padding(3, 0, 7, 0);
            reset.Click += (s, e) => ResetFiltersAndRefresh();
            filters.Controls.Add(reset);

            var create = Button("Nouvelle ordonnance", Teal);
            create.Width = 165;
            create.Margin = new Padding(3, 0, 7, 0);
            create.Visible = _session.HasPermission("prescriptions.create");
            create.Click += (s, e) => CreatePrescription();
            filters.Controls.Add(create);

            var catalog = Button("Catalogue médicaments", Color.FromArgb(90, 105, 125));
            catalog.Width = 175;
            catalog.Margin = new Padding(3, 0, 7, 0);
            catalog.Visible = _session.HasPermission("prescriptions.medications.manage");
            catalog.Click += (s, e) => ManageMedication();
            filters.Controls.Add(catalog);

            layout.Controls.Add(filters, 0, 0);

            // ACTIONS ET COMPTEUR
            var actionBar = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Margin = Padding.Empty
            };

            var details = Button("Voir les détails", Navy);
            details.Width = 135;
            details.Location = new Point(3, 4);
            details.Margin = Padding.Empty;
            details.Click += (s, e) => ShowDetails();

            var print = Button("Aperçu / imprimer", Teal);
            print.Width = 155;
            print.Location = new Point(145, 4);
            print.Margin = Padding.Empty;
            print.Click += (s, e) => PrintSelected();

            var cancel = Button("Annuler l'ordonnance", Color.FromArgb(180, 70, 70));
            cancel.Width = 170;
            cancel.Location = new Point(307, 4);
            cancel.Margin = Padding.Empty;
            cancel.Visible = _session.HasPermission("prescriptions.cancel");
            cancel.Click += (s, e) => CancelSelected();

            _count = new Label
            {
                Text = "0 ordonnance(s)",
                AutoSize = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Teal,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Top = 13
            };
            actionBar.Controls.AddRange(new Control[] { details, print, cancel, _count });
            actionBar.Resize += (s, e) =>
            {
                _count.Left = actionBar.ClientSize.Width - _count.Width - 8;
            };
            layout.Controls.Add(actionBar, 0, 1);

            // TABLEAU
            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoGenerateColumns = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ColumnHeadersHeight = 38,
                RowTemplate = { Height = 36 },
                EnableHeadersVisualStyles = false,
                Margin = Padding.Empty,
                GridColor = Color.FromArgb(225, 232, 239),
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
            };
            _grid.ColumnHeadersDefaultCellStyle.BackColor = Navy;
            _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9F);
            _grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 0, 0);
            _grid.DefaultCellStyle.Font = new Font("Segoe UI", 9F);
            _grid.DefaultCellStyle.Padding = new Padding(6, 0, 0, 0);
            _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(220, 239, 244);
            _grid.DefaultCellStyle.SelectionForeColor = Navy;

            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "PrescriptionId",
                DataPropertyName = "PrescriptionId",
                HeaderText = "N°",
                FillWeight = 45
            });
            AddColumn("CreatedAt", "Date", 100, "dd/MM/yyyy HH:mm");
            AddColumn("PatientName", "Patient", 155);
            AddColumn("MedicalRecordNumber", "N° dossier", 110);
            AddColumn("MedicationCount", "Médicaments", 80);
            AddColumn("Status", "Statut", 80);

            _grid.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0)
                    ShowDetails();
            };
            _grid.CellFormatting += (s, e) =>
            {
                if (e.RowIndex >= 0 &&
                    _grid.Columns[e.ColumnIndex].DataPropertyName == "Status" &&
                    e.Value != null)
                {
                    e.Value = TranslateStatus(Convert.ToString(e.Value));
                    e.FormattingApplied = true;
                }
            };
            _grid.DataError += (s, e) => { e.ThrowException = false; };

            layout.Controls.Add(_grid, 0, 2);
        }

        private Label MakeFilterLabel(string text)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                ForeColor = Color.FromArgb(75, 88, 103),
                Font = new Font("Segoe UI", 9F),
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(4, 8, 5, 0)
            };
        }

        private Button Button(string text, Color color)
        {
            return new RoundedButton
            {
                Text = text,
                Width = 155,
                Height = 36,
                BorderRadius = 9,
                BackColor = color,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(4, 0, 4, 0),
                UseVisualStyleBackColor = false
            };
        }

        private void AddColumn(
            string name,
            string header,
            int width,
            string format = null)
        {
            var column = new DataGridViewTextBoxColumn
            {
                Name = name,
                DataPropertyName = name,
                HeaderText = header,
                FillWeight = width
            };

            if (format != null)
                column.DefaultCellStyle.Format = format;

            _grid.Columns.Add(column);
        }

        // =====================================================
        // CHARGEMENT ET ACTUALISATION
        // =====================================================

        private string GetSelectedStatusValue()
        {
            if (_status == null)
                return "";

            switch (_status.SelectedIndex)
            {
                case 1: return "Active";
                case 2: return "Completed";
                case 3: return "Cancelled";
                default: return "";
            }
        }

        private static string TranslateStatus(string status)
        {
            switch ((status ?? "").Trim())
            {
                case "Active": return "En cours";
                case "Completed": return "Terminée";
                case "Cancelled": return "Annulée";
                // Compatibilité avec d'anciennes ordonnances enregistrées
                // avant l'harmonisation des statuts.
                case "Issued": return "Émise";
                default: return string.IsNullOrWhiteSpace(status) ? "—" : status;
            }
        }

        private void ResetFiltersAndRefresh()
        {
            try
            {
                _isResettingFilters = true;
                _search.Clear();
                _status.SelectedIndex = 0;
            }
            finally
            {
                _isResettingFilters = false;
            }

            // Un seul rechargement, avec recherche vide et statut « Tous ».
            RefreshRows();
        }

        private void RefreshRows()
        {
            if (_grid == null || _search == null || _status == null)
                return;

            try
            {
                string keyword = _search.Text.Trim();
                string status = GetSelectedStatusValue();

                _rows = _service.GetHistory(
                    _session.UserId,
                    keyword,
                    status,
                    _patientId
                );

                // Réinitialiser proprement la source
                _grid.DataSource = null;
                _grid.Rows.Clear();

                _grid.DataSource = _rows;

                _count.Text = _patientId.HasValue
                    ? _rows.Count + " ordonnance(s) pour ce patient"
                    : _rows.Count + " ordonnance(s) dans votre historique";

                // Aucune ancienne sélection conservée
                _grid.ClearSelection();
                _grid.CurrentCell = null;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Chargement des prescriptions",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
            }
        }

        // =====================================================
        // RECUPERATION DE L'ORDONNANCE SELECTIONNEE
        // =====================================================

        private PrescriptionHistoryRow Selected()
        {
            if (_grid == null || _grid.Rows.Count == 0)
                return null;

            // Priorité à la ligne réellement sélectionnée
            if (_grid.SelectedRows.Count > 0)
            {
                var selectedRow = _grid.SelectedRows[0];

                return selectedRow.DataBoundItem
                    as PrescriptionHistoryRow;
            }

            // Solution de secours
            if (_grid.CurrentRow != null)
            {
                return _grid.CurrentRow.DataBoundItem
                    as PrescriptionHistoryRow;
            }

            return null;
        }

        // =====================================================
        // CREATION
        // =====================================================

        private void CreatePrescription()
        {
            try
            {
                using (var form =
                    new PrescriptionEditorForm(
                        _session.UserId,
                        _service))
                {
                    if (form.ShowDialog(this) == DialogResult.OK)
                    {
                        RefreshRows();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Création",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
            }
        }

        // =====================================================
        // CATALOGUE
        // =====================================================

        private void ManageMedication()
        {
            try
            {
                using (var form =
                    new MedicationCatalogForm(
                        _session.UserId,
                        _service))
                {
                    form.ShowDialog(this);
                }

                RefreshRows();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Catalogue médicaments",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
            }
        }

        // =====================================================
        // ANNULATION
        // =====================================================

        private void CancelSelected()
        {
            var row = Selected();

            if (row == null)
            {
                MessageBox.Show(
                    "Sélectionnez une ordonnance dans le tableau."
                );
                return;
            }

            if (row.Status == "Cancelled")
            {
                MessageBox.Show(
                    "Cette ordonnance est déjà annulée."
                );
                return;
            }

            var confirm = MessageBox.Show(
                "Voulez-vous annuler l'ordonnance N° " +
                row.PrescriptionId + " ?",
                "Confirmation",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (confirm != DialogResult.Yes)
                return;

            string reason = Prompt.Show(
                "Motif obligatoire de l'annulation :",
                "Annuler l'ordonnance"
            );

            if (string.IsNullOrWhiteSpace(reason))
                return;

            try
            {
                _service.Cancel(
                    _session.UserId,
                    row.PrescriptionId,
                    reason
                );

                MessageBox.Show(
                    "Ordonnance N° " + row.PrescriptionId +
                    " annulée avec succès."
                );

                RefreshRows();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Annulation",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
            }
        }

        // =====================================================
        // DETAILS
        // =====================================================

        private void ShowDetails()
        {
            var row = Selected();

            if (row == null)
            {
                MessageBox.Show(
                    "Sélectionnez une ordonnance dans le tableau."
                );
                return;
            }

            try
            {
                // Utiliser exclusivement l'ID sélectionné
                int prescriptionId = row.PrescriptionId;

                var items = _service.GetItems(
                    _session.UserId,
                    prescriptionId
                );

                var medications =
                    _service.GetMedicationsForPrescription(
                        _session.UserId,
                        prescriptionId
                    );

                var meds = medications
                    .GroupBy(m => m.MedicationId)
                    .ToDictionary(
                        g => g.Key,
                        g => g.First().Name + " " +
                             g.First().Strength + " (" +
                             g.First().Form + ")"
                    );

                string text =
                    "Ordonnance N° " + row.PrescriptionId +
                    Environment.NewLine +
                    "Patient : " + row.PatientName +
                    " — " + row.MedicalRecordNumber +
                    Environment.NewLine +
                    "Médecin : " + row.DoctorName +
                    Environment.NewLine +
                    "Date : " +
                    row.CreatedAt.ToString("dd/MM/yyyy HH:mm") +
                    Environment.NewLine +
                    "Statut : " + TranslateStatus(row.Status) +
                    Environment.NewLine +
                    Environment.NewLine;

                foreach (var item in items)
                {
                    text +=
                        (meds.ContainsKey(item.MedicationId)
                            ? meds[item.MedicationId]
                            : "Médicament") +

                        Environment.NewLine +

                        "Dosage : " + item.Dosage +
                        " | Fréquence : " + item.Frequency +

                        " | Durée : " + item.Duration +
                        " | Quantité : " + item.Quantity +

                        (string.IsNullOrWhiteSpace(item.Instructions)
                            ? ""
                            : Environment.NewLine +
                              "Instructions : " + item.Instructions) +

                        Environment.NewLine +
                        Environment.NewLine;
                }

                text +=
                    "Instructions générales : " +
                    (row.Instructions ?? "—");

                MessageBox.Show(
                    text,
                    "Détails de l'ordonnance N° " +
                    prescriptionId,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Détails",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
            }
        }

        // =====================================================
        // APERCU ET IMPRESSION
        // =====================================================

        private void PrintSelected()
        {
            var row = Selected();

            if (row == null)
            {
                MessageBox.Show(
                    "Sélectionnez une ordonnance dans le tableau."
                );
                return;
            }

            try
            {
                int prescriptionId = row.PrescriptionId;

                var items = _service.GetItems(
                    _session.UserId,
                    prescriptionId
                );

                var medications =
                    _service.GetMedicationsForPrescription(
                        _session.UserId,
                        prescriptionId
                    );

                var meds = medications
                    .GroupBy(m => m.MedicationId)
                    .ToDictionary(
                        g => g.Key,
                        g => g.First().Name + " " +
                             g.First().Strength + " (" +
                             g.First().Form + ")"
                    );

                var lines = new List<string>
                {
                    "CABINET AI - ORDONNANCE MEDICALE",
                    "Ordonnance N° : " + row.PrescriptionId,
                    "Médecin : Dr " + row.DoctorName,
                    "Patient : " + row.PatientName,
                    "N° dossier : " + row.MedicalRecordNumber,
                    "Date : " +
                    row.CreatedAt.ToString("dd/MM/yyyy HH:mm"),
                    "Statut : " + TranslateStatus(row.Status),
                    ""
                };

                int number = 1;

                foreach (var item in items)
                {
                    lines.Add(
                        number++ + ". " +
                        (meds.ContainsKey(item.MedicationId)
                            ? meds[item.MedicationId]
                            : "Médicament")
                    );

                    lines.Add(
                        "   Dosage : " + item.Dosage
                    );

                    lines.Add(
                        "   Fréquence : " + item.Frequency
                    );

                    lines.Add(
                        "   Durée : " + item.Duration
                    );

                    lines.Add(
                        "   Quantité : " + item.Quantity
                    );

                    if (!string.IsNullOrWhiteSpace(item.Instructions))
                    {
                        lines.Add(
                            "   Instructions : " + item.Instructions
                        );
                    }

                    lines.Add("");
                }

                lines.Add(
                    "Instructions générales : " +
                    (row.Instructions ?? "—")
                );

                lines.Add("");
                lines.Add("");
                lines.Add("Signature et cachet du médecin :");

                // Impression multipage
                int lineIndex = 0;

                var doc = new PrintDocument();

                doc.DocumentName =
                    "Ordonnance CabiNet N° " + prescriptionId;

                doc.DefaultPageSettings.Margins =
                    new Margins(60, 60, 60, 60);

                doc.PrintPage += (s, e) =>
                {
                    using (var font =
                        new Font("Segoe UI", 10))
                    using (var titleFont =
                        new Font("Segoe UI", 16, FontStyle.Bold))
                    {
                        float y = e.MarginBounds.Top;
                        float width = e.MarginBounds.Width;

                        if (lineIndex == 0)
                        {
                            e.Graphics.DrawString(
                                lines[0],
                                titleFont,
                                Brushes.Black,
                                e.MarginBounds.Left,
                                y
                            );

                            y += 45;
                            lineIndex++;
                        }

                        while (lineIndex < lines.Count)
                        {
                            string line = lines[lineIndex];

                            SizeF size = e.Graphics.MeasureString(
                                line,
                                font,
                                (int)width
                            );

                            if (y + size.Height >
                                e.MarginBounds.Bottom)
                            {
                                e.HasMorePages = true;
                                return;
                            }

                            e.Graphics.DrawString(
                                line,
                                font,
                                Brushes.Black,
                                new RectangleF(
                                    e.MarginBounds.Left,
                                    y,
                                    width,
                                    size.Height + 5
                                )
                            );

                            y += size.Height + 7;
                            lineIndex++;
                        }

                        e.HasMorePages = false;
                    }
                };

                using (var preview =
                    new PrintPreviewDialog
                    {
                        Document = doc,
                        Width = 1000,
                        Height = 750
                    })
                {
                    preview.ShowDialog(this);
                }

                doc.Dispose();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Aperçu / impression",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
            }
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            // 
            // PrescriptionsControl
            // 
            this.Name = "PrescriptionsControl";
            this.Load += new System.EventHandler(this.PrescriptionsControl_Load);
            this.ResumeLayout(false);

        }

        private void PrescriptionsControl_Load(object sender, EventArgs e)
        {

        }
    }

    // =========================================================
    // BOUTON PERSONNALISE AVEC COINS ARRONDIS
    // =========================================================

    internal class RoundedButton : Button
    {
        private bool _hovered;
        private bool _pressed;

        public int BorderRadius { get; set; } = 9;

        public RoundedButton()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            MouseEnter += (s, e) => { _hovered = true; Invalidate(); };
            MouseLeave += (s, e) => { _hovered = false; _pressed = false; Invalidate(); };
            MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    _pressed = true;
                    Invalidate();
                }
            };
            MouseUp += (s, e) => { _pressed = false; Invalidate(); };
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateRoundedRegion();
        }

        private void UpdateRoundedRegion()
        {
            if (Width <= 0 || Height <= 0)
                return;

            using (GraphicsPath path = CreateRoundedPath(
                new Rectangle(0, 0, Width, Height), BorderRadius))
            {
                Region = new Region(path);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Parent == null ? Color.White : Parent.BackColor);

            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = CreateRoundedPath(bounds, BorderRadius))
            using (SolidBrush brush = new SolidBrush(GetCurrentBackColor()))
            {
                e.Graphics.FillPath(brush, path);
            }

            TextRenderer.DrawText(
                e.Graphics,
                Text,
                Font,
                ClientRectangle,
                Enabled ? ForeColor : Color.Gainsboro,
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis |
                TextFormatFlags.SingleLine);
        }

        private Color GetCurrentBackColor()
        {
            if (!Enabled)
                return ControlPaint.Light(BackColor, 0.35f);
            if (_pressed)
                return ControlPaint.Dark(BackColor, 0.12f);
            if (_hovered)
                return ControlPaint.Light(BackColor, 0.12f);
            return BackColor;
        }

        private static GraphicsPath CreateRoundedPath(Rectangle bounds, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = Math.Max(2, radius * 2);
            diameter = Math.Min(diameter, Math.Min(bounds.Width, bounds.Height));
            Rectangle arc = new Rectangle(bounds.X, bounds.Y, diameter, diameter);

            path.AddArc(arc, 180, 90);
            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = bounds.X;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    // =========================================================
    // BOITE DE DIALOGUE POUR LE MOTIF D'ANNULATION
    // =========================================================

    internal static class Prompt
    {
        public static string Show(string label, string title)
        {
            using (var form = new Form
            {
                Text = title,
                Width = 470,
                Height = 190,
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            })
            {
                var lbl = new Label
                {
                    Text = label,
                    Left = 15,
                    Top = 15,
                    Width = 420,
                    Height = 35
                };

                var txt = new TextBox
                {
                    Left = 15,
                    Top = 52,
                    Width = 420
                };

                var ok = new Button
                {
                    Text = "Valider",
                    DialogResult = DialogResult.OK,
                    Left = 265,
                    Top = 95,
                    Width = 80
                };

                var cancel = new Button
                {
                    Text = "Annuler",
                    DialogResult = DialogResult.Cancel,
                    Left = 355,
                    Top = 95,
                    Width = 80
                };

                form.Controls.AddRange(new Control[]
                {
                    lbl,
                    txt,
                    ok,
                    cancel
                });

                form.AcceptButton = ok;
                form.CancelButton = cancel;

                return form.ShowDialog() == DialogResult.OK
                    ? txt.Text
                    : null;
            }
        }
    }
}
