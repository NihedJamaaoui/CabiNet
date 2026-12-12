
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using CabiNet.Models;
using CabiNet.Models.Entities;
using CabiNet.Presentation.Controllers;
using CabiNet.Presentation.Infrastructure;

namespace CabiNet.Presentation.Controls.Medical
{
    [ModulePage("consultations.view", "Consultations",
        "Dossiers et suivi des consultations médicales.")]
    public class ConsultationsControl : UserControl
    {
        private readonly UserSession _session;
        private readonly ConsultationController _controller;

        private DateTimePicker _day;
        private TextBox _search;
        private ComboBox _status;
        private ComboBox _doctorFilter;
        private ComboBox _specialtyFilter;
        private DataGridView _grid;
        private Label _count;

        private Button _edit;
        private Button _complete;

        private List<Consultation> _items = new List<Consultation>();
        private List<Patient> _patients = new List<Patient>();
        private List<User> _doctors = new List<User>();
        private List<Specialty> _specialties = new List<Specialty>();

        private bool _isGlobal;
        private bool _loadingFilters;

        private readonly Color Navy = Color.FromArgb(25, 52, 82);
        private readonly Color Teal = Color.FromArgb(25, 132, 153);

        public ConsultationsControl(UserSession session)
        {
            _session = session ?? throw new ArgumentNullException("session");

            _controller = new ConsultationController(session.UserId);

            _isGlobal = session.HasPermission("consultations.view.all");

            BuildUi();

            Load += (s, e) =>
            {
                LoadFilters();
                RefreshData();
            };
        }

        // =========================================================
        // CONSTRUCTION DE L'INTERFACE
        // =========================================================

        private void BuildUi()
        {
            Dock = DockStyle.Fill;
            BackColor = Color.FromArgb(244, 247, 250);

            var outer = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(24),
                BackColor = BackColor
            };

            Controls.Add(outer);

            var card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(22)
            };

            outer.Controls.Add(card);

            var title = new Label
            {
                Text = "Consultations médicales",
                Dock = DockStyle.Top,
                Height = 42,
                Font = new Font("Segoe UI", 21, FontStyle.Bold),
                ForeColor = Navy
            };

            card.Controls.Add(title);

            var subtitle = new Label
            {
                Text = _isGlobal
                    ? "Vue globale des consultations médicales"
                    : "Dossiers, diagnostics et suivi de vos patients",
                Dock = DockStyle.Top,
                Height = 30,
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = Color.Gray
            };

            card.Controls.Add(subtitle);

            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = _isGlobal ? 165 : 112,
                BackColor = Color.FromArgb(247, 249, 252),
                Padding = new Padding(8)
            };

            card.Controls.Add(header);

            var headerTitle = new Label
            {
                Text = _isGlobal
                    ? "Toutes les consultations"
                    : "Historique des consultations",
                Left = 10,
                Top = 8,
                Width = 420,
                Height = 30,
                Font = new Font("Segoe UI", 15, FontStyle.Bold),
                ForeColor = Navy
            };

            header.Controls.Add(headerTitle);

            _count = new Label
            {
                Text = "0 consultation",
                AutoSize = true,
                Top = 16,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.Gray
            };

            header.Controls.Add(_count);

            header.Resize += (s, e) =>
                _count.Left = header.ClientSize.Width - _count.Width - 14;

            // Date
            _day = new DateTimePicker
            {
                Format = DateTimePickerFormat.Short,
                Left = 10,
                Top = 52,
                Width = 135,
                Font = new Font("Segoe UI", 9)
            };

            // Recherche
            _search = new TextBox
            {
                Left = 165,
                Top = 52,
                Width = 220,
                Font = new Font("Segoe UI", 9)
            };

            // Statut
            _status = new ComboBox
            {
                Left = 405,
                Top = 52,
                Width = 125,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9)
            };

            _status.Items.AddRange(new object[]
            {
                "Tous",
                "Draft",
                "Completed",
                "Cancelled"
            });

            _status.SelectedIndex = 0;

            var refresh = MakeButton("Actualiser", 550, 49, 112, false);

            header.Controls.AddRange(new Control[]
            {
                _day, _search, _status, refresh
            });

            header.Controls.Add(new Label
            {
                Text = "Date",
                Left = 10,
                Top = 32,
                Width = 80,
                ForeColor = Color.DimGray,
                Font = new Font("Segoe UI", 8)
            });

            header.Controls.Add(new Label
            {
                Text = "Recherche patient / motif / diagnostic",
                Left = 165,
                Top = 32,
                Width = 230,
                ForeColor = Color.DimGray,
                Font = new Font("Segoe UI", 8)
            });

            header.Controls.Add(new Label
            {
                Text = "Statut",
                Left = 405,
                Top = 32,
                Width = 80,
                ForeColor = Color.DimGray,
                Font = new Font("Segoe UI", 8)
            });

            // Filtres supplémentaires de la vue globale
            if (_isGlobal)
            {
                _doctorFilter = new ComboBox
                {
                    Left = 10,
                    Top = 112,
                    Width = 270,
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    Font = new Font("Segoe UI", 9)
                };

                _specialtyFilter = new ComboBox
                {
                    Left = 300,
                    Top = 112,
                    Width = 230,
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    Font = new Font("Segoe UI", 9)
                };

                header.Controls.AddRange(new Control[]
                {
                    _doctorFilter,
                    _specialtyFilter
                });

                header.Controls.Add(new Label
                {
                    Text = "Médecin",
                    Left = 10,
                    Top = 92,
                    Width = 100,
                    ForeColor = Color.DimGray,
                    Font = new Font("Segoe UI", 8)
                });

                header.Controls.Add(new Label
                {
                    Text = "Spécialité",
                    Left = 300,
                    Top = 92,
                    Width = 100,
                    ForeColor = Color.DimGray,
                    Font = new Font("Segoe UI", 8)
                });

                _doctorFilter.SelectedIndexChanged +=
                    (s, e) =>
                    {
                        if (!_loadingFilters)
                            RefreshData();
                    };

                _specialtyFilter.SelectedIndexChanged +=
                    (s, e) =>
                    {
                        if (!_loadingFilters)
                            RefreshData();
                    };
            }

            refresh.Click += (s, e) => RefreshData();

            _day.ValueChanged += (s, e) => RefreshData();

            _status.SelectedIndexChanged +=
                (s, e) => RefreshData();

            _search.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    RefreshData();
                }
            };

            // Actions
            var actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 58,
                Padding = new Padding(0, 10, 0, 6),
                BackColor = Color.White,
                WrapContents = false
            };

            card.Controls.Add(actions);

            var add = MakeButton(
                "+ Nouvelle consultation", 0, 0, 260, true);

            _edit = MakeButton(
                "Modifier brouillon", 0, 0, 155, false);

            _complete = MakeButton(
                "Terminer", 0, 0, 115, false);

            var details = MakeButton(
                "Consulter", 0, 0, 115, false);

            actions.Controls.AddRange(new Control[]
            {
                add, details, _edit, _complete
            });

            add.Click += (s, e) =>
            {
                MessageBox.Show(
                    "Pour créer une consultation, ouvrez d'abord " +
                    "le dossier médical du patient.",
                    "CabiNet",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            };

            details.Click += (s, e) => OpenDetails();

            _edit.Click += (s, e) =>
            {
                var item = Selected();

                if (item != null)
                    OpenEditor(item);
            };

            _complete.Click += (s, e) => CompleteSelected();

            // Tableau
            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoGenerateColumns = false,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EnableHeadersVisualStyles = false
            };

            _grid.ColumnHeadersDefaultCellStyle =
                new DataGridViewCellStyle
                {
                    BackColor = Navy,
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 9, FontStyle.Bold),
                    Padding = new Padding(7),
                    SelectionBackColor = Navy
                };

            _grid.DefaultCellStyle =
                new DataGridViewCellStyle
                {
                    Font = new Font("Segoe UI", 9),
                    ForeColor = Color.FromArgb(45, 55, 65),
                    SelectionBackColor = Color.FromArgb(220, 239, 243),
                    SelectionForeColor = Navy,
                    Padding = new Padding(5)
                };

            _grid.RowTemplate.Height = 38;

            AddColumn("ConsultationId", "N°", 55);
            AddColumn("ConsultationDate", "Date / heure", 145,
                "dd/MM/yyyy HH:mm");
            AddColumn("PatientName", "Patient", 180);

            if (_isGlobal)
                AddColumn("DoctorName", "Médecin", 160);

            AddColumn("Reason", "Motif", 190);
            AddColumn("Diagnosis", "Diagnostic", 220);
            AddColumn("Status", "Statut", 95);

            card.Controls.Add(_grid);

            _grid.SelectionChanged +=
                (s, e) => UpdateActionState();

            _grid.CellDoubleClick +=
                (s, e) =>
                {
                    if (e.RowIndex >= 0)
                        OpenDetails();
                };
        }

        private void AddColumn(
            string property,
            string header,
            int minWidth,
            string format = null)
        {
            var col = new DataGridViewTextBoxColumn
            {
                DataPropertyName = property,
                HeaderText = header,
                MinimumWidth = minWidth,
                FillWeight = minWidth
            };

            if (!string.IsNullOrEmpty(format))
                col.DefaultCellStyle.Format = format;

            _grid.Columns.Add(col);
        }

        private Button MakeButton(
            string text,
            int left,
            int top,
            int width,
            bool primary)
        {
            return new Button
            {
                Text = text,
                Left = left,
                Top = top,
                Width = width,
                Height = 36,
                FlatStyle = FlatStyle.Flat,
                BackColor = primary ? Teal : Color.White,
                ForeColor = primary ? Color.White : Navy,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand,
                FlatAppearance =
                {
                    BorderColor = primary ? Teal : Color.LightGray
                }
            };
        }

        // =========================================================
        // CHARGER LES FILTRES
        // =========================================================

        private void LoadFilters()
        {
            if (!_isGlobal)
                return;

            try
            {
                _loadingFilters = true;

                _doctors = _controller.LoadDoctors();
                _specialties = _controller.LoadSpecialties();

                var doctorOptions = new List<FilterOption>
                {
                    new FilterOption(0, "Tous les médecins")
                };

                doctorOptions.AddRange(
                    _doctors.Select(d =>
                        new FilterOption(
                            d.UserId,
                            d.LastName + " " + d.FirstName)));

                _doctorFilter.DataSource = doctorOptions;
                _doctorFilter.SelectedIndex = 0;

                var specialtyOptions = new List<FilterOption>
                {
                    new FilterOption(0, "Toutes les spécialités")
                };

                specialtyOptions.AddRange(
                    _specialties.Select(s =>
                        new FilterOption(s.SpecialtyId, s.Name)));

                _specialtyFilter.DataSource = specialtyOptions;
                _specialtyFilter.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                ShowError("Impossible de charger les filtres.", ex);
            }
            finally
            {
                _loadingFilters = false;
            }
        }

        // =========================================================
        // ACTUALISER LES DONNÉES
        // =========================================================

        private void RefreshData()
        {
            if (_grid == null || _day == null || _status == null)
                return;

            try
            {
                string status = _status.SelectedItem == null
                    ? "Tous"
                    : _status.SelectedItem.ToString();

                string keyword = _search.Text.Trim();

                if (_isGlobal)
                {
                    int? doctorId = GetSelectedFilterId(_doctorFilter);
                    int? specialtyId = GetSelectedFilterId(_specialtyFilter);

                    _items = _controller.LoadAll(
                        _day.Value.Date,
                        status,
                        keyword,
                        doctorId,
                        specialtyId);
                }
                else
                {
                    _items = _controller.Load(
                        _day.Value.Date,
                        status,
                        keyword);
                }

                _patients = _controller.LoadPatients();

                var rows = _items.Select(c =>
                {
                    var row = new ConsultationRow
                    {
                        ConsultationId = c.ConsultationId,
                        ConsultationDate = c.ConsultationDate,
                        PatientName = PatientLabel(c.PatientId),
                        Reason = c.Reason,
                        Diagnosis = c.Diagnosis,
                        Status = GetStatusLabel(c.Status)
                    };

                    if (_isGlobal)
                        row.DoctorName = DoctorLabel(c.DoctorId);

                    return row;
                }).ToList();

                _grid.DataSource = rows;

                _count.Text = rows.Count +
                    (rows.Count > 1
                        ? " consultations"
                        : " consultation");

                UpdateActionState();
            }
            catch (Exception ex)
            {
                ShowError(
                    "Impossible de charger les consultations.", ex);
            }
        }

        private int? GetSelectedFilterId(ComboBox combo)
        {
            if (combo == null ||
                combo.SelectedItem == null)
                return null;

            var option = combo.SelectedItem as FilterOption;

            if (option == null || option.Id == 0)
                return null;

            return option.Id;
        }

        private string PatientLabel(int patientId)
        {
            var patient = _patients.FirstOrDefault(
                p => p.PatientId == patientId);

            return patient == null
                ? "Patient #" + patientId
                : patient.LastName + " " + patient.FirstName;
        }

        private string DoctorLabel(int doctorId)
        {
            var doctor = _doctors.FirstOrDefault(
                d => d.UserId == doctorId);

            return doctor == null
                ? "Médecin #" + doctorId
                : doctor.LastName + " " + doctor.FirstName;
        }

        private string SpecialtyLabel(int? specialtyId)
        {
            if (!specialtyId.HasValue)
                return "Non renseignée";

            var specialty = _specialties.FirstOrDefault(
                s => s.SpecialtyId == specialtyId.Value);

            return specialty == null
                ? "Spécialité #" + specialtyId.Value
                : specialty.Name;
        }

        private string GetStatusLabel(string status)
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

        // =========================================================
        // SÉLECTION
        // =========================================================

        private Consultation Selected()
        {
            if (_grid.CurrentRow == null)
                return null;

            int id = Convert.ToInt32(
                _grid.CurrentRow.Cells[0].Value);

            return _items.FirstOrDefault(
                c => c.ConsultationId == id);
        }

        private void UpdateActionState()
        {
            if (_edit == null || _complete == null)
                return;

            var item = Selected();

            bool ownDraft =
                item != null &&
                item.Status == "Draft" &&
                item.DoctorId == _session.UserId;

            _edit.Enabled =
                ownDraft &&
                _session.HasPermission("consultations.edit");

            _complete.Enabled =
                ownDraft &&
                _session.HasPermission("consultations.complete");
        }

        // =========================================================
        // DÉTAILS DANS UNE FENÊTRE POPUP
        // =========================================================

        private void OpenDetails()
        {
            var selected = Selected();

            if (selected == null)
            {
                MessageBox.Show(
                    "Sélectionnez une consultation.",
                    "CabiNet",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                return;
            }

            try
            {
                Consultation item = _isGlobal
                    ? _controller.GetGlobal(selected.ConsultationId)
                    : _controller.Get(selected.ConsultationId);

                bool canEdit =
                    item.DoctorId == _session.UserId &&
                    item.Status == "Draft" &&
                    _session.HasPermission("consultations.edit");

                string doctorName = _isGlobal
                    ? DoctorLabel(item.DoctorId)
                    : _session.FullName;

                string specialtyName = _isGlobal
                    ? SpecialtyLabel(item.SpecialtyId)
                    : "Non renseignée";

                bool canComplete =
                    item.DoctorId == _session.UserId &&
                    item.Status == "Draft" &&
                    _session.HasPermission("consultations.complete");

                using (var form = new ConsultationDetailsForm(
                    item,
                    PatientLabel(item.PatientId),
                    doctorName,
                    specialtyName,
                    canEdit,
                    canComplete))
                {
                    DialogResult result = form.ShowDialog(FindForm());

                    if (result == DialogResult.OK && canEdit)
                    {
                        OpenEditor(item);
                    }
                    else if (result == DialogResult.Yes && canComplete)
                    {
                        CompleteSelected();
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError("Impossible d'afficher les détails de la consultation.", ex);
            }
        }

        // =========================================================
        // MODIFIER UN BROUILLON
        // =========================================================

        private void OpenEditor(Consultation existing)
        {
            try
            {
                if (existing == null)
                    return;

                if (existing.DoctorId != _session.UserId)
                {
                    MessageBox.Show(
                        "Vous ne pouvez modifier que vos propres consultations.",
                        "Accès refusé",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    return;
                }

                if (existing.Status != "Draft" ||
                    !_session.HasPermission("consultations.edit"))
                {
                    MessageBox.Show(
                        "Vous ne disposez pas du droit de modifier cette consultation.",
                        "Accès refusé",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    return;
                }

                var patients = _controller.LoadPatients();

                using (var form =
                    new ConsultationEditorForm(patients, existing))
                {
                    if (form.ShowDialog(FindForm()) == DialogResult.OK)
                    {
                        _controller.Update(form.Result);

                        RefreshData();

                        MessageBox.Show(
                            "Consultation enregistrée.",
                            "CabiNet",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError(
                    "Impossible de modifier la consultation.", ex);
            }
        }

        // =========================================================
        // TERMINER UNE CONSULTATION
        // =========================================================

        private void CompleteSelected()
        {
            var item = Selected();

            if (item == null)
            {
                MessageBox.Show("Sélectionnez une consultation.");
                return;
            }

            if (item.DoctorId != _session.UserId)
            {
                MessageBox.Show(
                    "Vous ne pouvez terminer que vos propres consultations.",
                    "Accès refusé",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            if (!_session.HasPermission("consultations.complete"))
                return;

            if (MessageBox.Show(
                "Terminer cette consultation ? Elle ne sera ensuite plus modifiable.",
                "Confirmation",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                _controller.Complete(item.ConsultationId);

                RefreshData();

                MessageBox.Show(
                    "Consultation terminée.",
                    "CabiNet",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                ShowError(
                    "Impossible de terminer la consultation.", ex);
            }
        }

        // =========================================================
        // UTILITAIRES
        // =========================================================

        private static void ShowError(string message, Exception ex)
        {
            MessageBox.Show(
                message + Environment.NewLine +
                Environment.NewLine + ex.Message,
                "CabiNet",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        private class FilterOption
        {
            public int Id { get; private set; }
            public string Label { get; private set; }

            public FilterOption(int id, string label)
            {
                Id = id;
                Label = label;
            }

            public override string ToString()
            {
                return Label;
            }
        }

        private class ConsultationRow
        {
            public int ConsultationId { get; set; }
            public DateTime ConsultationDate { get; set; }
            public string PatientName { get; set; }
            public string DoctorName { get; set; }
            public string Reason { get; set; }
            public string Diagnosis { get; set; }
            public string Status { get; set; }
        }
    }
}
