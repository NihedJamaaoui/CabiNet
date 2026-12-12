
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

using CabiNet.Business.Services;
using CabiNet.Models;
using CabiNet.Presentation.Infrastructure;
using CabiNet.Presentation.Navigation;
using CabiNet.Presentation.Controls.Medical;

namespace CabiNet.Presentation.Forms
{
    public class RoleDashboardForm : Form
    {
        private readonly UserSession _session;
        private readonly string _workspaceTitle;

        private readonly FlowLayoutPanel _menu;
        private readonly Panel _sidebar;
        private readonly Label _menuLabel;
        private readonly Button _menuToggleButton;
        private readonly Button _logoutButton;
        private readonly ToolTip _menuToolTip;
        private readonly Panel _pageHost;
        private readonly Label _pageTitle;
        private readonly Label _pageDescription;
        private readonly Label _moduleCount;

        private readonly Dictionary<string, Button> _buttons =
            new Dictionary<string, Button>(
                StringComparer.OrdinalIgnoreCase);

        private readonly Color Navy = Color.FromArgb(24, 40, 66);
        private readonly Color Blue = Color.FromArgb(24, 139, 158);
        private readonly Color Background = Color.FromArgb(244, 247, 250);
        private readonly Color Muted = Color.FromArgb(100, 116, 139);

        private UserControl _currentControl;
        private bool _sidebarCollapsed;

        // Compteur de notifications non lues, rafraîchi périodiquement.
        private readonly Button _notificationsButton;
        private readonly Timer _notificationTimer;

        /// <summary>Session de l'utilisateur connecté (accessible aux espaces dérivés).</summary>
        protected UserSession Session
        {
            get { return _session; }
        }
        private const int SidebarExpandedWidth = 265;
        private const int SidebarCollapsedWidth = 78;

        public RoleDashboardForm(
            UserSession session,
            string workspaceTitle)
        {
            if (session == null)
                throw new ArgumentNullException("session");

            _session = session;
            _workspaceTitle = workspaceTitle;

            Text = "CabiNet - " + workspaceTitle;
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(1050, 680);
            BackColor = Background;
            Font = new Font("Segoe UI", 9F);

            // BARRE SUPERIEURE
            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 70,
                BackColor = Color.White,
                Padding = new Padding(18, 0, 24, 0)
            };

            _menuToggleButton = new Button
            {
                Text = "☰",
                Dock = DockStyle.Left,
                Width = 48,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Navy,
                Font = new Font("Segoe UI", 17F, FontStyle.Regular),
                Cursor = Cursors.Hand,
                TabStop = false
            };
            _menuToggleButton.FlatAppearance.BorderSize = 0;
            _menuToggleButton.FlatAppearance.MouseOverBackColor =
                Color.FromArgb(239, 245, 249);
            _menuToggleButton.Click += (sender, e) => ToggleSidebar();

            Label brand = new Label
            {
                Text = "CabiNet",
                Dock = DockStyle.Left,
                Width = 220,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI Semibold", 17F),
                ForeColor = Navy
            };

            Label user = new Label
            {
                Text = workspaceTitle + "  •  " + session.FullName,
                Dock = DockStyle.Right,
                Width = 430,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 10F),
                ForeColor = Blue
            };

            Button notificationsButton = new Button
            {
                Text = "Notifications",
                Visible = session.HasPermission("notifications.view"),
                Dock = DockStyle.Right,
                Width = 125,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Navy,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            notificationsButton.FlatAppearance.BorderSize = 0;
            notificationsButton.Click += (sender, e) =>
            {
                using (var form = new MedicalNotificationForm(_session))
                    form.ShowDialog(this);
                RefreshNotificationBadge();
            };
            _notificationsButton = notificationsButton;

            header.Controls.Add(notificationsButton);
            header.Controls.Add(user);
            header.Controls.Add(brand);
            header.Controls.Add(_menuToggleButton);

            // SIDEBAR
            _sidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = SidebarExpandedWidth,
                BackColor = Navy,
                Padding = new Padding(12, 14, 12, 12)
            };

            _menuLabel = new Label
            {
                Text = "MENU PRINCIPAL",
                Dock = DockStyle.Top,
                Height = 42,
                ForeColor = Color.FromArgb(180, 200, 220),
                Font = new Font("Segoe UI Semibold", 8.5F),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(7, 0, 0, 0)
            };

            _moduleCount = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 35,
                ForeColor = Color.FromArgb(180, 200, 220),
                TextAlign = ContentAlignment.MiddleLeft
            };

            _menu = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Navy
            };

            _logoutButton = new Button
            {
                Text = "Déconnexion",
                Dock = DockStyle.Bottom,
                Height = 42,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(36, 70, 101),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9F),
                Cursor = Cursors.Hand,
                TextAlign = ContentAlignment.MiddleCenter
            };

            _logoutButton.FlatAppearance.BorderSize = 0;
            _logoutButton.FlatAppearance.MouseOverBackColor =
                Color.FromArgb(48, 83, 114);
            _logoutButton.Click += Logout_Click;

            _sidebar.Controls.Add(_menu);
            _sidebar.Controls.Add(_moduleCount);
            _sidebar.Controls.Add(_menuLabel);
            _sidebar.Controls.Add(_logoutButton);

            // CONTENT
            Panel main = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20),
                BackColor = Background
            };

            Panel content = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(22)
            };

            _pageTitle = new Label
            {
                Dock = DockStyle.Top,
                Height = 45,
                Font = new Font("Segoe UI Semibold", 21F),
                ForeColor = Navy
            };

            _pageDescription = new Label
            {
                Dock = DockStyle.Top,
                Height = 38,
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Muted
            };

            _pageHost = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };

            content.Controls.Add(_pageHost);
            content.Controls.Add(_pageDescription);
            content.Controls.Add(_pageTitle);

            main.Controls.Add(content);

            Controls.Add(main);
            Controls.Add(_sidebar);
            Controls.Add(header);

            _menuToolTip = new ToolTip
            {
                AutoPopDelay = 5000,
                InitialDelay = 350,
                ReshowDelay = 100,
                ShowAlways = true
            };

            _menu.SizeChanged += (sender, e) =>
            {
                foreach (Button menuButton in _buttons.Values)
                    menuButton.Width = Math.Max(42, _menu.ClientSize.Width - 4);
            };

            LoadDynamicMenu();

            // Badge « Notifications (n) » mis à jour toutes les 30 secondes.
            _notificationTimer = new Timer { Interval = 30000 };
            _notificationTimer.Tick += (sender, e) => RefreshNotificationBadge();
            if (session.HasPermission("notifications.view"))
            {
                RefreshNotificationBadge();
                _notificationTimer.Start();
            }
        }

        /// <summary>Met à jour le libellé du bouton Notifications avec le nombre de non lues.</summary>
        protected void RefreshNotificationBadge()
        {
            if (_notificationsButton == null || !_notificationsButton.Visible)
                return;

            try
            {
                int unread = new MedicalNotificationService().CountUnread(_session.UserId);
                _notificationsButton.Text = unread > 0
                    ? "Notifications (" + unread + ")"
                    : "Notifications";
                _notificationsButton.Width = unread > 0 ? 150 : 125;
                _notificationsButton.ForeColor = unread > 0
                    ? Color.FromArgb(200, 40, 50)
                    : Navy;
            }
            catch
            {
                // Un échec ponctuel (réseau / SQL) ne doit pas bloquer l'interface.
            }
        }

        /// <summary>
        /// Ouvre un module à partir de son code de permission, avec un paramètre
        /// optionnel transmis à l'écran (ex. identifiant patient).
        /// </summary>
        public void OpenModuleByPermission(string permissionCode, object parameter)
        {
            RegisteredModule module = ModuleRegistry.GetAuthorizedModules(_session)
                .FirstOrDefault(m => string.Equals(
                    m.PermissionCode, permissionCode, StringComparison.OrdinalIgnoreCase));

            if (module == null)
            {
                MessageBox.Show(
                    "Vous ne possédez pas la permission nécessaire pour ouvrir cet écran.",
                    "Accès refusé",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            OpenModule(module);

            var parameterized = _currentControl as IParameterizedModule;
            if (parameter != null && parameterized != null)
                parameterized.ApplyParameter(parameter);
        }

        // ==========================================
        // MENU DYNAMIQUE
        // ==========================================

        private void LoadDynamicMenu()
        {
            _menu.Controls.Clear();
            _buttons.Clear();

            List<RegisteredModule> modules =
                ModuleRegistry.GetAuthorizedModules(_session);

            _moduleCount.Text =
                modules.Count + " module(s) accessible(s)";

            foreach (RegisteredModule module in modules)
            {
                Button button = new Button
                {
                    Text = _sidebarCollapsed
                        ? GetModuleIcon(module.Title)
                        : "   " + module.Title,
                    Tag = module,
                    Width = _menu.ClientSize.Width - 4,
                    Height = 46,
                    Margin = new Padding(0, 4, 0, 4),
                    TextAlign = _sidebarCollapsed
                        ? ContentAlignment.MiddleCenter
                        : ContentAlignment.MiddleLeft,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Navy,
                    ForeColor = Color.White,
                    Font = _sidebarCollapsed
                        ? new Font("Segoe UI Symbol", 15F)
                        : new Font("Segoe UI", 9.5F),
                    Cursor = Cursors.Hand
                };

                button.FlatAppearance.BorderSize = 0;
                button.FlatAppearance.MouseOverBackColor =
                    Color.FromArgb(36, 70, 101);

                button.Click += ModuleButton_Click;
                _menuToolTip.SetToolTip(button, module.Title);

                _buttons[module.PermissionCode] = button;
                _menu.Controls.Add(button);
            }

            if (modules.Count == 0)
            {
                ShowEmptyPage();
                return;
            }

            OpenModule(modules[0]);
        }

        // ==========================================
        // MENU LATERAL : OUVERTURE / FERMETURE
        // ==========================================

        private void ToggleSidebar()
        {
            _sidebarCollapsed = !_sidebarCollapsed;

            _sidebar.Width = _sidebarCollapsed
                ? SidebarCollapsedWidth
                : SidebarExpandedWidth;

            _sidebar.Padding = _sidebarCollapsed
                ? new Padding(9, 14, 9, 12)
                : new Padding(14, 16, 14, 12);

            _menuLabel.Visible = !_sidebarCollapsed;
            _moduleCount.Visible = !_sidebarCollapsed;

            _menuToggleButton.Text = "☰";
            _logoutButton.Text = _sidebarCollapsed ? "↪" : "Déconnexion";
            _logoutButton.Font = _sidebarCollapsed
                ? new Font("Segoe UI Symbol", 15F)
                : new Font("Segoe UI", 9F);
            _menuToolTip.SetToolTip(
                _logoutButton,
                _sidebarCollapsed ? "Déconnexion" : String.Empty);

            foreach (KeyValuePair<string, Button> item in _buttons)
            {
                RegisteredModule module = item.Value.Tag as RegisteredModule;
                if (module == null)
                    continue;

                item.Value.Width = _menu.ClientSize.Width - 4;
                item.Value.Text = _sidebarCollapsed
                    ? GetModuleIcon(module.Title)
                    : "   " + module.Title;
                item.Value.TextAlign = _sidebarCollapsed
                    ? ContentAlignment.MiddleCenter
                    : ContentAlignment.MiddleLeft;
                item.Value.Font = _sidebarCollapsed
                    ? new Font("Segoe UI Symbol", 15F)
                    : new Font("Segoe UI", 9.5F);
                _menuToolTip.SetToolTip(item.Value, module.Title);
            }

            _sidebar.PerformLayout();
            _menu.PerformLayout();
        }

        private string GetModuleIcon(string title)
        {
            if (String.IsNullOrWhiteSpace(title))
                return "•";

            string value = title.Trim().ToLowerInvariant();

            if (value.Contains("accueil"))
                return "⌂";

            if (value.Contains("disponibilit") ||
                value.Contains("horaire"))
                return "◷";

            if (value.Contains("suivi"))
                return "♡";

            if (value.Contains("consult"))
                return "▤";

            if (value.Contains("planning") ||
                value.Contains("rendez") ||
                value.Contains("agenda"))
                return "▦";

            if (value.Contains("patient") ||
                value.Contains("dossier"))
                return "♙";

            if (value.Contains("mesure") ||
                value.Contains("statistique") ||
                value.Contains("graphique"))
                return "⌁";

            if (value.Contains("prescription") ||
                value.Contains("ordonnance"))
                return "▧";

            if (value.Contains("alerte"))
                return "⚑";

            if (value.Contains("observation"))
                return "☷";

            if (value.Contains("utilisateur"))
                return "♙";

            return "◈";
        }

        private void ModuleButton_Click(object sender, EventArgs e)
        {
            Button button = sender as Button;

            if (button == null)
                return;

            RegisteredModule module =
                button.Tag as RegisteredModule;

            if (module != null)
                OpenModule(module);
        }

        // ==========================================
        // OUVERTURE DES MODULES
        // ==========================================

        private void OpenModule(RegisteredModule module)
        {
            if (!_session.HasPermission(module.PermissionCode))
            {
                MessageBox.Show(
                    "Vous ne possédez pas la permission nécessaire.",
                    "Accès refusé",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            try
            {
                UserControl control =
                    ModuleRegistry.CreateControl(module, _session);

                // RACCORDEMENT DU MODULE RENDEZ-VOUS
                AppointmentsControl appointmentsControl =
                    control as AppointmentsControl;

                if (appointmentsControl != null)
                {
                    // Ouvrir le dossier médical
                    appointmentsControl.OpenPatientRecordRequested +=
                        AppointmentsControl_OpenPatientRecordRequested;

                    // Ouvrir le dossier et démarrer une consultation
                    appointmentsControl.AddConsultationRequested +=
                        AppointmentsControl_AddConsultationRequested;
                }

                // RACCORDEMENT DES ÉCRANS QUI DEMANDENT UNE NAVIGATION
                var navigating = control as INavigatingModule;
                if (navigating != null)
                {
                    navigating.NavigationRequested += (sender, args) =>
                        BeginInvoke(new Action(() =>
                            OpenModuleByPermission(args.PermissionCode, args.Parameter)));
                }

                // Remplacer l'ancien écran
                if (_currentControl != null)
                {
                    _pageHost.Controls.Remove(_currentControl);
                    _currentControl.Dispose();
                    _currentControl = null;
                }

                _currentControl = control;
                _currentControl.Dock = DockStyle.Fill;

                _pageHost.Controls.Clear();
                _pageHost.Controls.Add(_currentControl);

                _pageTitle.Text = module.Title;
                _pageDescription.Text = module.Description;

                foreach (Button button in _buttons.Values)
                    button.BackColor = Navy;

                if (_buttons.ContainsKey(module.PermissionCode))
                    _buttons[module.PermissionCode].BackColor = Blue;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Impossible d'ouvrir le module " + module.Title +
                    Environment.NewLine + Environment.NewLine +
                    ex.Message,
                    "CabiNet",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        // ==========================================
        // EVENEMENT : OUVRIR LE DOSSIER PATIENT
        // ==========================================

        private void AppointmentsControl_OpenPatientRecordRequested(
            object sender,
            AppointmentSelectedEventArgs args)
        {
            if (args == null || args.Appointment == null)
                return;

            if (!args.Appointment.PatientId.HasValue)
            {
                MessageBox.Show(
                    "Ce rendez-vous n'est associé à aucun patient.",
                    "Dossier patient",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                return;
            }

            OpenPatientRecord(args.Appointment.PatientId.Value);
        }

        // ==========================================
        // EVENEMENT : AJOUTER UNE CONSULTATION
        // ==========================================

        private void AppointmentsControl_AddConsultationRequested(
            object sender,
            AppointmentSelectedEventArgs args)
        {
            if (args == null || args.Appointment == null)
                return;

            if (!args.Appointment.PatientId.HasValue)
            {
                MessageBox.Show(
                    "Ce rendez-vous n'est associé à aucun patient.",
                    "Consultation",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            // Vérifier les permissions avant de lancer le parcours.
            if (!_session.HasPermission("patients.view") ||
                !_session.HasPermission("consultations.create"))
            {
                MessageBox.Show(
                    "Vous ne possédez pas les permissions nécessaires " +
                    "pour ouvrir le dossier et créer une consultation.",
                    "Accès refusé",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            // Ouvrir le dossier puis démarrer la consultation
            // liée au rendez-vous sélectionné.
            OpenPatientRecord(
                args.Appointment.PatientId.Value,
                args.Appointment.AppointmentId);
        }

        // ==========================================
        // OUVRIR LE DOSSIER MEDICAL DU PATIENT
        // ==========================================

        private void OpenPatientRecord(
            int patientId,
            int? appointmentId = null)
        {
            if (!_session.HasPermission("patients.view"))
            {
                MessageBox.Show(
                    "Vous n'avez pas l'autorisation de consulter les dossiers patients.",
                    "Accès refusé",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            try
            {
                PatientMedicalRecordControl control =
                    new PatientMedicalRecordControl(_session, patientId);

                // Libérer l'ancien écran
                if (_currentControl != null)
                {
                    _pageHost.Controls.Remove(_currentControl);
                    _currentControl.Dispose();
                    _currentControl = null;
                }

                // Afficher le dossier patient
                _currentControl = control;
                _currentControl.Dock = DockStyle.Fill;

                _pageHost.Controls.Clear();
                _pageHost.Controls.Add(_currentControl);

                _pageTitle.Text = "Dossier médical";
                _pageDescription.Text =
                    "Consultation du dossier médical complet du patient.";

                // Retirer la sélection visuelle du menu
                foreach (Button button in _buttons.Values)
                    button.BackColor = Navy;

                // Si l'ouverture vient d'un rendez-vous,
                // démarrer automatiquement la consultation.
                if (appointmentId.HasValue)
                {
                    control.BeginConsultation(appointmentId.Value);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Impossible d'ouvrir le dossier patient :" +
                    Environment.NewLine + Environment.NewLine +
                    ex.Message,
                    "Erreur",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        // ==========================================
        // PAGE VIDE
        // ==========================================

        private void ShowEmptyPage()
        {
            _pageTitle.Text = "Aucun module disponible";

            _pageDescription.Text =
                "Aucun écran enregistré ne correspond aux permissions de votre rôle.";

            Label message = new Label
            {
                Dock = DockStyle.Fill,
                Text = "Contactez l'administrateur pour obtenir les accès nécessaires.",
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Muted,
                Font = new Font("Segoe UI", 11F)
            };

            _pageHost.Controls.Clear();
            _pageHost.Controls.Add(message);
        }

        // ==========================================
        // DECONNEXION
        // ==========================================

        private void Logout_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show(
                "Voulez-vous vraiment vous déconnecter ?",
                "Déconnexion",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) == DialogResult.Yes)
            {
                Close();
            }
        }

        // ==========================================
        // FERMETURE
        // ==========================================

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (_currentControl != null)
            {
                _currentControl.Dispose();
                _currentControl = null;
            }

            if (_menuToolTip != null)
                _menuToolTip.Dispose();

            if (_notificationTimer != null)
            {
                _notificationTimer.Stop();
                _notificationTimer.Dispose();
            }

            base.OnFormClosed(e);
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            // 
            // RoleDashboardForm
            // 
            this.ClientSize = new System.Drawing.Size(282, 253);
            this.Name = "RoleDashboardForm";
            this.Load += new System.EventHandler(this.RoleDashboardForm_Load);
            this.ResumeLayout(false);

        }

        private void RoleDashboardForm_Load(object sender, EventArgs e)
        {

        }
    }
}
