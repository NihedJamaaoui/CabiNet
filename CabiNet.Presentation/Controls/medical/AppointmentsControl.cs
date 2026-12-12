using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using CabiNet.Models;
using CabiNet.Models.Entities;
using CabiNet.Presentation.Controllers;
using CabiNet.Presentation.Infrastructure;

namespace CabiNet.Presentation.Controls.Medical
{
    [ModulePage(
        "appointments.view",
        "Planning médical",
        "Planning journalier et accès aux dossiers patients.")]
    public class AppointmentsControl : UserControl
    {
        private readonly UserSession _session;
        private readonly AppointmentController _controller;

        private DateTimePicker _day;
        private TextBox _search;
        private ComboBox _status;
        private DataGridView _grid;
        private Label _count;
        private Button _openRecord;
        private Button _addConsultation;
        private Timer _openRecordPulseTimer;
        private int _openRecordPulseStep;
        private bool _pulseUsesAccent;

        private readonly Color _navy = Color.FromArgb(25, 52, 82);
        private readonly Color _teal = Color.FromArgb(25, 132, 153);
        private readonly Color _background = Color.White;

        // Ces événements seront raccordés aux écrans des parties 2 et 3.
        public event EventHandler<AppointmentSelectedEventArgs> OpenPatientRecordRequested;
        public event EventHandler<AppointmentSelectedEventArgs> AddConsultationRequested;

        public AppointmentsControl(UserSession session)
        {
            if (session == null)
                throw new ArgumentNullException("session");

            if (session.UserId <= 0)
                throw new ArgumentException("Session médecin invalide.");

            _session = session;
            _controller = new AppointmentController(_session.UserId);

            BuildUi();

            Load += AppointmentsControl_Load;
        }

        private void BuildUi()
        {
            Dock = DockStyle.Fill;
            BackColor = _background;
            Font = new Font("Segoe UI", 9F);

            // Le titre principal « Planning médical » est déjà affiché
            // par le tableau de bord. On ne crée donc pas un deuxième titre.
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(0, 2, 0, 0),
                Margin = new Padding(0),
                ColumnCount = 1,
                RowCount = 3,
                BackColor = _background
            };

            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // FILTRES
            var filters = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = false,
                AutoScroll = true,
                BackColor = _background,
                Padding = new Padding(4, 5, 4, 0),
                Margin = new Padding(0)
            };

            _day = new DateTimePicker
            {
                Width = 158,
                Height = 32,
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "dddd dd MMMM yyyy",
                Value = DateTime.Today,
                Font = new Font("Segoe UI", 9F)
            };

            _search = new TextBox
            {
                Width = 190,
                Height = 32,
                Font = new Font("Segoe UI", 9F),
                BorderStyle = BorderStyle.FixedSingle
            };

            _status = new ComboBox
            {
                Width = 128,
                Height = 32,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9F)
            };

            _status.Items.AddRange(new object[]
            {
                "Tous",
                "Scheduled",
                "Confirmed",
                "Completed",
                "Cancelled",
                "NoShow"
            });
            _status.SelectedIndex = 0;

            var refresh = MakeButton("↻  Actualiser", false, 112);

            filters.Controls.AddRange(new Control[]
            {
                MakeLabel("Date"),
                _day,
                MakeLabel("Recherche"),
                _search,
                MakeLabel("Statut"),
                _status,
                refresh
            });

            // ACTIONS + COMPTEUR
            var actions = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = _background,
                Margin = new Padding(0)
            };

            _count = new Label
            {
                Text = "0 rendez-vous",
                AutoSize = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = _teal,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Top = 12
            };

            _openRecord = MakeButton("Ouvrir le dossier patient", true, 205);
            _openRecord.Location = new Point(0, 4);

            _addConsultation = MakeButton("Ajouter une consultation", false, 205);
            _addConsultation.Location = new Point(214, 4);

            actions.Controls.Add(_openRecord);
            actions.Controls.Add(_addConsultation);
            actions.Controls.Add(_count);

            actions.Resize += delegate
            {
                _count.Left = actions.ClientSize.Width - _count.Width - 8;
            };

            // TABLEAU
            _grid = new DataGridView
            {
                Dock = DockStyle.Top,
                Margin = new Padding(0),
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoGenerateColumns = false,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                EnableHeadersVisualStyles = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            _grid.ColumnHeadersDefaultCellStyle.BackColor = _navy;
            _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            _grid.ColumnHeadersDefaultCellStyle.Font =
                new Font("Segoe UI Semibold", 9F);
            _grid.ColumnHeadersHeight = 38;
            _grid.RowTemplate.Height = 36;
            _grid.Height = 41;
            _grid.Margin = new Padding(0);
            _grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 0, 0);
            _grid.DefaultCellStyle.Padding = new Padding(6, 0, 0, 0);
            _grid.GridColor = Color.FromArgb(225, 232, 239);
            _grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            _grid.DefaultCellStyle.Font = new Font("Segoe UI", 9F);
            _grid.DefaultCellStyle.SelectionBackColor =
                Color.FromArgb(220, 239, 244);
            _grid.DefaultCellStyle.SelectionForeColor = _navy;

            AddColumn("Heure", "AppointmentDate", "HH:mm", 70);
            AddColumn("Patient", "PatientNameSnapshot", null, 160);
            AddColumn("Téléphone", "PatientPhoneSnapshot", null, 100);
            AddColumn("Durée (min)", "DurationMinutes", null, 75);
            AddColumn("Motif", "Reason", null, 150);
            AddColumn("Statut", "Status", null, 90);

            root.Controls.Add(filters, 0, 0);
            root.Controls.Add(actions, 0, 1);
            root.Controls.Add(_grid, 0, 2);

            Controls.Add(root);

            // EVENEMENTS
            _day.ValueChanged += delegate { LoadAppointments(); };
            _search.TextChanged += delegate { LoadAppointments(); };
            _status.SelectedIndexChanged += delegate { LoadAppointments(); };
            refresh.Click += delegate { LoadAppointments(); };

            _grid.SelectionChanged += delegate { UpdateActions(); };
            _grid.CellClick += delegate { UpdateActions(); PulseOpenRecordButton(); };
            _grid.CellDoubleClick += delegate { OpenRecord(); };

            _openRecord.Click += delegate { OpenRecord(); };
            _addConsultation.Click += delegate { AddConsultation(); };

            UpdateActions();
        }

        private void AppointmentsControl_Load(object sender, EventArgs e)
        {
            LoadAppointments();
        }

        private void LoadAppointments()
        {
            if (_controller == null || _grid == null)
                return;

            try
            {
                string selectedStatus = _status.SelectedItem == null
                    ? "Tous"
                    : _status.SelectedItem.ToString();

                var rows = _controller.GetForDay(
                    _day.Value.Date,
                    selectedStatus,
                    _search.Text == null ? "" : _search.Text.Trim());

                var orderedRows = rows
                    .OrderBy(x => x.AppointmentDate)
                    .ToList();

                _grid.DataSource = null;
                _grid.DataSource = orderedRows;

                // Le tableau s'adapte au nombre de rendez-vous :
                // il ne réserve plus toute la hauteur de la fenêtre
                // lorsqu'il ne contient que quelques lignes.
                const int headerHeight = 38;
                const int rowHeight = 36;
                const int maximumGridHeight = 326;
                int visibleRows = Math.Min(orderedRows.Count, 8);
                _grid.Height = Math.Max(
                    headerHeight + 2,
                    Math.Min(maximumGridHeight,
                        headerHeight + (visibleRows * rowHeight) + 2));

                _count.Text = orderedRows.Count == 1
                    ? "1 rendez-vous"
                    : orderedRows.Count + " rendez-vous";

                UpdateActions();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Impossible de charger le planning.\n\n" + ex.Message,
                    "CabiNet",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private Appointment SelectedAppointment
        {
            get
            {
                if (_grid == null || _grid.CurrentRow == null)
                    return null;

                return _grid.CurrentRow.DataBoundItem as Appointment;
            }
        }

        private void OpenRecord()
        {
            Appointment appointment = SelectedAppointment;

            if (appointment == null)
            {
                MessageBox.Show(
                    "Sélectionnez d'abord un rendez-vous.",
                    "Dossier patient",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            if (!appointment.PatientId.HasValue)
            {
                MessageBox.Show(
                    "Ce rendez-vous n'est pas associé à un dossier patient. " +
                    "La secrétaire doit sélectionner ou créer le dossier du patient.",
                    "Dossier patient",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            if (!_session.HasPermission("patients.view"))
            {
                MessageBox.Show(
                    "Vous ne disposez pas de la permission patients.view.",
                    "Accès refusé",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            var handler = OpenPatientRecordRequested;

            if (handler == null)
            {
                MessageBox.Show(
                    "Le dossier patient n'est pas encore raccordé au planning. " +
                    "L'écran PatientMedicalRecordControl doit être ajouté et connecté " +
                    "dans la partie Dossier médical.",
                    "Dossier patient",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            handler(this, new AppointmentSelectedEventArgs(appointment));
        }

        private void AddConsultation()
        {
            Appointment appointment = SelectedAppointment;

            if (appointment == null)
            {
                MessageBox.Show(
                    "Sélectionnez d'abord un rendez-vous.",
                    "Consultation",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            if (!appointment.PatientId.HasValue)
            {
                MessageBox.Show(
                    "Ce rendez-vous n'est pas encore associé à un dossier patient.",
                    "Consultation",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            if (appointment.Status == "Cancelled" ||
                appointment.Status == "NoShow")
            {
                MessageBox.Show(
                    "Impossible de créer une consultation pour un rendez-vous annulé ou marqué absent.",
                    "Consultation",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            if (!_session.HasPermission("consultations.view"))
            {
                MessageBox.Show(
                    "Vous ne disposez pas de la permission consultations.view.",
                    "Accès refusé",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            var handler = AddConsultationRequested;

            if (handler == null)
            {
                MessageBox.Show(
                    "Le formulaire de consultation n'est pas encore raccordé au planning. " +
                    "Il sera connecté à ConsultationService.StartFromAppointment() " +
                    "dans la partie Consultation.",
                    "Consultation",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            handler(this, new AppointmentSelectedEventArgs(appointment));
        }

        private void UpdateActions()
        {
            if (_openRecord == null || _addConsultation == null)
                return;

            Appointment appointment = SelectedAppointment;
            bool hasPatient = appointment != null &&
                              appointment.PatientId.HasValue;

            _openRecord.Enabled =
                hasPatient && _session.HasPermission("patients.view");
            _openRecord.BackColor = _openRecord.Enabled
                ? _teal
                : Color.FromArgb(205, 216, 225);
            _openRecord.ForeColor = _openRecord.Enabled
                ? Color.White
                : Color.FromArgb(100, 116, 139);

            _addConsultation.Enabled =
                hasPatient &&
                _session.HasPermission("consultations.view") &&
                appointment.Status != "Cancelled" &&
                appointment.Status != "NoShow";
        }

        // Mise en évidence discrète du bouton après le clic sur un patient.
        // Le bleu alterne brièvement avec un bleu plus clair, puis revient au thème.
        private void PulseOpenRecordButton()
        {
            if (_openRecord == null || !_openRecord.Enabled)
                return;

            if (_openRecordPulseTimer == null)
            {
                _openRecordPulseTimer = new Timer();
                _openRecordPulseTimer.Interval = 150;
                _openRecordPulseTimer.Tick += delegate
                {
                    _pulseUsesAccent = !_pulseUsesAccent;
                    _openRecord.BackColor = _pulseUsesAccent
                        ? Color.FromArgb(35, 105, 174)
                        : Color.FromArgb(25, 132, 153);

                    _openRecordPulseStep++;
                    if (_openRecordPulseStep >= 6)
                    {
                        _openRecordPulseTimer.Stop();
                        _openRecordPulseStep = 0;
                        _pulseUsesAccent = false;
                        _openRecord.BackColor = _teal;
                    }
                };
            }

            _openRecordPulseTimer.Stop();
            _openRecordPulseStep = 0;
            _pulseUsesAccent = false;
            _openRecord.BackColor = Color.FromArgb(35, 105, 174);
            _openRecordPulseTimer.Start();
        }

        private void AddColumn(
            string header,
            string property,
            string format,
            int minWidth)
        {
            var column = new DataGridViewTextBoxColumn
            {
                HeaderText = header,
                DataPropertyName = property,
                MinimumWidth = minWidth,
                FillWeight = minWidth
            };

            if (!String.IsNullOrEmpty(format))
                column.DefaultCellStyle.Format = format;

            _grid.Columns.Add(column);
        }

        private static Label MakeLabel(string text)
        {
            int labelWidth;

            switch (text)
            {
                case "Date":
                    labelWidth = 38;
                    break;

                case "Recherche":
                    labelWidth = 66;
                    break;

                case "Statut":
                    labelWidth = 48;
                    break;

                default:
                    labelWidth = 48;
                    break;
            }

            return new Label
            {
                Text = text,
                Width = labelWidth,
                Height = 34,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                ForeColor = Color.FromArgb(71, 85, 105),
                Margin = new Padding(0, 0, 6, 0)
            };
        }

        private Button MakeButton(string text, bool primary, int width)
        {
            var button = new Button
            {
                Text = text,
                Width = width,
                Height = 34,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                BackColor = primary ? _teal : Color.White,
                ForeColor = primary ? Color.White : _navy,
                Font = new Font("Segoe UI Semibold", 8.5F),
                Margin = new Padding(0, 0, 9, 0)
            };

            button.FlatAppearance.BorderColor = primary
                ? _teal
                : Color.FromArgb(210, 220, 230);
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.MouseOverBackColor = primary
                ? Color.FromArgb(21, 112, 139)
                : Color.FromArgb(239, 246, 250);
            button.FlatAppearance.MouseDownBackColor = Color.FromArgb(20, 93, 130);

            // Coins arrondis identiques au style du module Prescriptions.
            ApplyRoundedCorners(button, 8);
            button.Resize += delegate { ApplyRoundedCorners(button, 8); };

            return button;
        }

        private static void ApplyRoundedCorners(Button button, int radius)
        {
            if (button == null || button.Width <= 0 || button.Height <= 0)
                return;

            int diameter = Math.Max(2, radius * 2);
            int width = button.Width - 1;
            int height = button.Height - 1;

            using (var path = new GraphicsPath())
            {
                path.StartFigure();
                path.AddArc(0, 0, diameter, diameter, 180, 90);
                path.AddArc(width - diameter, 0, diameter, diameter, 270, 90);
                path.AddArc(width - diameter, height - diameter, diameter, diameter, 0, 90);
                path.AddArc(0, height - diameter, diameter, diameter, 90, 90);
                path.CloseFigure();

                Region oldRegion = button.Region;
                button.Region = new Region(path);
                if (oldRegion != null)
                    oldRegion.Dispose();
            }
        }
    }

    public class AppointmentSelectedEventArgs : EventArgs
    {
        public Appointment Appointment { get; private set; }

        public AppointmentSelectedEventArgs(Appointment appointment)
        {
            if (appointment == null)
                throw new ArgumentNullException("appointment");

            Appointment = appointment;
        }
    }
}
