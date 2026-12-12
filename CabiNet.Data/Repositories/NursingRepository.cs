using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using CabiNet.Data.Context;
using CabiNet.Models.DTOs;
using CabiNet.Models.Entities;

namespace CabiNet.Data.Repositories
{
    /// <summary>Lectures et écritures propres à l'espace soins infirmiers.</summary>
    public class NursingRepository
    {
        private static readonly string[] OpenAlertStatuses = { "New", "Reviewed" };

        // ==========================================
        // PATIENTS
        // ==========================================

        public List<NursePatientRow> SearchPatients(string keyword)
        {
            using (var db = new CabiNetDbContext())
            {
                var query = db.Patients.AsNoTracking().Where(p => p.IsActive);

                if (!string.IsNullOrWhiteSpace(keyword))
                {
                    keyword = keyword.Trim();
                    query = query.Where(p =>
                        p.FirstName.Contains(keyword) ||
                        p.LastName.Contains(keyword) ||
                        p.MedicalRecordNumber.Contains(keyword) ||
                        (p.Phone != null && p.Phone.Contains(keyword)));
                }

                var patients = query
                    .OrderBy(p => p.LastName).ThenBy(p => p.FirstName)
                    .Take(300)
                    .Select(p => new { p.PatientId, p.FirstName, p.LastName, p.MedicalRecordNumber })
                    .ToList();

                var priorities = LoadOpenPriorities(db, patients.Select(p => p.PatientId).ToList());

                return patients.Select(p => new NursePatientRow
                {
                    PatientId = p.PatientId,
                    FullName = (p.LastName + " " + p.FirstName).Trim(),
                    MedicalRecordNumber = p.MedicalRecordNumber,
                    RiskLevel = RiskFromPriorities(PrioritiesOf(priorities, p.PatientId), 0)
                }).ToList();
            }
        }

        /// <summary>Priorités des alertes ouvertes, regroupées par patient (une seule requête).</summary>
        private static Dictionary<int, List<string>> LoadOpenPriorities(CabiNetDbContext db, List<int> patientIds)
        {
            if (patientIds.Count == 0)
                return new Dictionary<int, List<string>>();

            return db.MedicalAlerts.AsNoTracking()
                .Where(a => patientIds.Contains(a.PatientId) && OpenAlertStatuses.Contains(a.Status))
                .Select(a => new { a.PatientId, a.Priority })
                .ToList()
                .GroupBy(a => a.PatientId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.Priority).ToList());
        }

        private static List<string> PrioritiesOf(Dictionary<int, List<string>> map, int? patientId)
        {
            List<string> list;
            if (patientId.HasValue && map.TryGetValue(patientId.Value, out list))
                return list;
            return new List<string>();
        }

        public Patient GetPatient(int patientId)
        {
            using (var db = new CabiNetDbContext())
            {
                return db.Patients.AsNoTracking().FirstOrDefault(p => p.PatientId == patientId && p.IsActive);
            }
        }

        public List<string> GetOpenAlertPriorities(int patientId)
        {
            using (var db = new CabiNetDbContext())
            {
                return db.MedicalAlerts.AsNoTracking()
                    .Where(a => a.PatientId == patientId && OpenAlertStatuses.Contains(a.Status))
                    .Select(a => a.Priority)
                    .ToList();
            }
        }

        // ==========================================
        // CONSTANTES
        // ==========================================

        public List<MeasurementType> GetActiveTypes()
        {
            using (var db = new CabiNetDbContext())
            {
                return db.MeasurementTypes.AsNoTracking()
                    .Where(t => t.IsActive)
                    .OrderBy(t => t.Name)
                    .ToList();
            }
        }

        public List<AlertRule> GetActiveSingleRules()
        {
            using (var db = new CabiNetDbContext())
            {
                return db.AlertRules.AsNoTracking().Where(r => r.IsActive).ToList();
            }
        }

        /// <summary>
        /// RecordedAt est mappée « générée par la base » dans le contexte EF :
        /// l'heure saisie est donc imposée ici après l'insertion.
        /// </summary>
        public void SetMeasurementTime(long measurementId, DateTime recordedAt)
        {
            using (var db = new CabiNetDbContext())
            {
                db.Database.ExecuteSqlCommand(
                    "UPDATE dbo.MedicalMeasurements SET RecordedAt = @p0 WHERE MeasurementId = @p1",
                    recordedAt, measurementId);
            }
        }

        public List<MedicalMeasurement> GetRecentMeasurements(int patientId, int take)
        {
            using (var db = new CabiNetDbContext())
            {
                return db.MedicalMeasurements.AsNoTracking()
                    .Where(m => m.PatientId == patientId)
                    .OrderByDescending(m => m.RecordedAt)
                    .ThenByDescending(m => m.MeasurementId)
                    .Take(take)
                    .ToList();
            }
        }

        // ==========================================
        // ALERTES
        // ==========================================

        public List<NurseAlertRow> GetAlerts(bool openOnly, string priority, string keyword, int take)
        {
            using (var db = new CabiNetDbContext())
            {
                var query =
                    from a in db.MedicalAlerts
                    join p in db.Patients on a.PatientId equals p.PatientId
                    join u in db.Users on a.ReviewedByUserId equals (int?)u.UserId into uj
                    from u in uj.DefaultIfEmpty()
                    select new { a, p, u };

                if (openOnly)
                    query = query.Where(x => OpenAlertStatuses.Contains(x.a.Status));

                if (!string.IsNullOrWhiteSpace(priority))
                    query = query.Where(x => x.a.Priority == priority);

                if (!string.IsNullOrWhiteSpace(keyword))
                {
                    keyword = keyword.Trim();
                    query = query.Where(x =>
                        x.p.FirstName.Contains(keyword) ||
                        x.p.LastName.Contains(keyword) ||
                        x.p.MedicalRecordNumber.Contains(keyword) ||
                        x.a.Title.Contains(keyword));
                }

                var rows = query
                    .OrderByDescending(x => x.a.CreatedAt)
                    .Take(take)
                    .Select(x => new NurseAlertRow
                    {
                        MedicalAlertId = x.a.MedicalAlertId,
                        PatientId = x.a.PatientId,
                        PatientName = x.p.LastName + " " + x.p.FirstName,
                        MedicalRecordNumber = x.p.MedicalRecordNumber,
                        Title = x.a.Title,
                        Description = x.a.Description,
                        Priority = x.a.Priority,
                        Status = x.a.Status,
                        CreatedAt = x.a.CreatedAt,
                        ReviewedByUserId = x.a.ReviewedByUserId,
                        ReviewedByName = x.u == null ? null : x.u.FirstName + " " + x.u.LastName
                    })
                    .ToList();

                // Tri clinique : priorité décroissante, puis plus récente.
                return rows
                    .OrderByDescending(r => AlertLabels.Rank(r.Priority))
                    .ThenByDescending(r => r.CreatedAt)
                    .ToList();
            }
        }

        /// <summary>Nouvelles notifications non lues d'un utilisateur, avec la priorité de l'alerte.</summary>
        public List<NurseAlertRow> GetUnreadNotificationsSince(int userId, long lastNotificationId)
        {
            using (var db = new CabiNetDbContext())
            {
                return (from n in db.MedicalNotifications
                        join a in db.MedicalAlerts on n.MedicalAlertId equals a.MedicalAlertId
                        join p in db.Patients on a.PatientId equals p.PatientId
                        where n.UserId == userId && !n.IsRead &&
                              n.MedicalNotificationId > lastNotificationId
                        orderby n.MedicalNotificationId
                        select new NurseAlertRow
                        {
                            MedicalAlertId = a.MedicalAlertId,
                            PatientId = p.PatientId,
                            PatientName = p.LastName + " " + p.FirstName,
                            MedicalRecordNumber = p.MedicalRecordNumber,
                            Title = a.Title,
                            Description = a.Description,
                            Priority = a.Priority,
                            Status = a.Status,
                            CreatedAt = n.CreatedAt
                        }).ToList();
            }
        }

        public long GetLastNotificationId(int userId)
        {
            using (var db = new CabiNetDbContext())
            {
                return db.MedicalNotifications
                    .Where(n => n.UserId == userId)
                    .Select(n => (long?)n.MedicalNotificationId)
                    .Max() ?? 0;
            }
        }

        public int CountUnreadNotifications(int userId)
        {
            using (var db = new CabiNetDbContext())
            {
                return db.MedicalNotifications.Count(n => n.UserId == userId && !n.IsRead);
            }
        }

        // ==========================================
        // TABLEAU DE BORD
        // ==========================================

        public NurseDashboardData GetDashboardCounters(int nurseId)
        {
            DateTime start = DateTime.Today;
            DateTime end = start.AddDays(1);

            using (var db = new CabiNetDbContext())
            {
                var open = db.MedicalAlerts.AsNoTracking()
                    .Where(a => OpenAlertStatuses.Contains(a.Status))
                    .Select(a => new { a.Priority, a.Status, a.ReviewedByUserId })
                    .ToList();

                var todayMeasures = db.MedicalMeasurements.AsNoTracking()
                    .Where(m => m.RecordedAt >= start && m.RecordedAt < end)
                    .Select(m => m.PatientId)
                    .ToList();

                return new NurseDashboardData
                {
                    CriticalOpen = open.Count(a => a.Priority == "Critical"),
                    HighOpen = open.Count(a => a.Priority == "High"),
                    NewAlerts = open.Count(a => a.Status == "New"),
                    MyAlertsInProgress = open.Count(a => a.Status == "Reviewed" && a.ReviewedByUserId == nurseId),
                    MeasurementsToday = todayMeasures.Count,
                    PatientsMeasuredToday = todayMeasures.Distinct().Count()
                };
            }
        }

        /// <summary>Patients attendus / présents aujourd'hui, avec l'état de leurs constantes.</summary>
        public List<NurseQueueRow> GetTodayQueue()
        {
            DateTime start = DateTime.Today;
            DateTime end = start.AddDays(1);

            using (var db = new CabiNetDbContext())
            {
                var rows = (from a in db.Appointments
                            join u in db.Users on a.DoctorId equals u.UserId
                            join p in db.Patients on a.PatientId equals (int?)p.PatientId into pj
                            from p in pj.DefaultIfEmpty()
                            where a.AppointmentDate >= start && a.AppointmentDate < end &&
                                  (a.Status == "Scheduled" || a.Status == "Confirmed" || a.Status == "CheckedIn")
                            orderby a.AppointmentDate
                            select new
                            {
                                a.AppointmentId,
                                a.PatientId,
                                a.PatientNameSnapshot,
                                Mrn = p == null ? null : p.MedicalRecordNumber,
                                Doctor = "Dr " + u.LastName,
                                a.AppointmentDate,
                                a.Status,
                                Vitals = a.PatientId != null && db.MedicalMeasurements.Any(m =>
                                    m.PatientId == a.PatientId && m.RecordedAt >= start && m.RecordedAt < end)
                            }).ToList();

                var priorities = LoadOpenPriorities(db,
                    rows.Where(r => r.PatientId.HasValue).Select(r => r.PatientId.Value).Distinct().ToList());

                // Les patients déjà arrivés en salle d'attente passent en premier.
                return rows
                    .OrderByDescending(r => r.Status == "CheckedIn")
                    .ThenBy(r => r.AppointmentDate)
                    .Select(r => new NurseQueueRow
                {
                    AppointmentId = r.AppointmentId,
                    PatientId = r.PatientId,
                    PatientName = r.PatientNameSnapshot,
                    MedicalRecordNumber = r.Mrn,
                    DoctorName = r.Doctor,
                    AppointmentDate = r.AppointmentDate,
                    AppointmentStatus = r.Status,
                    VitalsTakenToday = r.Vitals,
                    HighestOpenAlert = AlertLabels.Priority(
                        PrioritiesOf(priorities, r.PatientId).OrderByDescending(AlertLabels.Rank).FirstOrDefault())
                }).ToList();
            }
        }

        // ==========================================
        // NOTES DE SOINS
        // ==========================================

        public long AddNote(NursingNote note)
        {
            using (var db = new CabiNetDbContext())
            {
                db.NursingNotes.Add(note);
                db.SaveChanges();
                return note.NursingNoteId;
            }
        }

        public List<NursingNoteRow> GetNotes(int patientId, int take)
        {
            using (var db = new CabiNetDbContext())
            {
                return (from n in db.NursingNotes
                        join u in db.Users on n.RecordedByUserId equals u.UserId into uj
                        from u in uj.DefaultIfEmpty()
                        where n.PatientId == patientId
                        orderby n.CreatedAt descending
                        select new NursingNoteRow
                        {
                            NursingNoteId = n.NursingNoteId,
                            CreatedAt = n.CreatedAt,
                            Category = n.Category,
                            Content = n.Content,
                            IsHandover = n.IsHandover,
                            AuthorName = u == null ? "?" : u.FirstName + " " + u.LastName
                        }).Take(take).ToList();
            }
        }

        // ==========================================
        // UTILITAIRE
        // ==========================================

        /// <summary>
        /// Niveau de risque d'un patient à partir de ses alertes ouvertes
        /// et du nombre de constantes hors seuil.
        /// </summary>
        public static string RiskFromPriorities(List<string> openPriorities, int outOfRangeVitals)
        {
            int max = openPriorities == null || openPriorities.Count == 0
                ? 0 : openPriorities.Max(p => AlertLabels.Rank(p));

            if (max >= 4) return "Critique";
            if (max == 3) return "Élevé";
            if (max >= 1 || outOfRangeVitals > 0) return "Surveillance";
            return "Stable";
        }
    }
}
