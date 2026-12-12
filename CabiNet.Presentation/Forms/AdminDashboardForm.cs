using System;
using System.Drawing;
using System.Windows.Forms;
using CabiNet.Models;
using CabiNet.Presentation.Controls.Admin;
using CabiNet.Presentation.UserControls;

namespace CabiNet.Presentation.Forms
{
    public partial class AdminDashboardForm : Form
    {
        private readonly UserSession _session;

        private readonly Color navyBlue = Color.FromArgb(24, 40, 66);
        private readonly Color medicalBlue = Color.FromArgb(24, 139, 158);
        private readonly Color backgroundColor = Color.FromArgb(244, 247, 250);
        private readonly Color mutedColor = Color.FromArgb(100, 116, 139);
        private readonly Color whiteColor = Color.White;
        private readonly Color activeMenuColor = Color.FromArgb(36, 70, 101);

        private Panel sidebar;
        private Panel header;
        private Panel contentPanel;
        private FlowLayoutPanel menuPanel;

        private Label pageTitle;
        private Label menuTitle;
        private Label brandLabel;
        private Label adminLabel;

        private Button menuToggleButton;
        private Button dashboardButton;
        private Button usersButton;
        private Button btnPermissions;
        private Button logoutButton;
        private Button selectedButton;

        private ToolTip menuToolTip;
        private bool sidebarCollapsed;

        private const int SidebarExpandedWidth = 255;
        private const int SidebarCollapsedWidth = 78;

        public AdminDashboardForm(UserSession session)
        {
            if (session == null)
                throw new ArgumentNullException(nameof(session));

            if (session.UserId <= 0)
                throw new ArgumentException(
                    "L'identifiant de l'administrateur est invalide.");

            _session = session;
            InitializeDashboard();
        }

        private void InitializeDashboard()
        {
            Text = "CabiNet - Administration";
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(1050, 680);
            BackColor = backgroundColor;
            Font = new Font("Segoe UI", 9F);

            menuToolTip = new ToolTip
            {
                AutoPopDelay = 5000,
                InitialDelay = 350,
                ReshowDelay = 100,
                ShowAlways = true
            };

            BuildContent();
            BuildSidebar();
            BuildHeader();

            // Ordre d'ajout : contenu, menu latéral, puis barre supérieure.
            Controls.Add(contentPanel);
            Controls.Add(sidebar);
            Controls.Add(header);

            NavigateTo("Dashboard", dashboardButton);
            UpdateSidebarLayout();
        }

        // =====================================================
        // BARRE LATERALE
        // =====================================================

        private void BuildSidebar()
        {
            sidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = SidebarExpandedWidth,
                BackColor = navyBlue,
                Padding = new Padding(12, 14, 12, 12)
            };

            menuTitle = new Label
            {
                Text = "MENU PRINCIPAL",
                Dock = DockStyle.Top,
                Height = 42,
                ForeColor = Color.FromArgb(180, 200, 220),
                Font = new Font("Segoe UI Semibold", 8.5F),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(7, 0, 0, 0)
            };

            menuPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = navyBlue,
                Margin = Padding.Empty
            };

            dashboardButton = CreateNavigationButton("▦", "Dashboard");
            usersButton = CreateNavigationButton("♙", "Utilisateurs");
            btnPermissions = CreateNavigationButton("⚿", "Permissions");

            menuPanel.Controls.Add(dashboardButton);
            menuPanel.Controls.Add(usersButton);
            menuPanel.Controls.Add(btnPermissions);

            dashboardButton.Click += (sender, e) =>
                NavigateTo("Dashboard", dashboardButton);

            usersButton.Click += (sender, e) =>
                NavigateTo("Utilisateurs", usersButton);

            btnPermissions.Click += (sender, e) =>
                NavigateTo("Permissions", btnPermissions);

            logoutButton = new Button
            {
                Text = "↪   Déconnexion",
                Dock = DockStyle.Bottom,
                Height = 44,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(36, 70, 101),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5F),
                Cursor = Cursors.Hand,
                TextAlign = ContentAlignment.MiddleCenter
            };

            logoutButton.FlatAppearance.BorderSize = 0;
            logoutButton.FlatAppearance.MouseOverBackColor =
                Color.FromArgb(48, 83, 114);
            logoutButton.Click += LogoutButton_Click;

            sidebar.Controls.Add(menuPanel);
            sidebar.Controls.Add(menuTitle);
            sidebar.Controls.Add(logoutButton);

            sidebar.SizeChanged += (sender, e) => UpdateSidebarLayout();
        }

        private Button CreateNavigationButton(string icon, string title)
        {
            Button button = new Button
            {
                Text = icon + "   " + title,
                Tag = new MenuEntry { Icon = icon, Title = title },
                Width = SidebarExpandedWidth - 30,
                Height = 48,
                Margin = new Padding(0, 4, 0, 4),
                Padding = new Padding(12, 0, 6, 0),
                TextAlign = ContentAlignment.MiddleLeft,
                FlatStyle = FlatStyle.Flat,
                BackColor = navyBlue,
                ForeColor = Color.FromArgb(220, 230, 240),
                Font = new Font("Segoe UI", 10F),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };

            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = activeMenuColor;

            button.MouseEnter += (sender, e) =>
            {
                if (button != selectedButton)
                    button.BackColor = activeMenuColor;
            };

            button.MouseLeave += (sender, e) =>
            {
                if (button != selectedButton)
                    button.BackColor = navyBlue;
            };

            menuToolTip.SetToolTip(button, title);
            return button;
        }

        // =====================================================
        // OUVERTURE / FERMETURE DU MENU
        // =====================================================

        private void ToggleSidebar()
        {
            sidebarCollapsed = !sidebarCollapsed;
            UpdateSidebarLayout();
        }

        private void UpdateSidebarLayout()
        {
            if (sidebar == null)
                return;

            sidebar.Width = sidebarCollapsed
                ? SidebarCollapsedWidth
                : SidebarExpandedWidth;

            sidebar.Padding = sidebarCollapsed
                ? new Padding(9, 14, 9, 12)
                : new Padding(12, 14, 12, 12);

            if (menuTitle != null)
                menuTitle.Visible = !sidebarCollapsed;

            UpdateMenuButton(dashboardButton);
            UpdateMenuButton(usersButton);
            UpdateMenuButton(btnPermissions);

            if (logoutButton != null)
            {
                logoutButton.Text = sidebarCollapsed ? "↪" : "↪   Déconnexion";
                logoutButton.Font = sidebarCollapsed
                    ? new Font("Segoe UI Symbol", 16F)
                    : new Font("Segoe UI", 9.5F);
                logoutButton.TextAlign = ContentAlignment.MiddleCenter;
                menuToolTip.SetToolTip(
                    logoutButton,
                    sidebarCollapsed ? "Déconnexion" : String.Empty);
            }

            if (menuToggleButton != null)
                menuToggleButton.Text = "☰";

            sidebar.PerformLayout();
            if (menuPanel != null)
                menuPanel.PerformLayout();
        }

        private void UpdateMenuButton(Button button)
        {
            if (button == null)
                return;

            MenuEntry entry = button.Tag as MenuEntry;
            if (entry == null)
                return;

            button.Width = menuPanel.ClientSize.Width - 4;
            button.Text = sidebarCollapsed
                ? entry.Icon
                : entry.Icon + "   " + entry.Title;

            button.TextAlign = sidebarCollapsed
                ? ContentAlignment.MiddleCenter
                : ContentAlignment.MiddleLeft;

            button.Padding = sidebarCollapsed
                ? new Padding(0)
                : new Padding(12, 0, 6, 0);

            button.Font = sidebarCollapsed
                ? new Font("Segoe UI Symbol", 17F)
                : new Font("Segoe UI", 10F);

            menuToolTip.SetToolTip(button, entry.Title);
        }

        private class MenuEntry
        {
            public string Icon { get; set; }
            public string Title { get; set; }
        }

        // =====================================================
        // BARRE SUPERIEURE
        // =====================================================

        private void BuildHeader()
        {
            header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 70,
                BackColor = whiteColor,
                Padding = new Padding(18, 0, 24, 0)
            };

            menuToggleButton = new Button
            {
                Text = "☰",
                Dock = DockStyle.Left,
                Width = 48,
                FlatStyle = FlatStyle.Flat,
                BackColor = whiteColor,
                ForeColor = navyBlue,
                Font = new Font("Segoe UI", 17F),
                Cursor = Cursors.Hand,
                TabStop = false
            };

            menuToggleButton.FlatAppearance.BorderSize = 0;
            menuToggleButton.FlatAppearance.MouseOverBackColor =
                Color.FromArgb(239, 245, 249);
            menuToggleButton.Click += (sender, e) => ToggleSidebar();

            brandLabel = new Label
            {
                Text = "CabiNet",
                Dock = DockStyle.Left,
                Width = 220,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI Semibold", 17F),
                ForeColor = navyBlue
            };

            pageTitle = new Label
            {
                Text = "Dashboard",
                Dock = DockStyle.Left,
                Width = 260,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI Semibold", 12F),
                ForeColor = navyBlue
            };

            adminLabel = new Label
            {
                Text = "Espace Administrateur  •  " + _session.FullName,
                Dock = DockStyle.Right,
                Width = 390,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 10F),
                ForeColor = medicalBlue
            };

            header.Controls.Add(adminLabel);
            header.Controls.Add(pageTitle);
            header.Controls.Add(brandLabel);
            header.Controls.Add(menuToggleButton);
        }

        // =====================================================
        // ZONE CENTRALE
        // =====================================================

        private void BuildContent()
        {
            contentPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = backgroundColor,
                Padding = new Padding(30)
            };
        }

        // =====================================================
        // NAVIGATION
        // =====================================================

        private void NavigateTo(string page, Button button)
        {
            if (button == null)
                return;

            if (selectedButton != null)
            {
                selectedButton.BackColor = navyBlue;
                selectedButton.ForeColor =
                    Color.FromArgb(220, 230, 240);
            }

            selectedButton = button;
            selectedButton.BackColor = medicalBlue;
            selectedButton.ForeColor = whiteColor;

            pageTitle.Text = page;

            switch (page)
            {
                case "Dashboard":
                    ShowDashboard();
                    break;

                case "Utilisateurs":
                    ShowUsersPage();
                    break;

                case "Permissions":
                    ShowPermissions();
                    break;
            }
        }

        private void DisplayControl(UserControl control)
        {
            if (control == null)
                return;

            while (contentPanel.Controls.Count > 0)
            {
                Control oldControl = contentPanel.Controls[0];
                contentPanel.Controls.RemoveAt(0);
                oldControl.Dispose();
            }

            control.Dock = DockStyle.Fill;
            contentPanel.Controls.Add(control);
            control.BringToFront();
        }

        // =====================================================
        // DASHBOARD
        // =====================================================

        private void ShowDashboard()
        {
            try
            {
                DashboardControl dashboard = new DashboardControl();
                DisplayControl(dashboard);
            }
            catch (Exception ex)
            {
                ShowPageError("Impossible d'ouvrir le Dashboard.", ex);
            }
        }

        // =====================================================
        // UTILISATEURS
        // =====================================================

        private void ShowUsersPage()
        {
            try
            {
                if (!_session.HasPermission("users.view"))
                {
                    MessageBox.Show(
                        "Vous ne disposez pas de la permission users.view.",
                        "Accès refusé",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                UsersControl usersControl = new UsersControl(_session);
                DisplayControl(usersControl);
            }
            catch (Exception ex)
            {
                ShowPageError(
                    "Impossible d'ouvrir la gestion des utilisateurs.",
                    ex);
            }
        }

        // =====================================================
        // PERMISSIONS
        // =====================================================

        private void ShowPermissions()
        {
            try
            {
                if (_session == null || _session.UserId <= 0)
                {
                    MessageBox.Show(
                        "La session administrateur est invalide.",
                        "Erreur de session",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    return;
                }

                PermissionManagementControl control =
                    new PermissionManagementControl(_session.UserId);

                DisplayControl(control);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Erreur lors de l'ouverture de la gestion des permissions :"
                    + Environment.NewLine + Environment.NewLine + ex,
                    "CabiNet",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void ShowPageError(string message, Exception ex)
        {
            MessageBox.Show(
                message + Environment.NewLine + Environment.NewLine +
                "Détail : " + ex.Message,
                "CabiNet - Erreur",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        // =====================================================
        // DECONNEXION
        // =====================================================

        private void LogoutButton_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show(
                "Voulez-vous vraiment vous déconnecter ?",
                "Déconnexion",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
                Close();
        }

        private void AdminDashboardForm_Load(object sender, EventArgs e)
        {
            // L'interface est initialisée dans le constructeur.
        }
    }
}
