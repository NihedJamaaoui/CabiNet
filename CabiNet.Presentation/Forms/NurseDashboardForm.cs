using System;
using System.Collections.Generic;
using System.Linq;
using System.Media;
using System.Windows.Forms;
using CabiNet.Business.Services;
using CabiNet.Models;
using CabiNet.Models.DTOs;

namespace CabiNet.Presentation.Forms
{
    /// <summary>
    /// Espace Soins infirmiers.
    /// En plus des modules du menu, cet espace surveille en continu (toutes les
    /// 20 secondes) les nouvelles notifications d'alerte : dès qu'une alerte de
    /// priorité Critique ou Élevée arrive, une fenêtre d'alerte s'affiche avec
    /// un signal sonore, même si l'infirmière travaille sur un autre écran.
    /// </summary>
    public class NurseDashboardForm : RoleDashboardForm
    {
        public const string FollowUpPermission = "nursing.followup.view";
        public const string AlertsPermission = "nursing.alerts.view";

        private readonly NursingService _service = new NursingService();
        private readonly Timer _alertWatcher;
        private long _lastNotificationId;
        private bool _watching;

        public NurseDashboardForm(UserSession session)
            : base(session, "Espace Soins infirmiers")
        {
            _alertWatcher = new Timer { Interval = 20000 };
            _alertWatcher.Tick += AlertWatcher_Tick;

            if (session.HasPermission("notifications.view"))
            {
                try
                {
                    // On ne signale que les alertes arrivées après la connexion ;
                    // les plus anciennes sont visibles dans le module Alertes.
                    _lastNotificationId = _service.GetLastNotificationId(session.UserId);
                    _alertWatcher.Start();
                }
                catch
                {
                    // Surveillance indisponible : l'application reste utilisable.
                }
            }
        }

        private void AlertWatcher_Tick(object sender, EventArgs e)
        {
            if (_watching) return;
            _watching = true;

            try
            {
                List<NurseAlertRow> fresh = _service.GetNewNotifications(Session.UserId, _lastNotificationId);
                _lastNotificationId = Math.Max(_lastNotificationId, _service.GetLastNotificationId(Session.UserId));

                if (fresh.Count == 0) return;

                RefreshNotificationBadge();

                var urgent = fresh
                    .Where(a => a.Priority == "Critical" || a.Priority == "High")
                    .OrderByDescending(a => AlertLabels.Rank(a.Priority))
                    .ToList();

                if (urgent.Count == 0) return;

                if (urgent.Any(a => a.Priority == "Critical"))
                    SystemSounds.Hand.Play();
                else
                    SystemSounds.Exclamation.Play();

                using (var popup = new CriticalAlertPopupForm(urgent))
                {
                    if (popup.ShowDialog(this) == DialogResult.OK && popup.SelectedPatientId.HasValue)
                        OpenModuleByPermission(FollowUpPermission, popup.SelectedPatientId.Value);
                    else if (popup.OpenAlertsRequested)
                        OpenModuleByPermission(AlertsPermission, null);
                }
            }
            catch
            {
                // Erreur transitoire : nouvel essai au prochain cycle.
            }
            finally
            {
                _watching = false;
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _alertWatcher.Stop();
            _alertWatcher.Dispose();
            base.OnFormClosed(e);
        }
    }
}
