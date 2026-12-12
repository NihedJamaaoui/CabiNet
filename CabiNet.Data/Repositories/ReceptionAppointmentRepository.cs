using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using CabiNet.Data.Context;
using CabiNet.Models.DTOs;
using CabiNet.Models.Entities;

namespace CabiNet.Data.Repositories
{
    /// <summary>
    /// Rendez-vous vus par le secrétariat : tous les médecins du cabinet.
    /// (Le AppointmentRepository existant reste limité au médecin connecté.)
    /// </summary>
    public class ReceptionAppointmentRepository
    {
        private static readonly string[] BlockingStatuses = { "Scheduled", "Confirmed", "CheckedIn" };

        // ==========================================
        // MÉDECINS
        // ==========================================

        /// <summary>
        /// Médecins actifs : rôle dont le nom évoque un médecin, ou utilisateur
        /// possédant un profil médecin (DoctorProfiles).
        /// </summary>
        public List<DoctorOption> GetDoctors()
        {
            using (var db = new CabiNetDbContext())
            {
                var doctors =
                    from u in db.Users
                    join r in db.Roles on u.RoleId equals r.RoleId
                    join dp in db.DoctorProfiles on u.UserId equals dp.DoctorId into profiles
                    from profile in profiles.DefaultIfEmpty()
                    join s in db.Specialties on profile.SpecialtyId equals (int?)s.SpecialtyId into specialties
                    from specialty in specialties.DefaultIfEmpty()
                    where u.IsActive &&
                          (r.RoleName.Contains("decin") || r.RoleName.Contains("édecin") ||
                           r.RoleName.Contains("doctor") || r.RoleName.Contains("Doctor") ||
                           profile != null)
                    orderby u.LastName, u.FirstName
                    select new DoctorOption
                    {
                        DoctorId = u.UserId,
                        FullName = u.FirstName + " " + u.LastName,
                        SpecialtyName = specialty == null ? null : specialty.Name,
                        IsAvailable = profile == null ? true : profile.IsAvailable
                    };

                return doctors.ToList();
            }
        }

        public bool IsActiveDoctor(int doctorId)
        {
            return GetDoctors().Any(d => d.DoctorId == doctorId);
        }

        // ==========================================
        // LECTURE DES RENDEZ-VOUS
        // ==========================================

        public List<ReceptionAppointmentRow> GetRange(
            DateTime rangeStart, DateTime rangeEnd, int? doctorId, string status, string keyword)
        {
            using (var db = new CabiNetDbContext())
            {
                var query =
                    from a in db.Appointments
                    join u in db.Users on a.DoctorId equals u.UserId
                    join p in db.Patients on a.PatientId equals (int?)p.PatientId into pj
                    from p in pj.DefaultIfEmpty()
                    where a.AppointmentDate >= rangeStart && a.AppointmentDate < rangeEnd
                    select new { a, u, p };

                if (doctorId.HasValue && doctorId.Value > 0)
                    query = query.Where(x => x.a.DoctorId == doctorId.Value);

                if (!string.IsNullOrWhiteSpace(status))
                    query = query.Where(x => x.a.Status == status);

                if (!string.IsNullOrWhiteSpace(keyword))
                {
                    keyword = keyword.Trim();
                    query = query.Where(x =>
                        x.a.PatientNameSnapshot.Contains(keyword) ||
                        (x.a.PatientPhoneSnapshot != null && x.a.PatientPhoneSnapshot.Contains(keyword)) ||
                        (x.a.Reason != null && x.a.Reason.Contains(keyword)) ||
                        (x.p != null && x.p.MedicalRecordNumber.Contains(keyword)));
                }

                return query
                    .OrderBy(x => x.a.AppointmentDate)
                    .Select(x => new ReceptionAppointmentRow
                    {
                        AppointmentId = x.a.AppointmentId,
                        PatientId = x.a.PatientId,
                        DoctorId = x.a.DoctorId,
                        DoctorName = "Dr " + x.u.LastName,
                        PatientName = x.a.PatientNameSnapshot,
                        PatientPhone = x.a.PatientPhoneSnapshot,
                        MedicalRecordNumber = x.p == null ? null : x.p.MedicalRecordNumber,
                        AppointmentDate = x.a.AppointmentDate,
                        DurationMinutes = x.a.DurationMinutes,
                        Reason = x.a.Reason,
                        Status = x.a.Status,
                        Notes = x.a.Notes,
                        UpdatedAt = x.a.UpdatedAt
                    })
                    .ToList();
            }
        }

        public Appointment GetById(int appointmentId)
        {
            using (var db = new CabiNetDbContext())
            {
                return db.Appointments.AsNoTracking().FirstOrDefault(a => a.AppointmentId == appointmentId);
            }
        }

        /// <summary>Rendez-vous qui bloquent l'agenda d'un médecin sur une période.</summary>
        public List<Appointment> GetBlockingForDoctor(int doctorId, DateTime rangeStart, DateTime rangeEnd)
        {
            using (var db = new CabiNetDbContext())
            {
                return db.Appointments.AsNoTracking()
                    .Where(a => a.DoctorId == doctorId &&
                                BlockingStatuses.Contains(a.Status) &&
                                a.AppointmentDate < rangeEnd &&
                                DbFunctions.AddMinutes(a.AppointmentDate, a.DurationMinutes) > rangeStart)
                    .OrderBy(a => a.AppointmentDate)
                    .ToList();
            }
        }

        public Appointment FindDoctorConflict(int doctorId, DateTime start, int duration, int? excludedId)
        {
            DateTime end = start.AddMinutes(duration);
            using (var db = new CabiNetDbContext())
            {
                return db.Appointments.AsNoTracking().FirstOrDefault(a =>
                    a.DoctorId == doctorId &&
                    (!excludedId.HasValue || a.AppointmentId != excludedId.Value) &&
                    BlockingStatuses.Contains(a.Status) &&
                    a.AppointmentDate < end &&
                    DbFunctions.AddMinutes(a.AppointmentDate, a.DurationMinutes) > start);
            }
        }

        /// <summary>Un patient ne peut pas avoir deux rendez-vous qui se chevauchent (tous médecins).</summary>
        public Appointment FindPatientConflict(int patientId, DateTime start, int duration, int? excludedId)
        {
            DateTime end = start.AddMinutes(duration);
            using (var db = new CabiNetDbContext())
            {
                return db.Appointments.AsNoTracking().FirstOrDefault(a =>
                    a.PatientId == patientId &&
                    (!excludedId.HasValue || a.AppointmentId != excludedId.Value) &&
                    BlockingStatuses.Contains(a.Status) &&
                    a.AppointmentDate < end &&
                    DbFunctions.AddMinutes(a.AppointmentDate, a.DurationMinutes) > start);
            }
        }

        public int CountPatientAppointmentsOnDay(int patientId, DateTime day, int? excludedId)
        {
            DateTime start = day.Date;
            DateTime end = start.AddDays(1);
            using (var db = new CabiNetDbContext())
            {
                return db.Appointments.Count(a =>
                    a.PatientId == patientId &&
                    (!excludedId.HasValue || a.AppointmentId != excludedId.Value) &&
                    BlockingStatuses.Contains(a.Status) &&
                    a.AppointmentDate >= start && a.AppointmentDate < end);
            }
        }

        public bool PatientIsActive(int patientId)
        {
            using (var db = new CabiNetDbContext())
            {
                return db.Patients.Any(p => p.PatientId == patientId && p.IsActive);
            }
        }

        public Patient GetPatient(int patientId)
        {
            using (var db = new CabiNetDbContext())
            {
                return db.Patients.AsNoTracking().FirstOrDefault(p => p.PatientId == patientId);
            }
        }

        // ==========================================
        // ÉCRITURE
        // ==========================================

        public int Add(Appointment appointment, string initialStatus, int userId, string historyDetails)
        {
            using (var db = new CabiNetDbContext())
            using (var tx = db.Database.BeginTransaction())
            {
                db.Appointments.Add(appointment);
                db.SaveChanges();

                // Status possède une valeur par défaut SQL ('Scheduled') : on la
                // force explicitement si le statut initial est différent.
                if (initialStatus != "Scheduled")
                {
                    db.Database.ExecuteSqlCommand(
                        "UPDATE dbo.Appointments SET Status = @p0 WHERE AppointmentId = @p1",
                        initialStatus, appointment.AppointmentId);
                }

                db.AppointmentHistories.Add(new AppointmentHistory
                {
                    AppointmentId = appointment.AppointmentId,
                    Action = "Création",
                    Details = historyDetails,
                    ChangedByUserId = userId,
                    ChangedAt = DateTime.Now
                });
                db.SaveChanges();
                tx.Commit();
                return appointment.AppointmentId;
            }
        }

        public void Update(Appointment appointment, int userId, string historyAction, string historyDetails)
        {
            using (var db = new CabiNetDbContext())
            using (var tx = db.Database.BeginTransaction())
            {
                var current = db.Appointments.FirstOrDefault(a => a.AppointmentId == appointment.AppointmentId);
                if (current == null)
                    throw new InvalidOperationException("Rendez-vous introuvable.");

                current.PatientId = appointment.PatientId;
                current.DoctorId = appointment.DoctorId;
                current.PatientNameSnapshot = appointment.PatientNameSnapshot;
                current.PatientPhoneSnapshot = appointment.PatientPhoneSnapshot;
                current.AppointmentDate = appointment.AppointmentDate;
                current.DurationMinutes = appointment.DurationMinutes;
                current.Reason = appointment.Reason;
                current.Notes = appointment.Notes;
                current.UpdatedAt = DateTime.Now;

                db.AppointmentHistories.Add(new AppointmentHistory
                {
                    AppointmentId = appointment.AppointmentId,
                    Action = historyAction,
                    Details = historyDetails,
                    ChangedByUserId = userId,
                    ChangedAt = DateTime.Now
                });

                db.SaveChanges();
                tx.Commit();
            }
        }

        public void UpdateStatus(int appointmentId, string newStatus, string appendNote, int userId, string historyDetails)
        {
            using (var db = new CabiNetDbContext())
            using (var tx = db.Database.BeginTransaction())
            {
                int updated;
                if (string.IsNullOrWhiteSpace(appendNote))
                {
                    updated = db.Database.ExecuteSqlCommand(
                        "UPDATE dbo.Appointments SET Status = @p0, UpdatedAt = GETDATE() WHERE AppointmentId = @p1",
                        newStatus, appointmentId);
                }
                else
                {
                    updated = db.Database.ExecuteSqlCommand(
                        "UPDATE dbo.Appointments SET Status = @p0, UpdatedAt = GETDATE(), " +
                        "Notes = LEFT(ISNULL(Notes + ' | ', '') + @p1, 500) WHERE AppointmentId = @p2",
                        newStatus, appendNote, appointmentId);
                }

                if (updated != 1)
                    throw new InvalidOperationException("Rendez-vous introuvable.");

                db.AppointmentHistories.Add(new AppointmentHistory
                {
                    AppointmentId = appointmentId,
                    Action = AppointmentStatus.ToFrench(newStatus),
                    Details = historyDetails,
                    ChangedByUserId = userId,
                    ChangedAt = DateTime.Now
                });
                db.SaveChanges();
                tx.Commit();
            }
        }

        public List<AppointmentHistoryRow> GetHistory(int appointmentId)
        {
            using (var db = new CabiNetDbContext())
            {
                return (from h in db.AppointmentHistories
                        join u in db.Users on h.ChangedByUserId equals u.UserId into uj
                        from u in uj.DefaultIfEmpty()
                        where h.AppointmentId == appointmentId
                        orderby h.ChangedAt descending
                        select new AppointmentHistoryRow
                        {
                            ChangedAt = h.ChangedAt,
                            Action = h.Action,
                            Details = h.Details,
                            ChangedBy = u == null ? "?" : u.FirstName + " " + u.LastName
                        }).ToList();
            }
        }

        // ==========================================
        // INDICATEURS
        // ==========================================

        public ReceptionDashboardData GetDashboardCounters(DateTime day)
        {
            DateTime start = day.Date;
            DateTime end = start.AddDays(1);
            DateTime monthStart = new DateTime(day.Year, day.Month, 1);
            int diff = ((int)start.DayOfWeek + 6) % 7;
            DateTime weekStart = start.AddDays(-diff);
            DateTime weekEnd = weekStart.AddDays(7);

            using (var db = new CabiNetDbContext())
            {
                var today = db.Appointments.AsNoTracking()
                    .Where(a => a.AppointmentDate >= start && a.AppointmentDate < end)
                    .Select(a => a.Status)
                    .ToList();

                return new ReceptionDashboardData
                {
                    TodayTotal = today.Count(s => s != "Cancelled"),
                    TodayPending = today.Count(s => s == "Scheduled" || s == "Confirmed"),
                    TodayCheckedIn = today.Count(s => s == "CheckedIn"),
                    TodayCompleted = today.Count(s => s == "Completed"),
                    TodayCancelled = today.Count(s => s == "Cancelled"),
                    TodayNoShow = today.Count(s => s == "NoShow"),
                    ActivePatients = db.Patients.Count(p => p.IsActive),
                    NewPatientsThisMonth = db.Patients.Count(p => p.CreatedAt >= monthStart),
                    WeekAppointments = db.Appointments.Count(a =>
                        a.AppointmentDate >= weekStart && a.AppointmentDate < weekEnd &&
                        a.Status != "Cancelled")
                };
            }
        }
    }
}
