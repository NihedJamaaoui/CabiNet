
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
using CabiNet.Models;
using CabiNet.Models.DTOs;
using CabiNet.Models.Entities;
using CabiNet.Presentation.Controllers;

namespace CabiNet.Presentation.Controls.Medical
{
    public class PatientMedicalRecordControl : UserControl
    {
        private readonly UserSession _session;
        private readonly int _patientId;
        private readonly PatientMedicalRecordController _controller;
        private readonly ConsultationController _consultationController;
        private readonly MedicalMeasurementController _measurementController;

        private readonly TabControl _tabs;
        private readonly Label _identity;
        private readonly Label _summary;
        private readonly Panel _chartPanel;

        private PatientMedicalRecordData _data;

        // Contrôles et données de l'onglet Mesures & graphiques.
        private ComboBox _measurementTypeFilter;
        private DataGridView _measurementGrid;
        private TrendChartView _trendChart;
        private Label _measurementCountLabel;
        private List<MeasurementType> _measurementTypes =
            new List<MeasurementType>();

        private readonly Color _navy = Color.FromArgb(25, 52, 82);
        private readonly Color _teal = Color.FromArgb(25, 132, 153);
        private readonly Color _muted = Color.FromArgb(100, 116, 139);

        public PatientMedicalRecordControl(UserSession session, int patientId)
        {
            if (session == null)
                throw new ArgumentNullException("session");

            if (patientId <= 0)
                throw new ArgumentException("PatientId invalide.");

            _session = session;
            _patientId = patientId;

            _controller = new PatientMedicalRecordController(session.UserId);
            _consultationController = new ConsultationController(session.UserId);
            _measurementController = new MedicalMeasurementController(session.UserId);

            _tabs = new TabControl();
            _identity = new Label();
            _summary = new Label();
            _chartPanel = new Panel();

            BuildUi();
            LoadRecord();
        }

        // =========================================================
        // CONSTRUCTION DE L'INTERFACE
        // =========================================================

        private void BuildUi()
        {
            Dock = DockStyle.Fill;
            BackColor = Color.FromArgb(244, 247, 250);
            // Le contrôle utilise toute la surface disponible.
            Padding = new Padding(2);

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = BackColor,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };

            // En-tête et barre d'action plus compacts ; les onglets prennent
            // tout l'espace restant.
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var header = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(8, 5, 8, 3),
                Margin = new Padding(0)
            };

            _identity.Dock = DockStyle.Top;
            _identity.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            _identity.ForeColor = _navy;
            _identity.Height = 30;

            _summary.Dock = DockStyle.Top;
            _summary.Font = new Font("Segoe UI", 9F);
            _summary.ForeColor = _muted;
            _summary.Height = 24;

            header.Controls.Add(_summary);
            header.Controls.Add(_identity);

            var stats = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Padding = new Padding(0),
                Margin = new Padding(0)
            };

            var btnNewConsultation = new Button
            {
                Text = "+ Nouvelle consultation",
                Width = 210,
                Height = 34,
                Location = new Point(0, 3),
                BackColor = _teal,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            btnNewConsultation.FlatAppearance.BorderSize = 0;
            btnNewConsultation.Click += (s, e) => BeginConsultation(null);

            stats.Controls.Add(btnNewConsultation);

            _tabs.Dock = DockStyle.Fill;
            _tabs.Font = new Font("Segoe UI", 9F);
            _tabs.Margin = new Padding(0);
            _tabs.Padding = new Point(6, 3);

            root.Controls.Add(header, 0, 0);
            root.Controls.Add(stats, 0, 1);
            root.Controls.Add(_tabs, 0, 2);

            Controls.Add(root);
        }

        // =========================================================
        // NOUVELLE CONSULTATION
        // =========================================================

        public void BeginConsultation(int? appointmentId)
        {
            if (!_session.HasPermission("consultations.create"))
            {
                MessageBox.Show(
                    "Vous n'avez pas la permission de créer une consultation.",
                    "Accès refusé",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            try
            {
                List<Patient> patients =
                    _consultationController.LoadPatients();

                Consultation existing = null;

                if (appointmentId.HasValue)
                {
                    existing = _consultationController.StartFromAppointment(
                        appointmentId.Value);

                    if (existing.PatientId != _patientId)
                    {
                        throw new InvalidOperationException(
                            "Le rendez-vous ne correspond pas au patient ouvert.");
                    }

                    if (existing.Status != "Draft")
                    {
                        MessageBox.Show(
                            existing.Status == "Completed"
                                ? "Une consultation existe déjà et elle est terminée."
                                : "La consultation associée à ce rendez-vous est annulée.",
                            "Consultation existante",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);

                        LoadRecord();
                        return;
                    }
                }

                using (var form = new ConsultationEditorForm(
                    patients,
                    existing,
                    _patientId,
                    appointmentId))
                {
                    if (form.ShowDialog(FindForm()) != DialogResult.OK)
                        return;

                    if (existing == null)
                    {
                        _consultationController.Create(form.Result);
                    }
                    else
                    {
                        _consultationController.Update(form.Result);
                    }
                }

                LoadRecord();
                _tabs.SelectedIndex = 1;

                MessageBox.Show(
                    "La consultation a été enregistrée avec succès.",
                    "CabiNet",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Impossible de démarrer la consultation.\n\n" + ex.Message,
                    "CabiNet",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        // =========================================================
        // CHARGEMENT DU DOSSIER
        // =========================================================

        private void LoadRecord()
        {
            try
            {
                _data = _controller.Open(_patientId);

                _identity.Text =
                    _data.LastName + " " + _data.FirstName +
                    "   |   Dossier : " + _data.MedicalRecordNumber;

                string dob = _data.DateOfBirth.HasValue
                    ? _data.DateOfBirth.Value.ToString("dd/MM/yyyy")
                    : "Non renseignée";

                _summary.Text =
                    "Né(e) le " + dob +
                    "   •   " + Safe(_data.Gender) +
                    "   •   " + Safe(_data.Phone) +
                    "   •   " + Safe(_data.Email);

                BuildTabs();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Impossible d'ouvrir le dossier médical.\n\n" + ex.Message,
                    "CabiNet",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        // =========================================================
        // CONSTRUCTION DES ONGLETS
        // =========================================================

        private void BuildTabs()
        {
            _tabs.TabPages.Clear();

            var identity = new TabPage("Identité");
            var consultations = new TabPage("Consultations");
            var measurements = new TabPage("Mesures & graphiques");
            var alerts = new TabPage("Alertes");
            var prescriptions = new TabPage("Prescriptions");
            

            identity.Controls.Add(BuildIdentityPanel());

            // Le tableau des consultations conserve les identifiants.
            consultations.Controls.Add(BuildConsultationsGrid());

            measurements.Controls.Add(BuildMeasurementsPanel());

            if (_session.HasPermission("medical.alerts.view"))
            {
                alerts.Controls.Add(new MedicalAlertsControl(_session, _patientId));
            }
            else
            {
                alerts.Controls.Add(BuildGrid(
                    _data.Alerts.Select(x => new
                    {
                        Date = x.CreatedAt.ToString("dd/MM/yyyy HH:mm"),
                        Alerte = x.Title,
                        Description = x.Description,
                        Priorite = x.Priority,
                        Statut = x.Status
                    }).ToList()));
            }

            // Réutiliser l'écran complet des prescriptions, filtré sur le patient du dossier.
            prescriptions.Controls.Add(
                new PrescriptionsControl(_session, _patientId));

            

            _tabs.TabPages.AddRange(new[]
            {
                identity,
                consultations,
                measurements,
                alerts,
                prescriptions,
                
            });
        }

        // =========================================================
        // TABLEAU INTERACTIF DES CONSULTATIONS
        // =========================================================

        private Control BuildConsultationsGrid()
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                Cursor = Cursors.Hand,
                DataSource = _data.Consultations,
                GridColor = Color.FromArgb(229, 235, 241),
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
                EnableHeadersVisualStyles = false
            };

            grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = _navy,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Padding = new Padding(5),
                SelectionBackColor = _navy,
                SelectionForeColor = Color.White
            };

            grid.DefaultCellStyle = new DataGridViewCellStyle
            {
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(45, 55, 65),
                BackColor = Color.White,
                SelectionBackColor = Color.FromArgb(220, 239, 243),
                SelectionForeColor = _navy,
                Padding = new Padding(4, 2, 4, 2)
            };

            grid.AlternatingRowsDefaultCellStyle.BackColor =
                Color.FromArgb(247, 249, 252);

            grid.ColumnHeadersHeight = 38;
            grid.RowTemplate.Height = 36;

            // Colonnes définies explicitement : aucun nom de propriété C#
            // ne sera affiché directement à l'écran.
            AddConsultationColumn(grid, "ConsultationDate", "Date et heure", 115,
                "dd/MM/yyyy HH:mm");
            AddConsultationColumn(grid, "DoctorName", "Médecin", 105);
            AddConsultationColumn(grid, "SpecialtyName", "Spécialité", 105);
            AddConsultationColumn(grid, "Reason", "Motif", 125);
            AddConsultationColumn(grid, "Diagnosis", "Diagnostic", 145);
            AddConsultationColumn(grid, "Status", "Statut", 75);
            AddConsultationColumn(grid, "AppointmentId", "N° rendez-vous", 85);

            // Double-clic sur une consultation pour ouvrir ses détails.
            grid.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex < 0)
                    return;

                var row = grid.Rows[e.RowIndex]
                    .DataBoundItem as PatientConsultationRow;

                if (row != null)
                    OpenConsultation(row);
            };

            grid.CellMouseEnter += (s, e) =>
            {
                if (e.RowIndex >= 0)
                    grid.Cursor = Cursors.Hand;
            };

            return grid;
        }

        private void AddConsultationColumn(
            DataGridView grid,
            string propertyName,
            string header,
            float fillWeight,
            string format = null)
        {
            var column = new DataGridViewTextBoxColumn
            {
                Name = propertyName,
                DataPropertyName = propertyName,
                HeaderText = header,
                FillWeight = fillWeight,
                SortMode = DataGridViewColumnSortMode.Automatic,
                MinimumWidth = 65
            };

            if (!String.IsNullOrWhiteSpace(format))
                column.DefaultCellStyle.Format = format;

            grid.Columns.Add(column);
        }

        // =========================================================
        // OUVRIR UNE CONSULTATION
        // =========================================================

        private void OpenConsultation(PatientConsultationRow row)
        {
            try
            {
                Consultation consultation;

                // Une session avec le droit global peut consulter
                // les informations complètes de toutes les consultations.
                if (_session.HasPermission("consultations.view.all"))
                {
                    consultation = _consultationController.GetGlobal(
                        row.ConsultationId);
                }
                else
                {
                    try
                    {
                        // Récupération complète si la consultation appartient
                        // au médecin connecté.
                        consultation = _consultationController.Get(
                            row.ConsultationId);
                    }
                    catch (InvalidOperationException)
                    {
                        // Sinon, afficher les informations présentes
                        // dans le dossier en lecture seule.
                        consultation = new Consultation
                        {
                            ConsultationId = row.ConsultationId,
                            PatientId = _patientId,
                            ConsultationDate = row.ConsultationDate,
                            Reason = row.Reason,
                            Diagnosis = row.Diagnosis,
                            AppointmentId = row.AppointmentId,
                            Status = row.Status,
                            DoctorId = 0
                        };
                    }
                }

                bool isOwner =
                    consultation.DoctorId == _session.UserId;

                bool isDraft = consultation.Status == "Draft";

                bool canEdit =
                    isOwner &&
                    isDraft &&
                    _session.HasPermission("consultations.edit");

                bool canComplete =
                    isOwner &&
                    isDraft &&
                    _session.HasPermission("consultations.complete");

                using (var form = new ConsultationDetailsForm(
                    consultation,
                    _data.FirstName + " " + _data.LastName,
                    row.DoctorName,
                    row.SpecialtyName,
                    canEdit,
                    canComplete))
                {
                    DialogResult result = form.ShowDialog(FindForm());

                    if (result == DialogResult.OK && canEdit)
                    {
                        EditConsultation(consultation);
                    }
                    else if (result == DialogResult.Yes && canComplete)
                    {
                        CompleteConsultation(consultation);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Impossible d'ouvrir cette consultation.\n\n" + ex.Message,
                    "CabiNet",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        // =========================================================
        // MODIFIER UNE CONSULTATION
        // =========================================================

        private void EditConsultation(Consultation consultation)
        {
            try
            {
                if (consultation == null)
                    return;

                if (consultation.DoctorId != _session.UserId ||
                    consultation.Status != "Draft")
                {
                    MessageBox.Show(
                        "Vous pouvez uniquement modifier vos propres brouillons.",
                        "Accès refusé",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    return;
                }

                if (!_session.HasPermission("consultations.edit"))
                {
                    MessageBox.Show(
                        "Vous n'avez pas la permission de modifier cette consultation.",
                        "Accès refusé",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    return;
                }

                List<Patient> patients =
                    _consultationController.LoadPatients();

                using (var form = new ConsultationEditorForm(
                    patients,
                    consultation,
                    _patientId,
                    consultation.AppointmentId))
                {
                    if (form.ShowDialog(FindForm()) != DialogResult.OK)
                        return;

                    _consultationController.Update(form.Result);
                }

                LoadRecord();
                _tabs.SelectedIndex = 1;

                MessageBox.Show(
                    "La consultation a été modifiée avec succès.",
                    "CabiNet",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Impossible de modifier la consultation.\n\n" + ex.Message,
                    "CabiNet",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        // =========================================================
        // TERMINER UNE CONSULTATION
        // =========================================================

        private void CompleteConsultation(Consultation consultation)
        {
            try
            {
                if (consultation == null)
                    return;

                if (consultation.DoctorId != _session.UserId ||
                    consultation.Status != "Draft")
                {
                    MessageBox.Show(
                        "Vous pouvez uniquement terminer vos propres brouillons.",
                        "Accès refusé",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    return;
                }

                if (!_session.HasPermission("consultations.complete"))
                {
                    MessageBox.Show(
                        "Vous n'avez pas la permission de terminer cette consultation.",
                        "Accès refusé",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    return;
                }

                if (MessageBox.Show(
                    "Voulez-vous vraiment terminer cette consultation ?",
                    "Confirmation",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question) != DialogResult.Yes)
                {
                    return;
                }

                _consultationController.Complete(
                    consultation.ConsultationId);

                LoadRecord();
                _tabs.SelectedIndex = 1;

                MessageBox.Show(
                    "La consultation a été terminée avec succès.",
                    "CabiNet",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Impossible de terminer la consultation.\n\n" + ex.Message,
                    "CabiNet",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        // =========================================================
        // IDENTITÉ DU PATIENT
        // =========================================================

        private Control BuildIdentityPanel()
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(10),
                BackColor = Color.White
            };

            var text = new Label
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                Font = new Font("Segoe UI", 10F),
                ForeColor = _navy,
                Text =
                    "NUMÉRO DE DOSSIER : " + Safe(_data.MedicalRecordNumber) + "\r\n\r\n" +
                    "Nom : " + Safe(_data.LastName) + "\r\n" +
                    "Prénom : " + Safe(_data.FirstName) + "\r\n" +
                    "Date de naissance : " +
                    (_data.DateOfBirth.HasValue
                        ? _data.DateOfBirth.Value.ToString("dd/MM/yyyy")
                        : "Non renseignée") + "\r\n" +
                    "Genre : " + Safe(_data.Gender) + "\r\n" +
                    "Téléphone : " + Safe(_data.Phone) + "\r\n" +
                    "Email : " + Safe(_data.Email) + "\r\n" +
                    "Adresse : " + Safe(_data.Address) + "\r\n\r\n" +
                    "CONTACT D'URGENCE\r\n" +
                    "Nom : " + Safe(_data.EmergencyContactName) + "\r\n" +
                    "Téléphone : " + Safe(_data.EmergencyContactPhone)
            };

            panel.Controls.Add(text);
            return panel;
        }

        // =========================================================
        // MESURES ET GRAPHIQUES
        // =========================================================

        private Control BuildMeasurementsPanel()
        {
            // La partie supérieure contient les filtres et les actions.
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = Color.White,
                Padding = new Padding(4),
                Margin = new Padding(0)
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 52));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 48));

            var toolbar = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0) };

            var filterLabel = new Label
            {
                Text = "Type de mesure",
                Left = 4,
                Top = 15,
                Width = 105,
                Height = 22,
                ForeColor = _navy,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };

            _measurementTypeFilter = new ComboBox
            {
                Left = 112,
                Top = 10,
                Width = 220,
                Height = 30,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _measurementTypeFilter.SelectedIndexChanged +=
                (s, e) => RefreshMeasurementView();

            _measurementCountLabel = new Label
            {
                Left = 345,
                Top = 15,
                Width = 180,
                Height = 22,
                ForeColor = _muted,
                TextAlign = ContentAlignment.MiddleLeft
            };

            var addButton = new Button
            {
                Text = "+ Ajouter une mesure",
                Width = 175,
                Height = 34,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = _teal,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            addButton.FlatAppearance.BorderSize = 0;
            addButton.Left = Math.Max(540, toolbar.Width - addButton.Width - 8);
            addButton.Top = 7;
            toolbar.Resize += (s, e) =>
                addButton.Left = Math.Max(540, toolbar.ClientSize.Width - addButton.Width - 8);
            addButton.Enabled = _session.HasPermission("measurements.create");
            addButton.Click += (s, e) => AddMeasurement();

            toolbar.Controls.Add(filterLabel);
            toolbar.Controls.Add(_measurementTypeFilter);
            toolbar.Controls.Add(_measurementCountLabel);
            toolbar.Controls.Add(addButton);

            _trendChart = new TrendChartView { Dock = DockStyle.Fill };
            _measurementGrid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoGenerateColumns = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };
            StyleMeasurementGrid(_measurementGrid);

            root.Controls.Add(toolbar, 0, 0);
            root.Controls.Add(_trendChart, 0, 1);
            root.Controls.Add(_measurementGrid, 0, 2);

            try
            {
                if (!_session.HasPermission("measurements.view"))
                {
                    _measurementTypeFilter.Enabled = false;
                    addButton.Enabled = false;
                    _measurementCountLabel.Text = "Accès aux mesures non autorisé";
                    _measurementGrid.DataSource = null;
                    _trendChart.SetData(null);
                    return root;
                }

                _measurementTypes = _measurementController.LoadTypes();

                _measurementTypeFilter.DataSource = _measurementTypes;
                _measurementTypeFilter.DisplayMember = "Name";
                _measurementTypeFilter.ValueMember = "MeasurementTypeId";

                if (_measurementTypes.Count == 0)
                {
                    _measurementTypeFilter.Enabled = false;
                    _measurementCountLabel.Text = "Aucun type de mesure actif";
                    _measurementGrid.DataSource = null;
                    _trendChart.SetData(null);
                }
                else
                {
                    // Préselectionner le type de la mesure la plus récente.
                    var latest = _data.Measurements.FirstOrDefault();
                    if (latest != null)
                    {
                        var match = _measurementTypes.FirstOrDefault(x =>
                            String.Equals(x.Name, latest.MeasurementName,
                                StringComparison.OrdinalIgnoreCase));
                        if (match != null)
                            _measurementTypeFilter.SelectedValue = match.MeasurementTypeId;
                    }
                    RefreshMeasurementView();
                }
            }
            catch (Exception ex)
            {
                _measurementCountLabel.Text = "Impossible de charger les mesures";
                _measurementGrid.DataSource = null;
                _trendChart.SetData(null);
                MessageBox.Show(
                    "Impossible de charger les mesures médicales.\n\n" + ex.Message,
                    "CabiNet",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }

            return root;
        }

        private void StyleMeasurementGrid(DataGridView grid)
        {
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = _navy;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font =
                new Font("Segoe UI", 9F, FontStyle.Bold);
            grid.ColumnHeadersHeight = 38;
            grid.RowTemplate.Height = 34;
        }

        private void RefreshMeasurementView()
        {
            if (_measurementTypeFilter == null ||
                _measurementTypeFilter.SelectedValue == null ||
                _measurementGrid == null ||
                !_session.HasPermission("measurements.view"))
                return;

            try
            {
                int typeId = Convert.ToInt32(_measurementTypeFilter.SelectedValue);
                var rows = _measurementController.LoadPatientMeasurements(
                    _patientId, typeId);

                _measurementGrid.DataSource = null;
                _measurementGrid.DataSource = rows;

                if (_measurementGrid.Columns["MeasurementId"] != null)
                    _measurementGrid.Columns["MeasurementId"].Visible = false;
                if (_measurementGrid.Columns["RecordedAt"] != null)
                {
                    _measurementGrid.Columns["RecordedAt"].HeaderText = "Date";
                    _measurementGrid.Columns["RecordedAt"].DefaultCellStyle.Format =
                        "dd/MM/yyyy HH:mm";
                    _measurementGrid.Columns["RecordedAt"].DisplayIndex = 0;
                }
                if (_measurementGrid.Columns["MeasurementName"] != null)
                    _measurementGrid.Columns["MeasurementName"].HeaderText = "Mesure";
                if (_measurementGrid.Columns["Value"] != null)
                    _measurementGrid.Columns["Value"].HeaderText = "Valeur";
                if (_measurementGrid.Columns["Unit"] != null)
                    _measurementGrid.Columns["Unit"].HeaderText = "Unité";
                if (_measurementGrid.Columns["Notes"] != null)
                    _measurementGrid.Columns["Notes"].HeaderText = "Notes";

                _measurementCountLabel.Text =
                    rows.Count + (rows.Count > 1 ? " mesures" : " mesure");

                // Le graphique reçoit uniquement les valeurs du type choisi.
                _trendChart.SetData(rows);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Impossible d'actualiser les mesures.\n\n" + ex.Message,
                    "CabiNet",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void AddMeasurement()
        {
            if (!_session.HasPermission("measurements.create"))
            {
                MessageBox.Show(
                    "Vous ne disposez pas du droit d'ajouter une mesure.",
                    "Accès refusé",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            try
            {
                // Conserver le type actuellement affiché avant l'ajout.
                int? previousTypeId = null;
                if (_measurementTypeFilter != null &&
                    _measurementTypeFilter.SelectedValue != null)
                {
                    int parsedTypeId;
                    if (Int32.TryParse(
                        Convert.ToString(_measurementTypeFilter.SelectedValue),
                        out parsedTypeId))
                    {
                        previousTypeId = parsedTypeId;
                    }
                }

                var types = _measurementController.LoadTypes();
                if (types.Count == 0)
                {
                    MessageBox.Show(
                        "Aucun type de mesure actif n'est configuré.",
                        "CabiNet",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                using (var form = new MeasurementEditorForm(
                    types, previousTypeId.HasValue ? previousTypeId.Value : 0))
                {
                    if (form.ShowDialog(FindForm()) != DialogResult.OK)
                        return;

                    _measurementController.Add(
                        _patientId,
                        form.SelectedMeasurementTypeId,
                        form.MeasurementValue,
                        form.RecordedAt,
                        form.Notes);
                }

                // Recharger les données sans perdre le type sélectionné.
                LoadRecord();
                _tabs.SelectedIndex = 2;

                if (previousTypeId.HasValue &&
                    _measurementTypeFilter != null &&
                    _measurementTypeFilter.Items.Count > 0)
                {
                    bool typeStillAvailable = types.Any(
                        x => x.MeasurementTypeId == previousTypeId.Value);

                    if (typeStillAvailable)
                        _measurementTypeFilter.SelectedValue = previousTypeId.Value;
                }

                // Mettre à jour ensemble le tableau et le graphique
                // pour le type conservé.
                RefreshMeasurementView();

                MessageBox.Show(
                    "La mesure médicale a été enregistrée.",
                    "CabiNet",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Impossible d'enregistrer la mesure.\n\n" + ex.Message,
                    "CabiNet",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        // =========================================================
        // TABLEAUX DES AUTRES ONGLETS
        // =========================================================

        private Control BuildGrid<T>(List<T> rows)
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoGenerateColumns = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                DataSource = rows
            };

            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = _navy;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersHeight = 38;
            grid.RowTemplate.Height = 36;

            return grid;
        }

        // =========================================================
        // UTILITAIRES
        // =========================================================

        private static string Safe(string value)
        {
            return String.IsNullOrWhiteSpace(value)
                ? "Non renseigné"
                : value;
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();

            this.Name = "PatientMedicalRecordControl";
            this.Load += new System.EventHandler(
                this.PatientMedicalRecordControl_Load);

            this.ResumeLayout(false);
        }

        private void PatientMedicalRecordControl_Load(object sender, EventArgs e)
        {
        }
    }
}
