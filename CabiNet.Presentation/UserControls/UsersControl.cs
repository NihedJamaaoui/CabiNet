
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

using CabiNet.Business.Services;
using CabiNet.Models.Entities;
using CabiNet.Models;
using CabiNet.Presentation.Infrastructure;
using CabiNet.Models.Users;
using CabiNet.Presentation.Forms;

namespace CabiNet.Presentation.UserControls
{
    [ModulePage("users.view", "Gestion des utilisateurs", "Gérez les comptes, les accès et les autorisations.")]
    public class UsersControl : UserControl
    {
        // =========================================
        // 1. DESIGN SYSTEM CABINET
        // =========================================

        private readonly Color navy =
            Color.FromArgb(20, 43, 74);

        private readonly Color blue =
            Color.FromArgb(22, 125, 154);

        private readonly Color teal =
            Color.FromArgb(25, 168, 154);

        private readonly Color background =
            Color.FromArgb(244, 247, 250);

        private readonly Color white =
            Color.White;

        private readonly Color text =
            Color.FromArgb(51, 65, 85);

        private readonly Color muted =
            Color.FromArgb(100, 116, 139);

        private readonly Color border =
            Color.FromArgb(226, 232, 240);

        private readonly Color green =
            Color.FromArgb(22, 163, 74);

        private readonly Color red =
            Color.FromArgb(220, 38, 38);

        private readonly Color orange =
            Color.FromArgb(217, 119, 6);

        // =========================================
        // 2. BUSINESS
        // =========================================

        private readonly UserService userService;
        private readonly UserSession _session;

        private List<User> allUsers = new List<User>();
        private List<Role> roles = new List<Role>();

        private bool isLoading = false;
        private bool isSearchPlaceholder = true;

        // =========================================
        // 3. CONTROLS
        // =========================================

        private TextBox searchTextBox;

        private ComboBox roleFilter;
        private ComboBox statusFilter;

        private DataGridView usersGrid;

        private Button addButton;
        private Button refreshButton;

        private ProgressBar loadingIndicator;

        private Label totalValue;
        private Label activeValue;
        private Label inactiveValue;
        private Label rolesValue;

        private Label resultsLabel;
        private Label lastRefreshLabel;

        private System.Windows.Forms.Timer searchTimer;

        private const string SearchPlaceholder =
            "Rechercher par nom, email ou nom d'utilisateur...";

        // =========================================
        // 4. CONSTRUCTOR
        // =========================================

        public UsersControl(UserSession session)
        {
            if (session == null)
                throw new ArgumentNullException("session");

            if (!session.HasPermission("users.view"))
                throw new UnauthorizedAccessException(
                    "Vous ne disposez pas de la permission users.view.");

            _session = session;
            userService = new UserService();

            Name = "UsersControl";
            Dock = DockStyle.Fill;
            BackColor = background;
            Font = new Font("Segoe UI", 9F);

            BuildInterface();
            ApplyPermissionVisibility();

            Load += UsersControl_Load;
        }

        private void ApplyPermissionVisibility()
        {
            addButton.Visible = _session.HasPermission("users.create");

            if (usersGrid.Columns.Contains("EditAction"))
                usersGrid.Columns["EditAction"].Visible =
                    _session.HasPermission("users.edit");

            if (usersGrid.Columns.Contains("StatusAction"))
                usersGrid.Columns["StatusAction"].Visible =
                    _session.HasPermission("users.activate");

            
        }

        private void EnsurePermission(string permissionCode)
        {
            if (!_session.HasPermission(permissionCode))
                throw new UnauthorizedAccessException(
                    "Permission refusée : " + permissionCode);
        }

        // =========================================
        // 5. MAIN INTERFACE
        // =========================================

        private void BuildInterface()
        {
            TableLayoutPanel root = new TableLayoutPanel();

            root.Dock = DockStyle.Fill;
            root.BackColor = background;
            root.Padding = new Padding(22, 15, 22, 18);

            root.ColumnCount = 1;
            root.RowCount = 5;

            root.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 100F));

            root.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 82F));

            root.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 112F));

            root.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 72F));

            root.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 38F));

            root.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100F));

            Controls.Add(root);

            root.Controls.Add(BuildHeader(), 0, 0);
            root.Controls.Add(BuildStatistics(), 0, 1);
            root.Controls.Add(BuildFilters(), 0, 2);
            root.Controls.Add(BuildResultsHeader(), 0, 3);
            root.Controls.Add(BuildTable(), 0, 4);

            searchTimer = new System.Windows.Forms.Timer();
            searchTimer.Interval = 300;

            searchTimer.Tick += (sender, e) =>
            {
                searchTimer.Stop();
                ApplyFilters();
            };
        }

        // =========================================
        // 6. HEADER
        // =========================================

        private Control BuildHeader()
        {
            Panel panel = new Panel();
            panel.Dock = DockStyle.Fill;

            Label title = new Label();

            title.Text = "Gestion des utilisateurs";
            title.Font = new Font(
                "Segoe UI", 20F, FontStyle.Bold);

            title.ForeColor = navy;
            title.AutoSize = true;
            title.Location = new Point(2, 0);

            panel.Controls.Add(title);

            Label subtitle = new Label();

            subtitle.Text =
                "Gérez les comptes, les accès et les autorisations.";

            subtitle.Font = new Font("Segoe UI", 9F);
            subtitle.ForeColor = muted;
            subtitle.AutoSize = true;
            subtitle.Location = new Point(5, 40);

            panel.Controls.Add(subtitle);

            addButton = CreateButton(
                "+  Ajouter un utilisateur",
                blue,
                white
            );

            addButton.Size = new Size(205, 42);
            addButton.Anchor =
                AnchorStyles.Top | AnchorStyles.Right;

            addButton.Click += AddButton_Click;

            panel.Controls.Add(addButton);

            panel.Resize += (sender, e) =>
            {
                addButton.Location = new Point(
                    panel.ClientSize.Width -
                    addButton.Width,
                    5
                );
            };

            return panel;
        }

        // =========================================
        // 7. STATISTICS CARDS
        // =========================================

        private Control BuildStatistics()
        {
            TableLayoutPanel cards = new TableLayoutPanel();

            cards.Dock = DockStyle.Fill;
            cards.BackColor = background;
            cards.ColumnCount = 4;
            cards.RowCount = 1;

            for (int i = 0; i < 4; i++)
            {
                cards.ColumnStyles.Add(
                    new ColumnStyle(SizeType.Percent, 25F));
            }

            cards.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100F));

            cards.Controls.Add(
                CreateStatCard(
                    "TOTAL UTILISATEURS",
                    out totalValue,
                    blue
                ), 0, 0);

            cards.Controls.Add(
                CreateStatCard(
                    "COMPTES ACTIFS",
                    out activeValue,
                    teal
                ), 1, 0);

            cards.Controls.Add(
                CreateStatCard(
                    "COMPTES DÉSACTIVÉS",
                    out inactiveValue,
                    orange
                ), 2, 0);

            cards.Controls.Add(
                CreateStatCard(
                    "RÔLES DISPONIBLES",
                    out rolesValue,
                    Color.FromArgb(124, 92, 180)
                ), 3, 0);

            return cards;
        }




        private Panel CreateStatCard(
            string title,
            out Label valueLabel,
            Color accentColor)
        {
            Panel card = new Panel();

            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(6, 6, 10, 6);
            card.BackColor = white;
            card.Padding = new Padding(0);

            // Fin accent colore en haut : plus discret que la barre verticale.
            Panel topAccent = new Panel();
            topAccent.Dock = DockStyle.Top;
            topAccent.Height = 3;
            topAccent.BackColor = accentColor;

            // Contenu avec un espacement constant par rapport aux bords.
            Panel content = new Panel();
            content.Dock = DockStyle.Fill;
            content.BackColor = white;

            Label titleLabel = new Label();
            titleLabel.Text = title;
            titleLabel.Font = new Font(
                "Segoe UI", 8.5F, FontStyle.Bold);
            titleLabel.ForeColor = muted;
            titleLabel.AutoSize = true;
            titleLabel.Location = new Point(22, 15);

            valueLabel = new Label();
            valueLabel.Text = "0";
            valueLabel.Font = new Font(
                "Segoe UI", 24F, FontStyle.Bold);
            valueLabel.ForeColor = navy;
            valueLabel.AutoSize = true;
            valueLabel.Location = new Point(22, 43);

            content.Controls.Add(titleLabel);
            content.Controls.Add(valueLabel);

            // Ajouter le contenu puis le trait pour préserver l'ordre de Dock.
            card.Controls.Add(content);
            card.Controls.Add(topAccent);

            return card;
        }


        // =========================================
        // 8. SEARCH AND FILTERS
        // =========================================

        private Control BuildFilters()
        {
            Panel panel = new Panel();

            panel.Dock = DockStyle.Fill;
            panel.BackColor = white;
            panel.Padding = new Padding(10);

            TableLayoutPanel layout =
                new TableLayoutPanel();

            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 4;
            layout.RowCount = 1;


            layout.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 48F));

            layout.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 22F));

            layout.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 20F));

            layout.ColumnStyles.Add(
                new ColumnStyle(SizeType.Absolute, 120F));


            layout.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100F));

            // SEARCH
            searchTextBox = new TextBox();

            searchTextBox.Dock = DockStyle.Fill;
            searchTextBox.Font = new Font(
                "Segoe UI", 9.5F);

            searchTextBox.BorderStyle =
                BorderStyle.FixedSingle;

            searchTextBox.Margin =
                new Padding(5, 9, 10, 9);

            SetSearchPlaceholder();

            searchTextBox.Enter += (sender, e) =>
            {
                if (isSearchPlaceholder)
                {
                    searchTextBox.Text = "";
                    searchTextBox.ForeColor = text;
                    isSearchPlaceholder = false;
                }
            };

            searchTextBox.Leave += (sender, e) =>
            {
                if (string.IsNullOrWhiteSpace(
                    searchTextBox.Text))
                {
                    SetSearchPlaceholder();
                }
            };

            searchTextBox.TextChanged += (sender, e) =>
            {
                if (!isSearchPlaceholder)
                {
                    searchTimer.Stop();
                    searchTimer.Start();
                }
            };

            layout.Controls.Add(searchTextBox, 0, 0);

            // ROLE FILTER
            roleFilter = new ComboBox();

            roleFilter.Dock = DockStyle.Fill;

            roleFilter.DropDownStyle =
                ComboBoxStyle.DropDownList;

            roleFilter.Font = new Font(
                "Segoe UI", 9F);

            roleFilter.Margin =
                new Padding(5, 9, 10, 9);

            roleFilter.Items.Add("Tous les rôles");
            roleFilter.SelectedIndex = 0;

            roleFilter.SelectedIndexChanged +=
                (sender, e) => ApplyFilters();

            layout.Controls.Add(roleFilter, 1, 0);

            // STATUS FILTER
            statusFilter = new ComboBox();

            statusFilter.Dock = DockStyle.Fill;

            statusFilter.DropDownStyle =
                ComboBoxStyle.DropDownList;

            statusFilter.Font = new Font(
                "Segoe UI", 9F);

            statusFilter.Margin =
                new Padding(5, 9, 10, 9);

            statusFilter.Items.AddRange(
                new object[]
                {
                    "Tous les statuts",
                    "Actifs",
                    "Désactivés"
                });

            statusFilter.SelectedIndex = 0;

            statusFilter.SelectedIndexChanged +=
                (sender, e) => ApplyFilters();

            layout.Controls.Add(statusFilter, 2, 0);

            // REFRESH BUTTON

            // BOUTON ACTUALISER
            refreshButton = CreateButton(
                "Actualiser",
                blue,
                white
            );

            refreshButton.Dock = DockStyle.Fill;

            refreshButton.Margin =
                new Padding(5, 9, 5, 9);

            refreshButton.Font = new Font(
                "Segoe UI", 9F, FontStyle.Bold);

            refreshButton.Cursor = Cursors.Hand;

            refreshButton.FlatAppearance.MouseOverBackColor =
                Color.FromArgb(17, 103, 130);

            refreshButton.FlatAppearance.MouseDownBackColor =
                Color.FromArgb(14, 86, 110);

            refreshButton.Click += async (sender, e) =>
            {
                await LoadUsersAsync();
            };

            layout.Controls.Add(refreshButton, 3, 0);

            panel.Controls.Add(layout);

            return panel;
        }

        private void SetSearchPlaceholder()
        {
            searchTextBox.Text = SearchPlaceholder;
            searchTextBox.ForeColor = muted;
            isSearchPlaceholder = true;
        }

        // =========================================
        // 9. RESULTS HEADER
        // =========================================

        private Control BuildResultsHeader()
        {
            Panel panel = new Panel();

            panel.Dock = DockStyle.Fill;

            Label heading = new Label();

            heading.Text = "Liste des comptes";
            heading.Font = new Font(
                "Segoe UI", 10F, FontStyle.Bold);

            heading.ForeColor = navy;
            heading.AutoSize = true;
            heading.Location = new Point(5, 8);

            panel.Controls.Add(heading);

            resultsLabel = new Label();

            resultsLabel.Text = "0 utilisateur";
            resultsLabel.Font = new Font("Segoe UI", 8.5F);
            resultsLabel.ForeColor = muted;
            resultsLabel.AutoSize = true;

            panel.Controls.Add(resultsLabel);

            loadingIndicator = new ProgressBar();

            loadingIndicator.Style =
                ProgressBarStyle.Marquee;

            loadingIndicator.MarqueeAnimationSpeed = 30;
            loadingIndicator.Size = new Size(75, 4);
            loadingIndicator.Visible = false;

            panel.Controls.Add(loadingIndicator);

            lastRefreshLabel = new Label();

            lastRefreshLabel.Text = "";
            lastRefreshLabel.Font = new Font(
                "Segoe UI", 8F);

            lastRefreshLabel.ForeColor = muted;
            lastRefreshLabel.AutoSize = true;
            lastRefreshLabel.Anchor =
                AnchorStyles.Top | AnchorStyles.Right;

            panel.Controls.Add(lastRefreshLabel);

            panel.Resize += (sender, e) =>
            {
                resultsLabel.Location = new Point(
                    panel.ClientSize.Width -
                    resultsLabel.Width - 5,
                    8
                );

                lastRefreshLabel.Location = new Point(
                    panel.ClientSize.Width -
                    lastRefreshLabel.Width - 5,
                    22
                );

                loadingIndicator.Location = new Point(
                    130, 13
                );
            };

            return panel;
        }

        // =========================================
        // 10. USERS GRID
        // =========================================

        private Control BuildTable()
        {
            Panel panel = new Panel();

            panel.Dock = DockStyle.Fill;
            panel.BackColor = white;
            panel.Padding = new Padding(8);

            usersGrid = new DataGridView();

            usersGrid.Dock = DockStyle.Fill;

            usersGrid.BackgroundColor = white;
            usersGrid.BorderStyle = BorderStyle.None;

            usersGrid.AllowUserToAddRows = false;
            usersGrid.AllowUserToDeleteRows = false;
            usersGrid.AllowUserToResizeRows = false;

            usersGrid.ReadOnly = true;
            usersGrid.MultiSelect = false;

            usersGrid.SelectionMode =
                DataGridViewSelectionMode.FullRowSelect;

            usersGrid.AutoGenerateColumns = false;
            usersGrid.AutoSizeColumnsMode =
                DataGridViewAutoSizeColumnsMode.Fill;

            usersGrid.RowHeadersVisible = false;
            usersGrid.EnableHeadersVisualStyles = false;

            usersGrid.ColumnHeadersHeight = 46;
            usersGrid.RowTemplate.Height = 48;

            usersGrid.GridColor = border;

            usersGrid.CellBorderStyle =
                DataGridViewCellBorderStyle.SingleHorizontal;

            usersGrid.ColumnHeadersBorderStyle =
                DataGridViewHeaderBorderStyle.None;

            usersGrid.ColumnHeadersDefaultCellStyle.BackColor =
                Color.FromArgb(235, 242, 247);

            usersGrid.ColumnHeadersDefaultCellStyle.ForeColor =
                navy;

            usersGrid.ColumnHeadersDefaultCellStyle.Font =
                new Font("Segoe UI", 9F, FontStyle.Bold);

            usersGrid.DefaultCellStyle.Font =
                new Font("Segoe UI", 9F);

            usersGrid.DefaultCellStyle.ForeColor = text;

            usersGrid.DefaultCellStyle.BackColor = white;

            usersGrid.DefaultCellStyle.SelectionBackColor =
                Color.FromArgb(225, 241, 247);

            usersGrid.DefaultCellStyle.SelectionForeColor =
                navy;

            usersGrid.AlternatingRowsDefaultCellStyle.BackColor =
                Color.FromArgb(248, 250, 252);

            usersGrid.CellFormatting +=
                UsersGrid_CellFormatting;

            usersGrid.CellClick +=
                UsersGrid_CellClick;

            ConfigureGridColumns();

            panel.Controls.Add(usersGrid);

            return panel;
        }

        // =========================================
        // 11. GRID COLUMNS
        // =========================================

        private void ConfigureGridColumns()
        {
            usersGrid.Columns.Clear();

            AddTextColumn(
                "UserId",
                "ID",
                "UserId",
                5
            );

            AddTextColumn(
                "FullName",
                "Nom complet",
                "FullName",
                17
            );

            AddTextColumn(
                "Email",
                "Adresse email",
                "Email",
                19
            );

            AddTextColumn(
                "Username",
                "Nom d'utilisateur",
                "Username",
                12
            );

            AddTextColumn(
                "RoleName",
                "Rôle",
                "RoleName",
                12
            );

            AddTextColumn(
                "CreatedAt",
                "Date de création",
                "CreatedAt",
                11
            );

            DataGridViewTextBoxColumn status =
                new DataGridViewTextBoxColumn();

            status.Name = "Status";
            status.HeaderText = "Statut";
            status.DataPropertyName = "IsActive";
            status.FillWeight = 9;
            status.ReadOnly = true;

            usersGrid.Columns.Add(status);

            AddActionColumn("EditAction", "Modifier", 8);

            AddActionColumn("StatusAction", "Désactiver", 9);

            //AddActionColumn("DeleteAction", "Supprimer", 9);
        }

        private void AddTextColumn(
            string name,
            string header,
            string property,
            float weight)
        {
            DataGridViewTextBoxColumn column =
                new DataGridViewTextBoxColumn();

            column.Name = name;
            column.HeaderText = header;
            column.DataPropertyName = property;
            column.FillWeight = weight;
            column.ReadOnly = true;

            if (name == "CreatedAt")
            {
                column.DefaultCellStyle.Format =
                    "dd/MM/yyyy";
            }

            usersGrid.Columns.Add(column);
        }

        private void AddActionColumn(
            string name,
            string caption,
            float weight)
        {
            DataGridViewButtonColumn column =
                new DataGridViewButtonColumn();

            column.Name = name;
            column.HeaderText = "";
            column.Text = caption;
            column.UseColumnTextForButtonValue = true;
            column.FillWeight = weight;
            column.FlatStyle = FlatStyle.Flat;

            column.DefaultCellStyle.BackColor =
                Color.FromArgb(242, 246, 249);

            column.DefaultCellStyle.ForeColor = navy;

            column.DefaultCellStyle.SelectionBackColor =
                Color.FromArgb(225, 241, 247);

            usersGrid.Columns.Add(column);
        }

        // =========================================
        // 12. CELL FORMATTING
        // =========================================

        private void UsersGrid_CellFormatting(
            object sender,
            DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0)
                return;

            string columnName =
                usersGrid.Columns[e.ColumnIndex].Name;

            User user =
                usersGrid.Rows[e.RowIndex].DataBoundItem as User;

            if (user == null)
                return;

            if (columnName == "Status")
            {
                e.Value = user.IsActive
                    ? "●  Actif"
                    : "●  Désactivé";

                e.FormattingApplied = true;

                e.CellStyle.ForeColor = user.IsActive
                    ? green
                    : red;

                e.CellStyle.Font = new Font(
                    "Segoe UI", 8.5F, FontStyle.Bold);

                e.CellStyle.SelectionForeColor =
                    user.IsActive ? green : red;
            }

            if (columnName == "RoleName")
            {
                e.CellStyle.ForeColor = blue;

                e.CellStyle.Font = new Font(
                    "Segoe UI", 9F, FontStyle.Bold);
            }

            if (columnName == "StatusAction")
            {
                e.Value = user.IsActive
                    ? "Désactiver"
                    : "Activer";

                e.FormattingApplied = true;

                e.CellStyle.ForeColor = user.IsActive
                    ? orange
                    : green;
            }

            
        }

        // =========================================
        // 13. INITIAL LOADING
        // =========================================

        private async void UsersControl_Load(
            object sender,
            EventArgs e)
        {
            try
            {
                roles = userService.GetRoles();

                roleFilter.Items.Clear();

                roleFilter.Items.Add("Tous les rôles");

                foreach (Role role in roles)
                {
                    roleFilter.Items.Add(role.RoleName);
                }

                roleFilter.SelectedIndex = 0;

                await LoadUsersAsync();
            }
            catch (Exception ex)
            {
                ShowError(
                    "Impossible d'initialiser la gestion des utilisateurs.",
                    ex
                );
            }
        }

        // =========================================
        // 14. LOAD USERS FROM SQL
        // =========================================

        private async Task LoadUsersAsync()
        {
            if (isLoading || IsDisposed)
                return;

            isLoading = true;

            loadingIndicator.Visible = true;
            refreshButton.Enabled = false;

            try
            {
                UserFilter filter = new UserFilter();

                allUsers = await userService.GetUsersAsync(filter);

                UpdateStatistics();

                ApplyFilters();

                lastRefreshLabel.Text =
                    "Actualisé le " +
                    DateTime.Now.ToString("dd/MM/yyyy à HH:mm");
            }
            catch (Exception ex)
            {
                ShowError(
                    "Impossible de charger les utilisateurs.",
                    ex
                );
            }
            finally
            {
                isLoading = false;

                if (!IsDisposed)
                {
                    loadingIndicator.Visible = false;
                    refreshButton.Enabled = true;
                }
            }
        }

        // =========================================
        // 15. UPDATE STATISTICS
        // =========================================

        private void UpdateStatistics()
        {
            int total = allUsers.Count;

            int active = allUsers.Count(
                u => u.IsActive);

            int inactive = total - active;

            totalValue.Text = total.ToString();
            activeValue.Text = active.ToString();
            inactiveValue.Text = inactive.ToString();
            rolesValue.Text = roles.Count.ToString();
        }

        // =========================================
        // 16. APPLY SEARCH AND FILTERS
        // =========================================

        private void ApplyFilters()
        {
            if (IsDisposed || usersGrid == null)
                return;

            IEnumerable<User> filtered = allUsers;

            // SEARCH
            if (!isSearchPlaceholder)
            {
                string search =
                    searchTextBox.Text.Trim();

                if (!string.IsNullOrWhiteSpace(search))
                {
                    filtered = filtered.Where(u =>
                        Contains(u.FirstName, search) ||
                        Contains(u.LastName, search) ||
                        Contains(u.Email, search) ||
                        Contains(u.Username, search)
                    );
                }
            }

            // ROLE
            if (roleFilter.SelectedIndex > 0)
            {
                string selectedRole =
                    roleFilter.SelectedItem.ToString();

                filtered = filtered.Where(u =>
                    string.Equals(
                        u.RoleName,
                        selectedRole,
                        StringComparison.OrdinalIgnoreCase)
                );
            }

            // STATUS
            if (statusFilter.SelectedIndex == 1)
            {
                filtered = filtered.Where(
                    u => u.IsActive);
            }
            else if (statusFilter.SelectedIndex == 2)
            {
                filtered = filtered.Where(
                    u => !u.IsActive);
            }

            List<User> result = filtered.ToList();

            usersGrid.DataSource = null;
            usersGrid.DataSource = result;

            resultsLabel.Text =
                result.Count +
                (result.Count > 1
                    ? " résultats"
                    : " résultat");
        }

        private bool Contains(
            string source,
            string search)
        {
            return !string.IsNullOrEmpty(source) &&
                   source.IndexOf(
                       search,
                       StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // =========================================
        // 17. ADD USER
        // =========================================

        private async void AddButton_Click(
            object sender,
            EventArgs e)
        {
            if (!_session.HasPermission("users.create"))
            {
                MessageBox.Show("Permission refusée : users.create");
                return;
            }

            using (AddUserForm form = new AddUserForm())
            {
                if (form.ShowDialog() == DialogResult.OK)
                {
                    await LoadUsersAsync();
                }
            }
        }

        // =========================================
        // 18. GRID ACTIONS
        // =========================================

        private async void UsersGrid_CellClick(
            object sender,
            DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            User user =
                usersGrid.Rows[e.RowIndex].DataBoundItem as User;

            if (user == null)
                return;

            string action =
                usersGrid.Columns[e.ColumnIndex].Name;

            if (action == "EditAction")
            {
                if (!_session.HasPermission("users.edit")) return;
                using (EditUserForm form =
                       new EditUserForm(user.UserId))
                {
                    if (form.ShowDialog() == DialogResult.OK)
                        await LoadUsersAsync();
                }
            }
            else if (action == "StatusAction")
            {
                if (!_session.HasPermission("users.activate")) return;
                await ToggleUserStatusAsync(user);
            }
            
        }

        // =========================================
        // 19. ACTIVATE / DEACTIVATE
        // =========================================

        private async Task ToggleUserStatusAsync(User user)
        {
            EnsurePermission("users.activate");
            bool newStatus = !user.IsActive;

            string message = newStatus
                ? "Voulez-vous activer ce compte ?"
                : "Voulez-vous désactiver ce compte ?";

            DialogResult answer = MessageBox.Show(
                message,
                "Confirmation",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (answer != DialogResult.Yes)
                return;

            try
            {
                await userService.SetUserActiveAsync(
                    user.UserId,
                    newStatus
                );

                await LoadUsersAsync();
            }
            catch (Exception ex)
            {
                ShowError(
                    "Impossible de modifier le statut du compte.",
                    ex
                );
            }
        }

        // =========================================
        // 20. DELETE USER
        // =========================================

        private async Task DeleteUserAsync(User user)
        {
            EnsurePermission("users.delete");
            DialogResult answer = MessageBox.Show(
                "Voulez-vous vraiment supprimer le compte de " +
                user.FullName + " ?\n\n" +
                "Cette opération peut être bloquée si ce compte possède des données liées.",
                "Confirmation de suppression",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning
            );

            if (answer != DialogResult.Yes)
                return;

            try
            {
                await userService.DeleteUserAsync(user.UserId);

                await LoadUsersAsync();
            }
            catch (Exception ex)
            {
                ShowError(
                    "Impossible de supprimer cet utilisateur.",
                    ex
                );
            }
        }

        // =========================================
        // 21. BUTTON FACTORY
        // =========================================

        private Button CreateButton(
            string caption,
            Color backColor,
            Color foreColor)
        {
            Button button = new Button();

            button.Text = caption;

            button.BackColor = backColor;
            button.ForeColor = foreColor;

            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;

            button.Font = new Font(
                "Segoe UI", 9F, FontStyle.Bold);

            button.Cursor = Cursors.Hand;

            return button;
        }

        // =========================================
        // 22. ERROR DISPLAY
        // =========================================

        private void ShowError(
            string message,
            Exception ex)
        {
            MessageBox.Show(
                message + "\n\n" + ex.Message,
                "CabiNet AI",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error
            );
        }

        // =========================================
        // 23. DISPOSE
        // =========================================

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (searchTimer != null)
                {
                    searchTimer.Stop();
                    searchTimer.Dispose();
                }
            }

            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            // 
            // UsersControl
            // 
            this.Name = "UsersControl";
            this.Load += new System.EventHandler(this.UsersControl_Load_1);
            this.ResumeLayout(false);

        }

        private void UsersControl_Load_1(object sender, EventArgs e)
        {

        }
    }
}
