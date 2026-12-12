using System;
using System.Drawing;
using System.Windows.Forms;
using CabiNet.Business.Services;
using CabiNet.Models;
using CabiNet.Models.DTOs;
using CabiNet.Presentation.Infrastructure;

namespace CabiNet.Presentation.Controls.Reception
{
    [ModulePage(
        "reception.dashboard.view",
        "Accueil secrétariat",
        "Vue d'ensemble de la journée : indicateurs, prochains rendez-vous et salle d'attente.",
        "Secrétariat")]
    public class ReceptionHomeControl : UserControl, INavigatingModule
    {
        private readonly UserSession _session;
        private readonly ReceptionAppointmentService _service = new ReceptionAppointmentService();
        private readonly Timer _refresh = new Timer { Interval = 60000 };

        private Label _total, _pending, _waiting, _done, _absent, _occupancy, _doctors, _patients;
        private readonly DataGridView _upcoming = UiKit.Grid();
        private readonly DataGridView _waitingRoom = UiKit.Grid();
        private readonly Label _lastUpdate = new Label();

        public event EventHandler<ModuleNavigationEventArgs> NavigationRequested;

        public ReceptionHomeControl(UserSession session)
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
            var toolbar = UiKit.Toolbar();
            var newAppointment = UiKit.Button("+ Nouveau rendez-vous", UiKit.ButtonKind.Primary);
            var newPatient = UiKit.Button("+ Nouveau patient");
            var refresh = UiKit.Button("↻ Actualiser", UiKit.ButtonKind.Secondary, 105);
            _lastUpdate.AutoSize = true;
            _lastUpdate.ForeColor = UiKit.Muted;
            _lastUpdate.Margin = new Padding(12, 13, 0, 0);
            toolbar.Controls.AddRange(new Control[] { newAppointment, newPatient, refresh, _lastUpdate });

            newAppointment.Visible = _session.HasPermission(ReceptionAppointmentService.PermissionManage);
            newPatient.Visible = _session.HasPermission(PatientManagementService.PermissionCreate);
            refresh.Click += (s, e) => Reload();
            newAppointment.Click += (s, e) =>
            {
                using (var f = new ReceptionAppointmentEditorForm(_session, null, null, null, null))
                    if (f.ShowDialog(this) == DialogResult.OK) Reload();
            };
            newPatient.Click += (s, e) =>
            {
                using (var f = new PatientEditorForm(_session, null))
                {
                    if (f.ShowDialog(this) == DialogResult.OK &&
                        UiKit.Confirm(this, "Dossier créé. Prendre un rendez-vous pour ce patient maintenant ?") &&
                        NavigationRequested != null)
                    {
                        NavigationRequested(this, new ModuleNavigationEventArgs("reception_appointments.view", f.SavedPatientId));
                    }
                }
            };

            var kpis = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 214,
                WrapContents = true,
                BackColor = Color.White,
                Padding = new Padding(0, 8, 0, 0)
            };
            kpis.Controls.Add(UiKit.KpiCard("Rendez-vous aujourd'hui", out _total, UiKit.Navy));
            kpis.Controls.Add(UiKit.KpiCard("Patients attendus", out _pending, UiKit.Info));
            kpis.Controls.Add(UiKit.KpiCard("En salle d'attente", out _waiting, UiKit.Warning));
            kpis.Controls.Add(UiKit.KpiCard("Consultations terminées", out _done, UiKit.Success));
            kpis.Controls.Add(UiKit.KpiCard("Absents / annulés", out _absent, UiKit.Danger));
            kpis.Controls.Add(UiKit.KpiCard("Taux d'occupation", out _occupancy, UiKit.Teal));
            kpis.Controls.Add(UiKit.KpiCard("Médecins disponibles", out _doctors, UiKit.Teal));
            kpis.Controls.Add(UiKit.KpiCard("Patients actifs", out _patients, UiKit.Navy));

            // Deux tableaux côte à côte.
            var split = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.White
            };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));

            _upcoming.Columns.Add(UiKit.Column("TimeRange", "Horaire", 16));
            _upcoming.Columns.Add(UiKit.Column("PatientName", "Patient", 30));
            _upcoming.Columns.Add(UiKit.Column("DoctorName", "Médecin", 20));
            _upcoming.Columns.Add(UiKit.Column("StatusLabel", "Statut", 16));
            _upcoming.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0 || _upcoming.Columns[e.ColumnIndex].Name != "StatusLabel") return;
                var row = _upcoming.Rows[e.RowIndex].DataBoundItem as ReceptionAppointmentRow;
                if (row != null) UiKit.ColorAppointmentStatus(e.CellStyle, row.Status);
            };

            _waitingRoom.Columns.Add(UiKit.Column("PatientName", "Patient", 34));
            _waitingRoom.Columns.Add(UiKit.Column("DoctorName", "Médecin", 22));
            _waitingRoom.Columns.Add(UiKit.Column("TimeRange", "RDV", 18));
            _waitingRoom.Columns.Add(UiKit.Column("WaitingText", "Attente", 14));
            _waitingRoom.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0 || _waitingRoom.Columns[e.ColumnIndex].Name != "WaitingText") return;
                var row = _waitingRoom.Rows[e.RowIndex].DataBoundItem as ReceptionAppointmentRow;
                if (row != null && row.UpdatedAt.HasValue && (DateTime.Now - row.UpdatedAt.Value).TotalMinutes > 30)
                {
                    e.CellStyle.ForeColor = UiKit.Danger;
                    e.CellStyle.Font = UiKit.BoldFont;
                }
            };

            var checkIn = UiKit.Button("Marquer l'arrivée du patient sélectionné", UiKit.ButtonKind.Success);
            checkIn.Dock = DockStyle.Bottom;
            checkIn.Visible = _session.HasPermission(ReceptionAppointmentService.PermissionManage);
            checkIn.Click += (s, e) =>
            {
                var row = _upcoming.CurrentRow == null ? null : _upcoming.CurrentRow.DataBoundItem as ReceptionAppointmentRow;
                if (row == null) return;
                try
                {
                    _service.CheckIn(_session.UserId, row.AppointmentId);
                    Reload();
                }
                catch (Exception ex)
                {
                    UiKit.ShowError(this, ex);
                }
            };

            split.Controls.Add(Box("Prochains rendez-vous du jour", _upcoming, checkIn), 0, 0);
            split.Controls.Add(Box("Salle d'attente (attente > 30 min en rouge)", _waitingRoom, null), 1, 0);

            Controls.Add(split);
            Controls.Add(kpis);
            Controls.Add(toolbar);
        }

        private static Panel Box(string title, Control content, Control bottom)
        {
            var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 10, 0), BackColor = Color.White };
            panel.Controls.Add(content);
            if (bottom != null) panel.Controls.Add(bottom);
            panel.Controls.Add(UiKit.Section(title));
            return panel;
        }

        private void Reload()
        {
            try
            {
                ReceptionDashboardData d = _service.GetDashboard(_session.UserId);
                _total.Text = d.TodayTotal.ToString();
                _pending.Text = d.TodayPending.ToString();
                _waiting.Text = d.TodayCheckedIn.ToString();
                _done.Text = d.TodayCompleted.ToString();
                _absent.Text = (d.TodayNoShow + d.TodayCancelled).ToString();
                _occupancy.Text = d.OccupancyRate + " %";
                _doctors.Text = d.AvailableDoctors.ToString();
                _patients.Text = d.ActivePatients + (d.NewPatientsThisMonth > 0 ? "  (+" + d.NewPatientsThisMonth + ")" : "");

                _upcoming.DataSource = null;
                _upcoming.DataSource = d.Upcoming;
                _waitingRoom.DataSource = null;
                _waitingRoom.DataSource = d.WaitingRoom;
                _lastUpdate.Text = "Mis à jour à " + DateTime.Now.ToString("HH:mm") + " — actualisation automatique chaque minute";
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
