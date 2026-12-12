
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

using CabiNet.Business.Services;
using CabiNet.Models.Dashboard;

namespace CabiNet.Presentation.UserControls
{
    public class DashboardControl : UserControl
    {
        // =========================================
        // 1. IDENTITE VISUELLE CABINET
        // =========================================

        private readonly Color navyBlue =
            Color.FromArgb(20, 43, 74);

        private readonly Color medicalBlue =
            Color.FromArgb(22, 125, 154);

        private readonly Color careTeal =
            Color.FromArgb(25, 168, 154);

        private readonly Color backgroundColor =
            Color.FromArgb(244, 247, 250);

        private readonly Color textColor =
            Color.FromArgb(51, 65, 85);

        private readonly Color mutedColor =
            Color.FromArgb(100, 116, 139);

        private readonly Color whiteColor =
            Color.White;

        private readonly Color borderColor =
            Color.FromArgb(226, 232, 240);

        private readonly Color warningColor =
            Color.FromArgb(217, 119, 6);

        private readonly Color purpleColor =
            Color.FromArgb(124, 92, 180);

        // =========================================
        // 2. SERVICE
        // =========================================

        private readonly DashboardService dashboardService;

        // =========================================
        // 3. CONTROLES
        // =========================================

        private Label totalUsersValue;
        private Label activeUsersValue;
        private Label inactiveUsersValue;
        private Label totalRolesValue;

        private Label lastRefreshLabel;

        private Button refreshButton;

        private ProgressBar loadingIndicator;

        private DataGridView activitiesGrid;

        private Label emptyActivitiesLabel;

        private Panel roleChartPanel;

        private List<RoleStatistic> roleStatistics =
            new List<RoleStatistic>();

        private bool isLoading = false;

        // =========================================
        // 4. CONSTRUCTEUR
        // =========================================

        public DashboardControl()
        {
            dashboardService = new DashboardService();

            Dock = DockStyle.Fill;
            BackColor = backgroundColor;
            Font = new Font("Segoe UI", 9F);

            BuildInterface();

            Load += DashboardControl_Load;
        }

        // =========================================
        // 5. INTERFACE PRINCIPALE
        // =========================================

        private void BuildInterface()
        {
            TableLayoutPanel root =
                new TableLayoutPanel();

            root.Dock = DockStyle.Fill;
            root.BackColor = backgroundColor;

            root.ColumnCount = 1;
            root.RowCount = 3;

            root.Padding = new Padding(10, 5, 10, 10);
            root.Margin = new Padding(0);

            root.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 100F));

            // En-tête
            root.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 95F));

            // Cartes plus compactes : avant 155 px
            root.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 125F));

            // Graphique et activités
            root.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100F));

            Controls.Add(root);

            root.Controls.Add(BuildHeader(), 0, 0);

            root.Controls.Add(
                BuildStatisticsCards(), 0, 1);

            root.Controls.Add(
                BuildBottomSection(), 0, 2);
        }

        // =========================================
        // 6. EN-TETE
        // =========================================

        private Panel BuildHeader()
        {
            Panel panel = new Panel();

            panel.Dock = DockStyle.Fill;
            panel.BackColor = backgroundColor;

            // TITRE
            Label title = new Label();

            title.Text = "Bienvenue dans CabiNet AI";
            title.Font = new Font(
                "Segoe UI", 20F, FontStyle.Bold);

            title.ForeColor = navyBlue;
            title.AutoSize = true;
            title.Location = new Point(5, 0);

            panel.Controls.Add(title);

            // SOUS-TITRE
            Label subtitle = new Label();

            subtitle.Text =
                "Vue générale de votre espace d'administration.";

            subtitle.Font = new Font("Segoe UI", 9.5F);
            subtitle.ForeColor = mutedColor;
            subtitle.AutoSize = true;
            subtitle.Location = new Point(8, 39);

            panel.Controls.Add(subtitle);

            // DERNIERE ACTUALISATION
            lastRefreshLabel = new Label();

            lastRefreshLabel.Text =
                "Dernière actualisation : —";

            lastRefreshLabel.Font = new Font(
                "Segoe UI", 8.5F);

            lastRefreshLabel.ForeColor = mutedColor;
            lastRefreshLabel.AutoSize = true;
            lastRefreshLabel.Location = new Point(8, 61);

            panel.Controls.Add(lastRefreshLabel);

            // BOUTON ACTUALISER
            refreshButton = new Button();

            refreshButton.Text = "Actualiser";
            refreshButton.Size = new Size(125, 40);

            refreshButton.BackColor = medicalBlue;
            refreshButton.ForeColor = whiteColor;

            refreshButton.FlatStyle = FlatStyle.Flat;
            refreshButton.FlatAppearance.BorderSize = 0;

            refreshButton.FlatAppearance.MouseOverBackColor =
                Color.FromArgb(17, 103, 130);

            refreshButton.FlatAppearance.MouseDownBackColor =
                Color.FromArgb(14, 86, 110);

            refreshButton.Font = new Font(
                "Segoe UI", 9F, FontStyle.Bold);

            refreshButton.Cursor = Cursors.Hand;
            refreshButton.Anchor =
                AnchorStyles.Top | AnchorStyles.Right;

            refreshButton.Click += async (sender, e) =>
            {
                await LoadDashboardAsync();
            };

            panel.Controls.Add(refreshButton);

            // INDICATEUR DE CHARGEMENT
            loadingIndicator = new ProgressBar();

            loadingIndicator.Style =
                ProgressBarStyle.Marquee;

            loadingIndicator.MarqueeAnimationSpeed = 30;
            loadingIndicator.Size = new Size(125, 4);
            loadingIndicator.Visible = false;

            loadingIndicator.Anchor =
                AnchorStyles.Top | AnchorStyles.Right;

            panel.Controls.Add(loadingIndicator);

            // POSITIONNEMENT
            Action positionControls = () =>
            {
                refreshButton.Location = new Point(
                    panel.ClientSize.Width -
                    refreshButton.Width - 10,
                    8
                );

                loadingIndicator.Location = new Point(
                    panel.ClientSize.Width -
                    loadingIndicator.Width - 10,
                    53
                );
            };

            panel.Resize += (sender, e) =>
            {
                positionControls();
            };

            panel.HandleCreated += (sender, e) =>
            {
                positionControls();
            };

            return panel;
        }

        // =========================================
        // 7. CARTES STATISTIQUES
        // =========================================

        private Control BuildStatisticsCards()
        {
            TableLayoutPanel cards =
                new TableLayoutPanel();

            cards.Dock = DockStyle.Fill;
            cards.BackColor = backgroundColor;

            cards.ColumnCount = 4;
            cards.RowCount = 1;

            cards.Margin = new Padding(0);
            cards.Padding = new Padding(0);

            for (int i = 0; i < 4; i++)
            {
                cards.ColumnStyles.Add(
                    new ColumnStyle(SizeType.Percent, 25F));
            }

            cards.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100F));

            cards.Controls.Add(
                CreateStatCard(
                    "UTILISATEURS",
                    out totalUsersValue,
                    medicalBlue
                ), 0, 0);

            cards.Controls.Add(
                CreateStatCard(
                    "COMPTES ACTIFS",
                    out activeUsersValue,
                    careTeal
                ), 1, 0);

            cards.Controls.Add(
                CreateStatCard(
                    "COMPTES DÉSACTIVÉS",
                    out inactiveUsersValue,
                    warningColor
                ), 2, 0);

            cards.Controls.Add(
                CreateStatCard(
                    "RÔLES",
                    out totalRolesValue,
                    purpleColor
                ), 3, 0);

            return cards;
        }

        // =========================================
        // 8. CREATION D'UNE CARTE
        // =========================================

        
private Panel CreateStatCard(
    string title,
    out Label valueLabel,
    Color accentColor)
{
    Panel card = new Panel();

    card.Dock = DockStyle.Fill;
    card.Margin = new Padding(6, 5, 10, 5);
    card.BackColor = whiteColor;
    card.Padding = new Padding(0);

    // FIN TRAIT COLORE EN HAUT
    Panel topAccent = new Panel();

    topAccent.Dock = DockStyle.Top;
    topAccent.Height = 3;
    topAccent.BackColor = accentColor;

    card.Controls.Add(topAccent);

    // CONTENU AVEC ESPACEMENT
    Panel content = new Panel();

    content.Dock = DockStyle.Fill;
    content.BackColor = whiteColor;
    content.Padding = new Padding(20, 14, 12, 10);

    card.Controls.Add(content);

    // TITRE
    Label titleLabel = new Label();

    titleLabel.Text = title;
    titleLabel.Font = new Font(
        "Segoe UI", 8.5F, FontStyle.Bold);

    titleLabel.ForeColor = mutedColor;
    titleLabel.AutoSize = true;
    titleLabel.Location = new Point(0, 3);

    content.Controls.Add(titleLabel);

    // VALEUR
    valueLabel = new Label();

    valueLabel.Text = "—";
    valueLabel.Font = new Font(
        "Segoe UI", 25F, FontStyle.Bold);

    valueLabel.ForeColor = navyBlue;
    valueLabel.AutoSize = true;
    valueLabel.Location = new Point(0, 35);

    content.Controls.Add(valueLabel);

    return card;
}


        // =========================================
        // 9. SECTION GRAPHIQUE ET ACTIVITES
        // =========================================

        private Control BuildBottomSection()
        {
            TableLayoutPanel bottom =
                new TableLayoutPanel();

            bottom.Dock = DockStyle.Fill;
            bottom.BackColor = backgroundColor;

            bottom.ColumnCount = 2;
            bottom.RowCount = 1;

            bottom.Padding = new Padding(0, 8, 0, 0);
            bottom.Margin = new Padding(0);

            bottom.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 42F));

            bottom.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 58F));

            bottom.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100F));

            // PANNEAU REPARTITION DES ROLES
            Panel rolesPanel =
                CreateSectionPanel(
                    "Répartition des utilisateurs par rôle",
                    out Panel rolesBody
                );

            roleChartPanel = new Panel();

            roleChartPanel.Dock = DockStyle.Fill;
            roleChartPanel.BackColor = whiteColor;

            roleChartPanel.Paint +=
                RoleChartPanel_Paint;

            rolesBody.Controls.Add(roleChartPanel);

            // PANNEAU ACTIVITES
            Panel activitiesPanel =
                CreateSectionPanel(
                    "Activités récentes",
                    out Panel activitiesBody
                );

            activitiesGrid = CreateGrid();

            activitiesGrid.Dock = DockStyle.Fill;

            activitiesBody.Controls.Add(activitiesGrid);

            // MESSAGE AUCUNE ACTIVITE
            emptyActivitiesLabel = new Label();

            emptyActivitiesLabel.Text =
                "Aucune activité récente\n\n" +
                "Les opérations administratives apparaîtront ici.";

            emptyActivitiesLabel.Font = new Font(
                "Segoe UI", 10F);

            emptyActivitiesLabel.ForeColor = mutedColor;
            emptyActivitiesLabel.BackColor = whiteColor;

            emptyActivitiesLabel.Dock = DockStyle.Fill;

            emptyActivitiesLabel.TextAlign =
                ContentAlignment.MiddleCenter;

            emptyActivitiesLabel.Visible = false;

            activitiesBody.Controls.Add(
                emptyActivitiesLabel);

            emptyActivitiesLabel.BringToFront();

            bottom.Controls.Add(rolesPanel, 0, 0);
            bottom.Controls.Add(activitiesPanel, 1, 0);

            return bottom;
        }

        // =========================================
        // 10. PANNEAU DE SECTION
        // =========================================

        private Panel CreateSectionPanel(
            string title,
            out Panel body)
        {
            Panel panel = new Panel();

            panel.Dock = DockStyle.Fill;
            panel.BackColor = whiteColor;

            panel.Margin = new Padding(5);
            panel.Padding = new Padding(12);

            TableLayoutPanel layout =
                new TableLayoutPanel();

            layout.Dock = DockStyle.Fill;

            layout.ColumnCount = 1;
            layout.RowCount = 2;

            layout.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 100F));

            layout.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 38F));

            layout.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100F));

            // TITRE
            Label heading = new Label();

            heading.Text = title;
            heading.Font = new Font(
                "Segoe UI", 10.5F, FontStyle.Bold);

            heading.ForeColor = navyBlue;
            heading.Dock = DockStyle.Fill;

            heading.TextAlign =
                ContentAlignment.MiddleLeft;

            layout.Controls.Add(heading, 0, 0);

            // CONTENU
            body = new Panel();

            body.Dock = DockStyle.Fill;
            body.BackColor = whiteColor;

            layout.Controls.Add(body, 0, 1);

            panel.Controls.Add(layout);

            return panel;
        }

        // =========================================
        // 11. TABLEAU DES ACTIVITES
        // =========================================

        private DataGridView CreateGrid()
        {
            DataGridView grid = new DataGridView();

            grid.Dock = DockStyle.Fill;

            grid.BackgroundColor = whiteColor;
            grid.BorderStyle = BorderStyle.None;

            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;

            grid.ReadOnly = true;
            grid.MultiSelect = false;

            grid.SelectionMode =
                DataGridViewSelectionMode.FullRowSelect;

            grid.AutoSizeColumnsMode =
                DataGridViewAutoSizeColumnsMode.Fill;

            grid.RowHeadersVisible = false;
            grid.EnableHeadersVisualStyles = false;

            grid.GridColor = borderColor;

            grid.CellBorderStyle =
                DataGridViewCellBorderStyle.SingleHorizontal;

            grid.ColumnHeadersBorderStyle =
                DataGridViewHeaderBorderStyle.None;

            grid.ColumnHeadersHeight = 40;

            // EN-TETES
            grid.ColumnHeadersDefaultCellStyle.BackColor =
                Color.FromArgb(235, 242, 247);

            grid.ColumnHeadersDefaultCellStyle.ForeColor =
                navyBlue;

            grid.ColumnHeadersDefaultCellStyle.Font =
                new Font("Segoe UI", 8.5F, FontStyle.Bold);

            // CELLULES
            grid.DefaultCellStyle.Font =
                new Font("Segoe UI", 8.5F);

            grid.DefaultCellStyle.ForeColor = textColor;
            grid.DefaultCellStyle.BackColor = whiteColor;

            grid.DefaultCellStyle.SelectionBackColor =
                Color.FromArgb(220, 237, 244);

            grid.DefaultCellStyle.SelectionForeColor =
                navyBlue;

            // LIGNES ALTERNEES
            grid.AlternatingRowsDefaultCellStyle.BackColor =
                Color.FromArgb(247, 249, 252);

            grid.RowTemplate.Height = 40;

            grid.AutoGenerateColumns = true;

            return grid;
        }

        // =========================================
        // 12. GRAPHIQUE DE REPARTITION DES ROLES
        // =========================================

        private void RoleChartPanel_Paint(
            object sender,
            PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;

            graphics.SmoothingMode =
                SmoothingMode.AntiAlias;

            if (roleStatistics == null ||
                roleStatistics.Count == 0)
            {
                TextRenderer.DrawText(
                    graphics,
                    "Aucun rôle disponible.",
                    new Font("Segoe UI", 9.5F),
                    roleChartPanel.ClientRectangle,
                    mutedColor,
                    TextFormatFlags.HorizontalCenter |
                    TextFormatFlags.VerticalCenter
                );

                return;
            }

            int maximum = Math.Max(
                1,
                roleStatistics.Max(r => r.UserCount)
            );

            int labelWidth = 120;
            int rightMargin = 35;

            int availableWidth =
                roleChartPanel.ClientSize.Width -
                labelWidth - rightMargin - 15;

            int barWidth = Math.Max(10, availableWidth);

            int availableHeight =
                roleChartPanel.ClientSize.Height - 20;

            int rowHeight = Math.Max(
                38,
                Math.Min(
                    58,
                    availableHeight /
                    Math.Max(1, roleStatistics.Count)
                )
            );

            int top = 8;

            Color[] colors =
            {
                medicalBlue,
                careTeal,
                purpleColor,
                warningColor,
                Color.FromArgb(59, 130, 246)
            };

            using (Font labelFont =
                   new Font("Segoe UI", 8.5F))
            using (Font valueFont =
                   new Font("Segoe UI", 8.5F, FontStyle.Bold))
            using (SolidBrush backgroundBrush =
                   new SolidBrush(
                       Color.FromArgb(240, 243, 247)))
            using (SolidBrush textBrush =
                   new SolidBrush(textColor))
            {
                for (int i = 0;
                     i < roleStatistics.Count;
                     i++)
                {
                    RoleStatistic role = roleStatistics[i];

                    int y = top + i * rowHeight;

                    // NOM DU ROLE
                    Rectangle labelRect =
                        new Rectangle(
                            5,
                            y,
                            labelWidth - 10,
                            22
                        );

                    TextRenderer.DrawText(
                        graphics,
                        role.RoleName,
                        labelFont,
                        labelRect,
                        textColor,
                        TextFormatFlags.VerticalCenter |
                        TextFormatFlags.EndEllipsis
                    );

                    // BARRE
                    int barY = y + 25;

                    Rectangle backgroundRect =
                        new Rectangle(
                            labelWidth,
                            barY,
                            barWidth,
                            12
                        );

                    graphics.FillRectangle(
                        backgroundBrush,
                        backgroundRect
                    );

                    // LONGUEUR DE LA BARRE
                    int filledWidth = (int)(
                        barWidth *
                        role.UserCount /
                        (double)maximum
                    );

                    if (role.UserCount > 0)
                    {
                        Rectangle filledRect =
                            new Rectangle(
                                labelWidth,
                                barY,
                                Math.Max(1, filledWidth),
                                12
                            );

                        using (SolidBrush barBrush =
                               new SolidBrush(
                                   colors[i % colors.Length]))
                        {
                            graphics.FillRectangle(
                                barBrush,
                                filledRect
                            );
                        }
                    }

                    // NOMBRE
                    Rectangle countRect =
                        new Rectangle(
                            labelWidth + barWidth + 5,
                            barY - 7,
                            30,
                            25
                        );

                    TextRenderer.DrawText(
                        graphics,
                        role.UserCount.ToString(),
                        valueFont,
                        countRect,
                        navyBlue,
                        TextFormatFlags.VerticalCenter
                    );
                }
            }
        }

        // =========================================
        // 13. CHARGEMENT INITIAL
        // =========================================

        private async void DashboardControl_Load(
            object sender,
            EventArgs e)
        {
            await LoadDashboardAsync();
        }

        // =========================================
        // 14. CHARGEMENT ASYNCHRONE
        // =========================================

        private async Task LoadDashboardAsync()
        {
            if (isLoading || IsDisposed)
                return;

            isLoading = true;

            refreshButton.Enabled = false;
            loadingIndicator.Visible = true;

            try
            {
                // A. STATISTIQUES GENERALES
                DashboardStatistics statistics =
                    await dashboardService.GetStatisticsAsync();

                // B. REPARTITION DES ROLES
                List<RoleStatistic> roles =
                    await dashboardService.GetRoleDistributionAsync();

                // C. ACTIVITES RECENTES
                List<RecentActivity> activities =
                    await dashboardService.GetRecentActivitiesAsync();

                if (IsDisposed)
                    return;

                // MISE A JOUR DES CARTES
                totalUsersValue.Text =
                    statistics.TotalUsers.ToString();

                activeUsersValue.Text =
                    statistics.ActiveUsers.ToString();

                inactiveUsersValue.Text =
                    statistics.InactiveUsers.ToString();

                totalRolesValue.Text =
                    statistics.TotalRoles.ToString();

                // MISE A JOUR DU GRAPHIQUE
                roleStatistics = roles ??
                    new List<RoleStatistic>();

                roleChartPanel.Invalidate();

                // MISE A JOUR DU TABLEAU
                activitiesGrid.DataSource = activities ??
                    new List<RecentActivity>();

                ConfigureActivityColumns();

                bool hasActivities =
                    activities != null &&
                    activities.Count > 0;

                activitiesGrid.Visible = hasActivities;
                emptyActivitiesLabel.Visible = !hasActivities;

                if (!hasActivities)
                    emptyActivitiesLabel.BringToFront();

                // DATE DE DERNIERE ACTUALISATION
                lastRefreshLabel.Text =
                    "Dernière actualisation : " +
                    DateTime.Now.ToString(
                        "dd/MM/yyyy à HH:mm:ss");
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                {
                    MessageBox.Show(
                        "Impossible de charger les données du Dashboard.\n\n" +
                        ex.Message,
                        "Erreur Dashboard",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error
                    );
                }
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
        // 15. CONFIGURATION DES COLONNES ACTIVITES
        // =========================================

        private void ConfigureActivityColumns()
        {
            if (activitiesGrid.Columns["ActivityId"] != null)
            {
                activitiesGrid.Columns["ActivityId"].Visible =
                    false;
            }

            if (activitiesGrid.Columns["UserName"] != null)
            {
                activitiesGrid.Columns["UserName"].HeaderText =
                    "Utilisateur";

                activitiesGrid.Columns["UserName"].FillWeight =
                    80;
            }

            if (activitiesGrid.Columns["ActionName"] != null)
            {
                activitiesGrid.Columns["ActionName"].HeaderText =
                    "Action";

                activitiesGrid.Columns["ActionName"].FillWeight =
                    75;
            }

            if (activitiesGrid.Columns["Description"] != null)
            {
                activitiesGrid.Columns["Description"].HeaderText =
                    "Description";

                activitiesGrid.Columns["Description"].FillWeight =
                    150;
            }

            if (activitiesGrid.Columns["CreatedAt"] != null)
            {
                activitiesGrid.Columns["CreatedAt"].HeaderText =
                    "Date";

                activitiesGrid.Columns["CreatedAt"]
                    .DefaultCellStyle.Format =
                    "dd/MM/yyyy HH:mm";

                activitiesGrid.Columns["CreatedAt"].FillWeight =
                    110;
            }
        }

        // =========================================
        // 16. LIBERATION DES RESSOURCES
        // =========================================

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (roleChartPanel != null)
                {
                    roleChartPanel.Paint -=
                        RoleChartPanel_Paint;
                }

                
            }

            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            // 
            // DashboardControl
            // 
            this.Name = "DashboardControl";
            this.Load += new System.EventHandler(this.DashboardControl_Load_1);
            this.ResumeLayout(false);

        }

        private void DashboardControl_Load_1(object sender, EventArgs e)
        {

        }
    }
}
