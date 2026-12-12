
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using CabiNet.Business.Services;
using CabiNet.Data.Repositories;
using CabiNet.Models.Entities;
using CabiNet.Presentation.Infrastructure;

namespace CabiNet.Presentation.Controls.Admin
{
    [ModulePage("permissions.view", "Gestion des permissions", "Gérez les autorisations associées à chaque profil.")]
    public class PermissionManagementControl : UserControl
    {
        // ==========================================
        // PALETTE CABINET
        // ==========================================

        private static readonly Color Navy =
            Color.FromArgb(20, 43, 74);

        private static readonly Color Blue =
            Color.FromArgb(17, 125, 158);

        private static readonly Color Teal =
            Color.FromArgb(22, 155, 137);

        private static readonly Color Background =
            Color.FromArgb(244, 247, 251);

        private static readonly Color Surface = Color.White;

        private static readonly Color TextDark =
            Color.FromArgb(35, 51, 72);

        private static readonly Color TextMuted =
            Color.FromArgb(119, 134, 153);

        private static readonly Color Border =
            Color.FromArgb(229, 235, 242);

        private static readonly Color LightBlue =
            Color.FromArgb(235, 246, 250);

        private static readonly Color Green =
            Color.FromArgb(27, 145, 111);

        private static readonly Color LightGreen =
            Color.FromArgb(233, 247, 241);

        private readonly int _currentUserId;

        private readonly PermissionService _permissionService;
        private readonly RolePermissionService _rolePermissionService;
        private readonly RoleRepository _roleRepository;

        private FlowLayoutPanel _rolesContainer;
        private FlowLayoutPanel _permissionsContainer;

        private Label _lblRoleTitle;
        private Label _lblRoleDescription;
        private Label _lblRoleStatus;
        private Label _lblPermissionCount;
        private Label _lblSelectedCount;
        private Label _lblChanges;
        private Label _lblLastRefresh;

        private Button _btnRefresh;
        private Button _btnSelectAll;
        private Button _btnDeselectAll;
        private Button _btnCancel;
        private Button _btnSave;

        private readonly Dictionary<int, PermissionSwitch>
            _permissionSwitches =
                new Dictionary<int, PermissionSwitch>();

        private readonly Dictionary<int, Panel>
            _roleCards = new Dictionary<int, Panel>();

        private List<Role> _roles = new List<Role>();
        private List<Permission> _permissions =
            new List<Permission>();

        private HashSet<int> _originalPermissionIds =
            new HashSet<int>();

        private Role _selectedRole;

        private bool _loading;
        private bool _dirty;

        // ==========================================
        // CONSTRUCTEUR
        // ==========================================

        public PermissionManagementControl(int currentUserId)
        {
            if (currentUserId <= 0)
                throw new ArgumentException(
                    "L'identifiant de l'utilisateur est invalide.");

            _currentUserId = currentUserId;

            _permissionService = new PermissionService();
            _rolePermissionService = new RolePermissionService();
            _roleRepository = new RoleRepository();

            BuildInterface();
            LoadData();
        }

        // ==========================================
        // INTERFACE PRINCIPALE
        // ==========================================

        private void BuildInterface()
        {
            Dock = DockStyle.Fill;
            BackColor = Background;
            Font = new Font("Segoe UI", 9F);

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Background,
                Padding = new Padding(28, 22, 28, 18),
                ColumnCount = 1,
                RowCount = 3
            };

            root.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 100));

            root.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            root.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 76));

            Controls.Add(root);

            root.Controls.Add(BuildHeader(), 0, 0);
            root.Controls.Add(BuildMainContent(), 0, 1);
            root.Controls.Add(BuildFooter(), 0, 2);
        }

        // ==========================================
        // HEADER
        // ==========================================

        private Control BuildHeader()
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Background
            };

            var eyebrow = CreateLabel(
                "ADMINISTRATION  /  SÉCURITÉ",
                8.5F, FontStyle.Bold, Blue);

            eyebrow.Location = new Point(0, 0);

            var title = CreateLabel(
                "Gestion des permissions",
                22F, FontStyle.Bold, Navy);

            title.Location = new Point(0, 22);

            var subtitle = CreateLabel(
                "Gérez les autorisations associées à chaque profil.",
                9.5F, FontStyle.Regular, TextMuted);

            subtitle.Location = new Point(2, 61);

            _btnRefresh = CreateButton(
                "↻  Actualiser", Blue, Surface, 125, 40);

            _btnRefresh.Anchor =
                AnchorStyles.Top | AnchorStyles.Right;

            _btnRefresh.Click += delegate
            {
                RefreshData();
            };

            panel.Resize += delegate
            {
                _btnRefresh.Location = new Point(
                    panel.ClientSize.Width -
                    _btnRefresh.Width, 15);
            };

            panel.Controls.Add(eyebrow);
            panel.Controls.Add(title);
            panel.Controls.Add(subtitle);
            panel.Controls.Add(_btnRefresh);

            return panel;
        }

        // ==========================================
        // CONTENU PRINCIPAL
        // ==========================================

        private Control BuildMainContent()
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Background,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(0, 8, 0, 8)
            };

            layout.ColumnStyles.Add(
                new ColumnStyle(SizeType.Absolute, 270));

            layout.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 100));

            layout.Controls.Add(BuildRolesPanel(), 0, 0);
            layout.Controls.Add(BuildPermissionsPanel(), 1, 0);

            return layout;
        }

        // ==========================================
        // PANNEAU DES RÔLES
        // ==========================================

        private Control BuildRolesPanel()
        {
            var card = CreateCard();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(0, 0, 12, 0);
            card.Padding = new Padding(18);

            var title = CreateLabel(
                "Profils utilisateurs",
                13F, FontStyle.Bold, Navy);

            title.Location = new Point(18, 18);

            var description = CreateLabel(
                "Sélectionnez un profil pour gérer ses accès.",
                8.5F, FontStyle.Regular, TextMuted);

            description.Location = new Point(20, 48);

            _rolesContainer = new FlowLayoutPanel
            {
                Location = new Point(12, 83),
                Size = new Size(230, 250),
                Anchor = AnchorStyles.Top |
                         AnchorStyles.Bottom |
                         AnchorStyles.Left |
                         AnchorStyles.Right,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Surface,
                Padding = new Padding(2, 4, 5, 4)
            };

            var separator = new Panel
            {
                BackColor = Border,
                Height = 1,
                Location = new Point(18, 350),
                Anchor = AnchorStyles.Left |
                         AnchorStyles.Right |
                         AnchorStyles.Bottom
            };

            var selectedCaption = CreateLabel(
                "PROFIL SÉLECTIONNÉ",
                8F, FontStyle.Bold, TextMuted);

            selectedCaption.Location = new Point(20, 370);
            selectedCaption.Anchor =
                AnchorStyles.Left | AnchorStyles.Bottom;

            _lblRoleTitle = CreateLabel(
                "Aucun profil",
                14F, FontStyle.Bold, Navy);

            _lblRoleTitle.Location = new Point(20, 397);
            _lblRoleTitle.Anchor =
                AnchorStyles.Left | AnchorStyles.Bottom;

            _lblRoleStatus = CreateLabel(
                "", 8.5F, FontStyle.Bold, Green);

            _lblRoleStatus.Location = new Point(20, 427);
            _lblRoleStatus.Anchor =
                AnchorStyles.Left | AnchorStyles.Bottom;

            _lblRoleDescription = new Label
            {
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = TextMuted,
                Location = new Point(20, 452),
                Size = new Size(220, 65),
                Anchor = AnchorStyles.Left |
                         AnchorStyles.Right |
                         AnchorStyles.Bottom
            };

            card.Resize += delegate
            {
                int bottom = card.ClientSize.Height - 18;

                _lblRoleDescription.Location =
                    new Point(20, bottom - 65);

                _lblRoleStatus.Location =
                    new Point(20, bottom - 91);

                _lblRoleTitle.Location =
                    new Point(20, bottom - 121);

                selectedCaption.Location =
                    new Point(20, bottom - 150);

                separator.Location =
                    new Point(18, bottom - 171);

                _rolesContainer.Size = new Size(
                    Math.Max(160, card.ClientSize.Width - 26),
                    Math.Max(100, bottom - 190 - 83));
            };

            card.Controls.Add(title);
            card.Controls.Add(description);
            card.Controls.Add(_rolesContainer);
            card.Controls.Add(separator);
            card.Controls.Add(selectedCaption);
            card.Controls.Add(_lblRoleTitle);
            card.Controls.Add(_lblRoleStatus);
            card.Controls.Add(_lblRoleDescription);

            return card;
        }

        // ==========================================
        // PANNEAU DES PERMISSIONS
        // ==========================================

        private Control BuildPermissionsPanel()
        {
            var card = CreateCard();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(4, 0, 0, 0);
            card.Padding = new Padding(20);

            var title = CreateLabel(
                "Autorisations",
                14F, FontStyle.Bold, Navy);

            title.Location = new Point(20, 17);

            _lblPermissionCount = CreateLabel(
                "Chargement des permissions...",
                8.5F, FontStyle.Regular, TextMuted);

            _lblPermissionCount.Location =
                new Point(22, 47);

            _lblSelectedCount = CreateLabel(
                "0 sélectionnée",
                9F, FontStyle.Bold, Blue);

            _lblSelectedCount.Anchor =
                AnchorStyles.Top | AnchorStyles.Right;

            _btnSelectAll = CreateButton(
                "Tout sélectionner",
                LightBlue, Blue, 145, 35);

            _btnSelectAll.Location = new Point(20, 77);

            _btnDeselectAll = CreateButton(
                "Tout désélectionner",
                Color.FromArgb(244, 246, 249),
                TextDark, 155, 35);

            _btnDeselectAll.Location = new Point(174, 77);

            _btnSelectAll.Click += delegate
            {
                SetAllPermissions(true);
            };

            _btnDeselectAll.Click += delegate
            {
                SetAllPermissions(false);
            };

            _permissionsContainer = new FlowLayoutPanel
            {
                Location = new Point(14, 125),
                Size = new Size(500, 400),
                Anchor = AnchorStyles.Top |
                         AnchorStyles.Bottom |
                         AnchorStyles.Left |
                         AnchorStyles.Right,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Surface,
                Padding = new Padding(5, 5, 12, 12)
            };

            card.Resize += delegate
            {
                _lblSelectedCount.Location = new Point(
                    Math.Max(220,
                        card.ClientSize.Width -
                        _lblSelectedCount.Width - 25), 22);

                _permissionsContainer.Width =
                    Math.Max(220, card.ClientSize.Width - 32);
            };

            card.Controls.Add(title);
            card.Controls.Add(_lblPermissionCount);
            card.Controls.Add(_lblSelectedCount);
            card.Controls.Add(_btnSelectAll);
            card.Controls.Add(_btnDeselectAll);
            card.Controls.Add(_permissionsContainer);

            return card;
        }

        // ==========================================
        // FOOTER
        // ==========================================

        private Control BuildFooter()
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Background
            };

            _lblChanges = CreateLabel(
                "", 8.5F, FontStyle.Bold,
                Color.FromArgb(190, 75, 75));

            _lblChanges.Location = new Point(2, 8);

            _lblLastRefresh = CreateLabel(
                "Les modifications sont enregistrées dans SQL Server.",
                8.5F, FontStyle.Regular, TextMuted);

            _lblLastRefresh.Location = new Point(2, 34);

            _btnCancel = CreateButton(
                "Annuler", Color.FromArgb(232, 237, 243),
                TextDark, 100, 40);

            _btnSave = CreateButton(
                "✓  Enregistrer",
                Teal, Surface, 155, 40);

            _btnCancel.Anchor =
                AnchorStyles.Top | AnchorStyles.Right;

            _btnSave.Anchor =
                AnchorStyles.Top | AnchorStyles.Right;

            _btnCancel.Click += delegate
            {
                CancelChanges();
            };

            _btnSave.Click += SaveChanges;

            panel.Resize += delegate
            {
                _btnSave.Location = new Point(
                    panel.ClientSize.Width -
                    _btnSave.Width, 12);

                _btnCancel.Location = new Point(
                    panel.ClientSize.Width -
                    _btnSave.Width -
                    _btnCancel.Width - 10, 12);
            };

            panel.Controls.Add(_lblChanges);
            panel.Controls.Add(_lblLastRefresh);
            panel.Controls.Add(_btnCancel);
            panel.Controls.Add(_btnSave);

            return panel;
        }

        // ==========================================
        // CHARGEMENT DES DONNÉES
        // ==========================================

        private void LoadData()
        {
            try
            {
                _loading = true;

                _permissions =
                    _permissionService.GetAllPermissions(
                        _currentUserId);

                _roles = _roleRepository.GetAll();

                BuildRoleCards();

                _lblPermissionCount.Text =
                    _permissions.Count +
                    " permissions disponibles";

                _lblLastRefresh.Text =
                    "Actualisé le " +
                    DateTime.Now.ToString("dd/MM/yyyy à HH:mm");

                _loading = false;

                if (_roles.Count > 0)
                    SelectRole(_roles[0], false);
                else
                    ShowEmptyRoles();
            }
            catch (Exception ex)
            {
                _loading = false;

                ShowError(
                    "Impossible de charger les données.", ex);
            }
        }

        private void BuildRoleCards()
        {
            _rolesContainer.SuspendLayout();

            _rolesContainer.Controls.Clear();
            _roleCards.Clear();

            foreach (Role role in _roles)
            {
                Role selectedRole = role;

                Panel card = CreateRoleCard(role);

                card.Click += delegate
                {
                    SelectRole(selectedRole, true);
                };

                foreach (Control child in card.Controls)
                {
                    child.Click += delegate
                    {
                        SelectRole(selectedRole, true);
                    };
                }

                _roleCards.Add(role.RoleId, card);
                _rolesContainer.Controls.Add(card);
            }

            _rolesContainer.ResumeLayout();
        }

        private Panel CreateRoleCard(Role role)
        {
            var card = new Panel
            {
                Width = Math.Max(
                    180, _rolesContainer.ClientSize.Width - 22),
                Height = 65,
                BackColor = Surface,
                Margin = new Padding(2, 3, 2, 5),
                Cursor = Cursors.Hand
            };

            var accent = new Panel
            {
                Width = 4,
                Dock = DockStyle.Left,
                BackColor = Border
            };

            var icon = new Label
            {
                Text = GetRoleIcon(role.RoleName),
                Font = new Font("Segoe UI", 15F),
                ForeColor = Blue,
                Location = new Point(14, 16),
                Size = new Size(35, 32),
                BackColor = Color.Transparent
            };

            var name = new Label
            {
                Text = role.RoleName,
                Font = new Font(
                    "Segoe UI", 9.2F, FontStyle.Bold),
                ForeColor = TextDark,
                Location = new Point(52, 13),
                AutoSize = true,
                BackColor = Color.Transparent
            };

            var subtitle = new Label
            {
                Text = "Profil utilisateur",
                Font = new Font("Segoe UI", 7.8F),
                ForeColor = TextMuted,
                Location = new Point(53, 36),
                AutoSize = true,
                BackColor = Color.Transparent
            };

            card.Controls.Add(accent);
            card.Controls.Add(icon);
            card.Controls.Add(name);
            card.Controls.Add(subtitle);

            return card;
        }

        private string GetRoleIcon(string roleName)
        {
            if (string.IsNullOrWhiteSpace(roleName))
                return "●";

            string name = roleName.ToLowerInvariant();

            if (name.Contains("admin"))
                return "◆";

            if (name.Contains("med"))
                return "✚";

            if (name.Contains("infirm"))
                return "✚";

            if (name.Contains("secr"))
                return "▤";

            return "●";
        }

        // ==========================================
        // SÉLECTION DU RÔLE
        // ==========================================

        private void SelectRole(Role role, bool confirmIfDirty)
        {
            if (role == null)
                return;

            if (confirmIfDirty && _dirty)
            {
                DialogResult answer = MessageBox.Show(
                    "Des modifications ne sont pas enregistrées. " +
                    "Voulez-vous les abandonner ?",
                    "Modifications non enregistrées",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (answer != DialogResult.Yes)
                    return;
            }

            try
            {
                _loading = true;
                _selectedRole = role;

                List<RolePermission> assigned =
                    _rolePermissionService.GetByRoleId(
                        role.RoleId, _currentUserId);

                HashSet<int> assignedIds =
                    new HashSet<int>(
                        assigned.Select(x => x.PermissionId));

                _originalPermissionIds =
                    new HashSet<int>(assignedIds);

                bool protectedRole = IsAdministrator(role);

                RenderPermissionGroups(
                    assignedIds, protectedRole);

                _lblRoleTitle.Text = role.RoleName;

                _lblRoleDescription.Text =
                    string.IsNullOrWhiteSpace(role.Description)
                    ? "Aucune description disponible."
                    : role.Description;

                _lblRoleStatus.Text = protectedRole
                    ? "◆  Profil administrateur protégé"
                    : "●  Permissions modifiables";

                _lblRoleStatus.ForeColor =
                    protectedRole ? Green : Blue;

                foreach (var item in _roleCards)
                {
                    bool selected =
                        item.Key == role.RoleId;

                    item.Value.BackColor =
                        selected ? LightBlue : Surface;

                    foreach (Control child in item.Value.Controls)
                    {
                        if (child is Panel)
                        {
                            child.BackColor =
                                selected ? Blue : Border;
                        }
                    }
                }

                _loading = false;

                SetDirty(false);
                UpdateSelectedCount();
                UpdateActionState();
            }
            catch (Exception ex)
            {
                _loading = false;

                ShowError(
                    "Impossible de charger les permissions du rôle.",
                    ex);
            }
        }

        // ==========================================
        // AFFICHAGE DES PERMISSIONS
        // ==========================================

        private void RenderPermissionGroups(
            HashSet<int> assignedIds,
            bool protectedRole)
        {
            _permissionsContainer.SuspendLayout();

            _permissionsContainer.Controls.Clear();
            _permissionSwitches.Clear();

            var groups = _permissions
                .GroupBy(p =>
                    string.IsNullOrWhiteSpace(p.Module)
                    ? "Autres" : p.Module)
                .OrderBy(g => g.Key);

            foreach (var group in groups)
            {
                Panel card = CreateCard();

                card.Width = Math.Max(
                    300,
                    _permissionsContainer.ClientSize.Width - 40);

                card.Margin = new Padding(2, 3, 2, 10);
                card.Padding = new Padding(14);

                var header = new Label
                {
                    Text = group.Key.ToUpperInvariant(),
                    Font = new Font(
                        "Segoe UI", 9F, FontStyle.Bold),
                    ForeColor = Blue,
                    Location = new Point(15, 13),
                    AutoSize = true
                };

                card.Controls.Add(header);

                int y = 43;

                foreach (Permission permission in group)
                {
                    PermissionSwitch toggle =
                        new PermissionSwitch
                        {
                            Checked = assignedIds.Contains(
                                permission.PermissionId),

                            Enabled = !protectedRole,

                            Location = new Point(15, y),

                            Width = Math.Max(
                                250, card.Width - 40),

                            Height = 58,

                            PermissionName = permission.Name,

                            PermissionDescription =
                                string.IsNullOrWhiteSpace(
                                    permission.Description)
                                ? permission.Code
                                : permission.Description
                        };

                    toggle.CheckedChanged += delegate
                    {
                        if (_loading)
                            return;

                        UpdateSelectedCount();
                        UpdateDirtyState();
                    };

                    card.Controls.Add(toggle);

                    _permissionSwitches.Add(
                        permission.PermissionId, toggle);

                    y += 62;
                }

                card.Height = y + 12;

                _permissionsContainer.Controls.Add(card);
            }

            _permissionsContainer.ResumeLayout();
        }

        // ==========================================
        // SÉLECTION GLOBALE
        // ==========================================

        private void SetAllPermissions(bool selected)
        {
            if (_selectedRole == null ||
                IsAdministrator(_selectedRole))
                return;

            _loading = true;

            foreach (PermissionSwitch toggle
                     in _permissionSwitches.Values)
            {
                toggle.Checked = selected;
            }

            _loading = false;

            UpdateSelectedCount();
            UpdateDirtyState();
        }

        private void UpdateSelectedCount()
        {
            int selected = _permissionSwitches.Values.Count(
                toggle => toggle.Checked);

            _lblSelectedCount.Text =
                selected + " / " + _permissions.Count +
                " sélectionnée(s)";
        }

        private HashSet<int> GetSelectedPermissionIds()
        {
            return new HashSet<int>(
                _permissionSwitches
                    .Where(item => item.Value.Checked)
                    .Select(item => item.Key));
        }

        // ==========================================
        // DÉTECTION DES MODIFICATIONS
        // ==========================================

        private void UpdateDirtyState()
        {
            HashSet<int> current =
                GetSelectedPermissionIds();

            SetDirty(
                !current.SetEquals(_originalPermissionIds));

            UpdateActionState();
        }

        private void SetDirty(bool dirty)
        {
            _dirty = dirty;

            _lblChanges.Text = dirty
                ? "●  Modifications non enregistrées"
                : "";
        }

        private void UpdateActionState()
        {
            if (_selectedRole == null)
                return;

            bool canEdit =
                !IsAdministrator(_selectedRole);

            _btnSave.Enabled = canEdit && _dirty;
            _btnCancel.Enabled = canEdit && _dirty;

            _btnSelectAll.Enabled = canEdit;
            _btnDeselectAll.Enabled = canEdit;

            _btnSave.BackColor = _btnSave.Enabled
                ? Teal
                : Color.FromArgb(190, 200, 210);
        }

        // ==========================================
        // ENREGISTREMENT SQL SERVER
        // ==========================================

        private void SaveChanges(object sender, EventArgs e)
        {
            if (_selectedRole == null ||
                IsAdministrator(_selectedRole) ||
                !_dirty)
                return;

            DialogResult answer = MessageBox.Show(
                "Enregistrer les permissions du rôle « " +
                _selectedRole.RoleName + " » ?",
                "Confirmer l'enregistrement",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (answer != DialogResult.Yes)
                return;

            try
            {
                _btnSave.Enabled = false;

                _rolePermissionService.SavePermissions(
                    _selectedRole.RoleId,
                    GetSelectedPermissionIds().ToList(),
                    _currentUserId);

                _originalPermissionIds =
                    GetSelectedPermissionIds();

                SetDirty(false);
                UpdateActionState();

                MessageBox.Show(
                    "Les permissions ont été enregistrées avec succès.",
                    "CabiNet",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                ShowError(
                    "L'enregistrement des permissions a échoué.",
                    ex);
            }
            finally
            {
                UpdateActionState();
            }
        }

        // ==========================================
        // ANNULATION
        // ==========================================

        private void CancelChanges()
        {
            if (_selectedRole == null || !_dirty)
                return;

            _loading = true;

            foreach (var item in _permissionSwitches)
            {
                item.Value.Checked =
                    _originalPermissionIds.Contains(item.Key);
            }

            _loading = false;

            SetDirty(false);
            UpdateSelectedCount();
            UpdateActionState();
        }

        // ==========================================
        // ACTUALISATION
        // ==========================================

        private void RefreshData()
        {
            if (_dirty)
            {
                DialogResult answer = MessageBox.Show(
                    "Les modifications non enregistrées seront perdues. " +
                    "Continuer ?",
                    "Actualiser",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (answer != DialogResult.Yes)
                    return;
            }

            int previousRoleId =
                _selectedRole == null
                ? 0 : _selectedRole.RoleId;

            try
            {
                _loading = true;

                _permissions =
                    _permissionService.GetAllPermissions(
                        _currentUserId);

                _roles = _roleRepository.GetAll();

                BuildRoleCards();

                _lblPermissionCount.Text =
                    _permissions.Count +
                    " permissions disponibles";

                _lblLastRefresh.Text =
                    "Actualisé le " +
                    DateTime.Now.ToString("dd/MM/yyyy à HH:mm");

                _loading = false;

                Role role = _roles.FirstOrDefault(
                    r => r.RoleId == previousRoleId);

                if (role == null && _roles.Count > 0)
                    role = _roles[0];

                if (role != null)
                    SelectRole(role, false);
                else
                    ShowEmptyRoles();
            }
            catch (Exception ex)
            {
                _loading = false;

                ShowError(
                    "L'actualisation a échoué.", ex);
            }
        }

        // ==========================================
        // AUCUN RÔLE
        // ==========================================

        private void ShowEmptyRoles()
        {
            _selectedRole = null;

            _lblRoleTitle.Text = "Aucun profil";

            _lblRoleDescription.Text =
                "Aucun rôle n'est enregistré dans la base de données.";

            _lblRoleStatus.Text = "";

            _permissionsContainer.Controls.Clear();
            _permissionSwitches.Clear();

            _lblSelectedCount.Text = "0 sélectionnée";

            SetDirty(false);

            _btnSave.Enabled = false;
            _btnCancel.Enabled = false;
            _btnSelectAll.Enabled = false;
            _btnDeselectAll.Enabled = false;
        }

        // ==========================================
        // PROTECTION ADMINISTRATEUR
        // ==========================================

        private static bool IsAdministrator(Role role)
        {
            return role != null &&
                string.Equals(
                    role.RoleName,
                    "Administrateur",
                    StringComparison.OrdinalIgnoreCase);
        }

        // ==========================================
        // COMPOSANTS GRAPHIQUES
        // ==========================================

        private Panel CreateCard()
        {
            return new Panel
            {
                BackColor = Surface,
                BorderStyle = BorderStyle.None
            };
        }

        private Label CreateLabel(
            string text,
            float size,
            FontStyle style,
            Color color)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Font = new Font("Segoe UI", size, style),
                ForeColor = color
            };
        }

        private Button CreateButton(
            string text,
            Color backColor,
            Color foreColor,
            int width,
            int height)
        {
            var button = new Button
            {
                Text = text,
                Width = width,
                Height = height,
                BackColor = backColor,
                ForeColor = foreColor,
                FlatStyle = FlatStyle.Flat,
                Font = new Font(
                    "Segoe UI", 8.7F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                TextAlign = ContentAlignment.MiddleCenter
            };

            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor =
                ControlPaint.Light(backColor, 0.08F);

            return button;
        }

        private void ShowError(string message, Exception ex)
        {
            MessageBox.Show(
                message + Environment.NewLine +
                Environment.NewLine + ex.Message,
                "CabiNet - Erreur",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            // 
            // PermissionManagementControl
            // 
            this.Name = "PermissionManagementControl";
            this.Load += new System.EventHandler(this.PermissionManagementControl_Load);
            this.ResumeLayout(false);

        }

        private void PermissionManagementControl_Load(object sender, EventArgs e)
        {

        }
    }

    // ==============================================
    // INTERRUPTEUR PERSONNALISÉ
    // ==============================================

    public class PermissionSwitch : Control
    {
        private bool _checked;

        public event EventHandler CheckedChanged;

        public string PermissionName { get; set; }

        public string PermissionDescription { get; set; }

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value)
                    return;

                _checked = value;

                Invalidate();

                if (CheckedChanged != null)
                    CheckedChanged(this, EventArgs.Empty);
            }
        }

        public PermissionSwitch()
        {
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9F);
            ForeColor = Color.FromArgb(35, 51, 72);
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);

            if (Enabled)
                Checked = !Checked;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;
            g.SmoothingMode =
                System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            Color textColor = Enabled
                ? Color.FromArgb(35, 51, 72)
                : Color.FromArgb(145, 155, 166);

            Color descriptionColor = Enabled
                ? Color.FromArgb(119, 134, 153)
                : Color.FromArgb(165, 173, 183);

            using (var titleFont =
                new Font("Segoe UI", 9F, FontStyle.Bold))
            using (var descriptionFont =
                new Font("Segoe UI", 8F))
            using (var titleBrush = new SolidBrush(textColor))
            using (var descriptionBrush =
                new SolidBrush(descriptionColor))
            {
                g.DrawString(
                    PermissionName ?? "",
                    titleFont,
                    titleBrush,
                    new PointF(0, 5));

                g.DrawString(
                    PermissionDescription ?? "",
                    descriptionFont,
                    descriptionBrush,
                    new PointF(0, 28));
            }

            int switchWidth = 42;
            int switchHeight = 23;

            int x = Width - switchWidth - 8;
            int y = (Height - switchHeight) / 2;

            Color switchColor;

            if (!Enabled)
                switchColor = Color.FromArgb(205, 213, 221);
            else
                switchColor = Checked
                    ? Color.FromArgb(22, 155, 137)
                    : Color.FromArgb(195, 204, 214);

            using (var path = new System.Drawing.Drawing2D.GraphicsPath())
            {
                int radius = switchHeight;

                path.AddArc(x, y, radius, radius, 90, 180);
                path.AddArc(
                    x + switchWidth - radius,
                    y, radius, radius, 270, 180);

                path.CloseFigure();

                using (var brush = new SolidBrush(switchColor))
                    g.FillPath(brush, path);
            }

            int knobSize = 17;

            int knobX = Checked
                ? x + switchWidth - knobSize - 3
                : x + 3;

            int knobY = y + 3;

            using (var knobBrush = new SolidBrush(Color.White))
            {
                g.FillEllipse(
                    knobBrush,
                    knobX,
                    knobY,
                    knobSize,
                    knobSize);
            }

            using (var linePen = new Pen(
                Color.FromArgb(239, 242, 246)))
            {
                g.DrawLine(
                    linePen,
                    0,
                    Height - 1,
                    Width,
                    Height - 1);
            }
        }
    }
}
