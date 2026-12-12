
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using CabiNet.Models;
using CabiNet.Models.Entities;
using CabiNet.Presentation.Controllers;

namespace CabiNet.Presentation.Controls.Medical
{
    public sealed class MedicalAlertsControl : UserControl
    {
        private readonly UserSession _session;
        private readonly int _patientId;
        private readonly MedicalAlertController _controller;

        private readonly DataGridView _grid;
        private readonly Label _info;

        private readonly Button _takeButton;
        private readonly Button _closeButton;

        private readonly TextBox _searchBox;
        private readonly ComboBox _statusFilter;
        private readonly ComboBox _priorityFilter;

        private List<MedicalAlert> _allAlerts = new List<MedicalAlert>();

        public MedicalAlertsControl(UserSession session, int patientId)
        {
            _session = session ?? throw new ArgumentNullException("session");

            if (patientId <= 0)
                throw new ArgumentException("Patient invalide.");

            _patientId = patientId;
            _controller = new MedicalAlertController(session.UserId);

            Dock = DockStyle.Fill;
            BackColor = Color.White;
            Padding = new Padding(8);

            // =========================
            // EN-TÊTE ET COMPTEURS
            // =========================

            var top = new Panel
            {
                Dock = DockStyle.Top,
                Height = 95,
                BackColor = Color.White
            };

            _info = new Label
            {
                Dock = DockStyle.Top,
                Height = 38,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Color.FromArgb(51, 65, 85)
            };

            var filterPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 48,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 5, 0, 0),
                BackColor = Color.White
            };

            // Recherche
            _searchBox = new TextBox
            {
                Width = 220,
                Height = 30,
                Font = new Font("Segoe UI", 9),
                Margin = new Padding(3, 5, 8, 3)
            };

            _searchBox.TextChanged += (s, e) => ApplyFilters();

            // Filtre par statut
            _statusFilter = new ComboBox
            {
                Width = 155,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9),
                Margin = new Padding(3, 5, 8, 3)
            };

            _statusFilter.Items.AddRange(new object[]
            {
                "Tous les statuts",
                "Nouvelle",
                "Prise en charge",
                "Clôturée"
            });

            _statusFilter.SelectedIndex = 0;
            _statusFilter.SelectedIndexChanged +=
                (s, e) => ApplyFilters();

            // Filtre par gravité
            _priorityFilter = new ComboBox
            {
                Width = 145,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9),
                Margin = new Padding(3, 5, 8, 3)
            };

            _priorityFilter.Items.AddRange(new object[]
            {
                "Toutes les gravités",
                "Critique",
                "Élevée",
                "Moyenne",
                "Faible"
            });

            _priorityFilter.SelectedIndex = 0;
            _priorityFilter.SelectedIndexChanged +=
                (s, e) => ApplyFilters();

            // Réinitialiser
            var reset = MakeButton("Réinitialiser", 115);
            reset.Height = 30;
            reset.Margin = new Padding(3, 4, 3, 3);
            reset.Click += (s, e) => ResetFilters();

            filterPanel.Controls.Add(_searchBox);
            filterPanel.Controls.Add(_statusFilter);
            filterPanel.Controls.Add(_priorityFilter);
            filterPanel.Controls.Add(reset);

            top.Controls.Add(filterPanel);
            top.Controls.Add(_info);

            // =========================
            // TABLEAU
            // =========================

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells
            };

            // Identifiant caché
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "AlertId",
                DataPropertyName = "AlertId",
                Visible = false
            });

            // Statut SQL caché : New, Reviewed, Closed
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "StatusCode",
                DataPropertyName = "StatusCode",
                Visible = false
            });

            // Date
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "CreatedAt",
                DataPropertyName = "CreatedAt",
                HeaderText = "Date",
                FillWeight = 18,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Format = "dd/MM/yyyy HH:mm"
                }
            });

            // Alerte
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Title",
                DataPropertyName = "Title",
                HeaderText = "Alerte",
                FillWeight = 22
            });

            // Justification
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Description",
                DataPropertyName = "Description",
                HeaderText = "Justification",
                FillWeight = 38
            });

            // Gravité
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Priority",
                DataPropertyName = "Priority",
                HeaderText = "Gravité",
                FillWeight = 10
            });

            // Suivi
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Status",
                DataPropertyName = "Status",
                HeaderText = "Suivi",
                FillWeight = 12
            });

            _grid.SelectionChanged += (s, e) => UpdateButtons();

            // =========================
            // BOUTONS DU BAS
            // =========================

            var footer = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 55,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(5),
                BackColor = Color.White
            };

            _closeButton = MakeButton("Clôturer", 110);
            _takeButton = MakeButton("Prendre en charge", 155);

            _closeButton.Click += CloseButton_Click;
            _takeButton.Click += TakeButton_Click;

            footer.Controls.Add(_closeButton);
            footer.Controls.Add(_takeButton);

            // Assemblage
            Controls.Add(_grid);
            Controls.Add(footer);
            Controls.Add(top);

            Reload();
        }

        // Réinitialiser les filtres et afficher toutes les alertes
        private void ResetFilters()
        {
            _searchBox.Clear();

            _statusFilter.SelectedIndex = 0;
            _priorityFilter.SelectedIndex = 0;

            ApplyFilters();
        }

        // =========================
        // CRÉATION DES BOUTONS
        // =========================

        private static Button MakeButton(string text, int width)
        {
            var button = new Button
            {
                Text = text,
                Width = width,
                Height = 32,
                BackColor = Color.FromArgb(25, 132, 153),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(4)
            };

            button.FlatAppearance.BorderSize = 0;

            return button;
        }

        // =========================
        // TRADUCTION
        // =========================

        private string TranslatePriority(string priority)
        {
            switch (priority)
            {
                case "Critical": return "Critique";
                case "High": return "Élevée";
                case "Medium": return "Moyenne";
                case "Low": return "Faible";
                default: return priority;
            }
        }

        private string TranslateStatus(string status)
        {
            switch (status)
            {
                case "New": return "Nouvelle";
                case "Reviewed": return "Prise en charge";
                case "Closed": return "Clôturée";
                default: return status;
            }
        }

        // =========================
        // COMPTEURS
        // =========================

        private void UpdateCounters()
        {
            int total = _allAlerts.Count;
            int toFollow = _allAlerts.Count(x => x.Status != "Closed");
            int closed = _allAlerts.Count(x => x.Status == "Closed");

            _info.Text = total + " alerte(s)  •  "
                + toFollow + " à suivre  •  "
                + closed + " clôturée(s)";
        }

        // =========================
        // FILTRES
        // =========================

        private void ApplyFilters()
        {
            if (_grid == null)
                return;

            string search = _searchBox.Text.Trim();

            string selectedStatus =
                _statusFilter.SelectedItem == null
                ? "Tous les statuts"
                : _statusFilter.SelectedItem.ToString();

            string selectedPriority =
                _priorityFilter.SelectedItem == null
                ? "Toutes les gravités"
                : _priorityFilter.SelectedItem.ToString();

            var filtered = _allAlerts.Where(x =>
            {
                // Recherche dans le titre et la description
                bool matchesSearch =
                    string.IsNullOrWhiteSpace(search) ||
                    (x.Title ?? "").IndexOf(
                        search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (x.Description ?? "").IndexOf(
                        search, StringComparison.OrdinalIgnoreCase) >= 0;

                // Filtre statut
                bool matchesStatus =
                    selectedStatus == "Tous les statuts" ||
                    TranslateStatus(x.Status) == selectedStatus;

                // Filtre gravité
                bool matchesPriority =
                    selectedPriority == "Toutes les gravités" ||
                    TranslatePriority(x.Priority) == selectedPriority;

                return matchesSearch &&
                       matchesStatus &&
                       matchesPriority;
            }).ToList();

            _grid.DataSource = filtered.Select(x => new
            {
                AlertId = x.MedicalAlertId,
                StatusCode = x.Status,
                CreatedAt = x.CreatedAt,
                Title = x.Title,
                Description = x.Description,
                Priority = TranslatePriority(x.Priority),
                Status = TranslateStatus(x.Status)
            }).ToList();

            UpdateButtons();
        }

        // =========================
        // CHARGEMENT DES ALERTES
        // =========================

        private void Reload()
        {
            try
            {
                _allAlerts = _controller.Load(_patientId);

                UpdateCounters();
                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Chargement des alertes",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        // =========================
        // IDENTIFIANT SÉLECTIONNÉ
        // =========================

        private long SelectedId()
        {
            if (_grid.CurrentRow == null)
                throw new InvalidOperationException(
                    "Veuillez sélectionner une alerte.");

            var value = _grid.CurrentRow.Cells["AlertId"].Value;

            if (value == null || value == DBNull.Value)
                throw new InvalidOperationException(
                    "Identifiant de l'alerte introuvable.");

            return Convert.ToInt64(value);
        }

        // =========================
        // PRENDRE EN CHARGE
        // =========================

        private void TakeButton_Click(object sender, EventArgs e)
        {
            ExecuteSelected(
                "Voulez-vous prendre en charge cette alerte ?",
                () => _controller.Take(SelectedId()),
                "L'alerte a été prise en charge avec succès.");
        }

        // =========================
        // CLÔTURER
        // =========================

        private void CloseButton_Click(object sender, EventArgs e)
        {
            ExecuteSelected(
                "Voulez-vous clôturer cette alerte ?",
                () => _controller.Close(SelectedId()),
                "L'alerte a été clôturée avec succès.");
        }

        // =========================
        // EXÉCUTION DES ACTIONS
        // =========================

        private void ExecuteSelected(
            string confirmation,
            Action action,
            string successMessage)
        {
            try
            {
                SelectedId();

                var result = MessageBox.Show(
                    confirmation,
                    "Confirmation",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (result != DialogResult.Yes)
                    return;

                action();

                Reload();

                MessageBox.Show(
                    successMessage,
                    "Suivi des alertes",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Suivi des alertes",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        // =========================
        // ACTIVATION DES BOUTONS
        // =========================

        private void UpdateButtons()
        {
            if (_grid.CurrentRow == null)
            {
                _takeButton.Enabled = false;
                _closeButton.Enabled = false;
                return;
            }

            string status = Convert.ToString(
                _grid.CurrentRow.Cells["StatusCode"].Value);

            _takeButton.Enabled = status == "New";
            _closeButton.Enabled = status == "Reviewed";
        }
    }

}
