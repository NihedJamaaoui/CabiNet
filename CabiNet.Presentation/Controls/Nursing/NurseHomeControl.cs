using System;
using System.Drawing;
using System.Windows.Forms;
using CabiNet.Business.Services;
using CabiNet.Models;
using CabiNet.Models.DTOs;
using CabiNet.Presentation.Infrastructure;

namespace CabiNet.Presentation.Controls.Nursing
{
    [ModulePage(
        "nursing.dashboard.view",
        "Accueil infirmier",
        "Alertes urgentes, patients du jour et constantes à prendre — actualisé automatiquement.",
        "Soins infirmiers")]
    public class NurseHomeControl : UserControl, INavigatingModule
    {
        private readonly UserSession _session;
        private readonly NursingService _service = new NursingService();
        private readonly Timer _refresh = new Timer { Interval = 30000 };

        private Label _critical, _high, _new, _mine, _waiting, _measures;
        private readonly Label _banner = new Label();
        private readonly Label _lastUpdate = new Label();
        private readonly DataGridView _alerts = UiKit.Grid();
        private readonly DataGridView _queue = UiKit.Grid();

        public event EventHandler<ModuleNavigationEventArgs> NavigationRequested;

        public NurseHomeControl(UserSession session)
        {
            _session = session ?? throw new ArgumentNullException("session");
            Dock = DockStyle.Fill;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9F);
            BuildUi();
            Load += (s, e) => { Reload(); _refresh.Start(); };
            _refresh.Tick += (s, e) => Reload();
        }

        private void BuildUi()
        {
            _banner.Dock = DockStyle.Top;
            _banner.Height = 40;
            _banner.BackColor = UiKit.Danger;
            _banner.ForeColor = Color.White;
            _banner.Font = new Font("Segoe UI Semibold", 11F);
            _banner.TextAlign = ContentAlignment.MiddleCenter;
            _banner.Cursor = Cursors.Hand;
            _banner.Visible = false;
            _banner.Click += (s, e) => Navigate("nursing.alerts.view", null);

            var toolbar = UiKit.Toolbar();
            var refresh = UiKit.Button("↻ Actualiser", UiKit.ButtonKind.Secondary, 105);
            refresh.Click += (s, e) => Reload();
            _lastUpdate.AutoSize = true;
            _lastUpdate.ForeColor = UiKit.Muted;
            _lastUpdate.Margin = new Padding(12, 13, 0, 0);
            toolbar.Controls.Add(refresh);
            toolbar.Controls.Add(_lastUpdate);

            var kpis = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 110, WrapContents = true, Padding = new Padding(0, 8, 0, 0) };
            kpis.Controls.Add(UiKit.KpiCard("Alertes critiques ouvertes", out _critical, UiKit.Danger));
            kpis.Controls.Add(UiKit.KpiCard("Alertes priorité élevée", out _high, UiKit.Warning));
            kpis.Controls.Add(UiKit.KpiCard("Non prises en charge", out _new, UiKit.Info));
            kpis.Controls.Add(UiKit.KpiCard("Mes alertes en cours", out _mine, UiKit.Teal));
            kpis.Controls.Add(UiKit.KpiCard("Constantes à prendre", out _waiting, UiKit.Warning));
            kpis.Controls.Add(UiKit.KpiCard("Mesures du jour", out _measures, UiKit.Navy));

            _alerts.Columns.Add(UiKit.Column("PatientName", "Patient", 24));
            _alerts.Columns.Add(UiKit.Column("Title", "Alerte", 34));
            _alerts.Columns.Add(UiKit.Column("PriorityLabel", "Priorité", 13));
            _alerts.Columns.Add(UiKit.Column("StatusLabel", "Statut", 15));
            _alerts.Columns.Add(UiKit.Column("ElapsedText", "Depuis", 14));
            _alerts.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                var row = _alerts.Rows[e.RowIndex].DataBoundItem as NurseAlertRow;
                if (row == null) return;
                if (_alerts.Columns[e.ColumnIndex].Name == "PriorityLabel")
                {
                    e.CellStyle.BackColor = UiKit.LevelSoftColor(row.Priority);
                    e.CellStyle.ForeColor = UiKit.LevelColor(row.Priority);
                    e.CellStyle.Font = UiKit.BoldFont;
                }
            };
            _alerts.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                var row = _alerts.Rows[e.RowIndex].DataBoundItem as NurseAlertRow;
                if (row != null) Navigate("nursing.followup.view", row.PatientId);
            };

            _queue.Columns.Add(UiKit.Column("AppointmentDate", "Heure", 10, "HH:mm"));
            _queue.Columns.Add(UiKit.Column("PatientName", "Patient", 26));
            _queue.Columns.Add(UiKit.Column("DoctorName", "Médecin", 16));
            _queue.Columns.Add(UiKit.Column("StatusLabel", "Statut", 18));
            _queue.Columns.Add(UiKit.Column("VitalsLabel", "Constantes", 13));
            _queue.Columns.Add(UiKit.Column("HighestOpenAlert", "Alerte", 12));
            _queue.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                var row = _queue.Rows[e.RowIndex].DataBoundItem as NurseQueueRow;
                if (row == null) return;
                string col = _queue.Columns[e.ColumnIndex].Name;
                if (col == "StatusLabel") UiKit.ColorAppointmentStatus(e.CellStyle, row.AppointmentStatus);
                if (col == "VitalsLabel")
                {
                    e.CellStyle.ForeColor = row.VitalsTakenToday ? UiKit.Success : UiKit.Warning;
                    e.CellStyle.Font = UiKit.BoldFont;
                }
                if (col == "HighestOpenAlert" && !string.IsNullOrEmpty(row.HighestOpenAlert))
                {
                    e.CellStyle.ForeColor = row.HighestOpenAlert == "Critique" ? UiKit.Danger : UiKit.Warning;
                    e.CellStyle.Font = UiKit.BoldFont;
                }
            };
            _queue.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                var row = _queue.Rows[e.RowIndex].DataBoundItem as NurseQueueRow;
                if (row == null) return;
                if (!row.PatientId.HasValue)
                {
                    MessageBox.Show(this, "Ce patient n'a pas encore de dossier : le secrétariat ou le médecin doit le créer à son arrivée.",
                        "Dossier patient", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Navigate("nursing.followup.view", row.PatientId.Value);
            };

            var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            split.Controls.Add(Box("Alertes urgentes (double-clic : suivi du patient)", _alerts), 0, 0);
            split.Controls.Add(Box("Patients du jour — salle d'attente en premier", _queue), 1, 0);

            Controls.Add(split);
            Controls.Add(kpis);
            Controls.Add(toolbar);
            Controls.Add(_banner);
        }

        private static Panel Box(string title, Control content)
        {
            var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 10, 0) };
            panel.Controls.Add(content);
            panel.Controls.Add(UiKit.Section(title));
            return panel;
        }

        private void Navigate(string permission, object parameter)
        {
            if (NavigationRequested != null)
                NavigationRequested(this, new ModuleNavigationEventArgs(permission, parameter));
        }

        private void Reload()
        {
            try
            {
                NurseDashboardData d = _service.GetDashboard(_session.UserId);
                _critical.Text = d.CriticalOpen.ToString();
                _high.Text = d.HighOpen.ToString();
                _new.Text = d.NewAlerts.ToString();
                _mine.Text = d.MyAlertsInProgress.ToString();
                _waiting.Text = d.WaitingForVitals.ToString();
                _measures.Text = d.MeasurementsToday + "  (" + d.PatientsMeasuredToday + " pat.)";

                _banner.Visible = d.CriticalOpen > 0;
                _banner.Text = "⚠  " + d.CriticalOpen + " alerte(s) CRITIQUE(S) en attente — cliquez pour les traiter";

                _alerts.DataSource = null;
                _alerts.DataSource = d.UrgentAlerts;
                _queue.DataSource = null;
                _queue.DataSource = d.Queue;
                _lastUpdate.Text = "Mis à jour à " + DateTime.Now.ToString("HH:mm:ss") + " — actualisation toutes les 30 s";
            }
            catch (Exception ex)
            {
                _refresh.Stop();
                UiKit.ShowError(this, ex);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _refresh.Stop();
                _refresh.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
