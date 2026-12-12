using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Linq;
using CabiNet.Data.Context;
using CabiNet.Models.DTOs;
using CabiNet.Models.Entities;

namespace CabiNet.Data.Repositories
{
    /// <summary>
    /// Accès aux données des patients pour le secrétariat (CRUD complet).
    /// Aucune règle métier ici : validations et autorisations sont dans
    /// PatientManagementService.
    /// </summary>
    public class PatientManagementRepository
    {
        private static readonly string[] BlockingStatuses = { "Scheduled", "Confirmed", "CheckedIn" };

        // ==========================================
        // LECTURE
        // ==========================================

        public List<PatientListRow> Search(string keyword, bool includeArchived)
        {
            using (var db = new CabiNetDbContext())
            {
                var query = db.Patients.AsNoTracking().AsQueryable();

                if (!includeArchived)
                    query = query.Where(p => p.IsActive);

                if (!string.IsNullOrWhiteSpace(keyword))
                {
                    keyword = keyword.Trim();
                    query = query.Where(p =>
                        p.FirstName.Contains(keyword) ||
                        p.LastName.Contains(keyword) ||
                        p.MedicalRecordNumber.Contains(keyword) ||
                        (p.Phone != null && p.Phone.Contains(keyword)) ||
                        (p.Email != null && p.Email.Contains(keyword)));
                }

                DateTime now = DateTime.Now;

                var rows = query
                    .OrderBy(p => p.LastName).ThenBy(p => p.FirstName)
                    .Take(500)
                    .Select(p => new PatientListRow
                    {
                        PatientId = p.PatientId,
                        MedicalRecordNumber = p.MedicalRecordNumber,
                        LastName = p.LastName,
                        FirstName = p.FirstName,
                        DateOfBirth = p.DateOfBirth,
                        Gender = p.Gender,
                        Phone = p.Phone,
                        Email = p.Email,
                        IsActive = p.IsActive,
                        CreatedAt = p.CreatedAt,
                        NextAppointment = db.Appointments
                            .Where(a => a.PatientId == p.PatientId &&
                                        a.AppointmentDate >= now &&
                                        (a.Status == "Scheduled" || a.Status == "Confirmed"))
                            .Min(a => (DateTime?)a.AppointmentDate),
                        LastVisit = db.Appointments
                            .Where(a => a.PatientId == p.PatientId && a.Status == "Completed")
                            .Max(a => (DateTime?)a.AppointmentDate)
                    })
                    .ToList();

                return rows;
            }
        }

        public Patient GetById(int patientId)
        {
            using (var db = new CabiNetDbContext())
            {
                return db.Patients.AsNoTracking().FirstOrDefault(p => p.PatientId == patientId);
            }
        }

        /// <summary>
        /// Recherche d'un doublon probable : même nom + prénom et
        /// (même date de naissance ou même téléphone).
        /// </summary>
        public Patient FindProbableDuplicate(
            string firstName, string lastName, DateTime? dateOfBirth,
            string phone, int? excludedPatientId)
        {
            using (var db = new CabiNetDbContext())
            {
                var candidates = db.Patients.AsNoTracking()
                    .Where(p => p.FirstName == firstName && p.LastName == lastName);

                if (excludedPatientId.HasValue)
                    candidates = candidates.Where(p => p.PatientId != excludedPatientId.Value);

                foreach (var p in candidates.ToList())
                {
                    bool sameBirth = dateOfBirth.HasValue && p.DateOfBirth.HasValue &&
                                     p.DateOfBirth.Value.Date == dateOfBirth.Value.Date;
                    bool samePhone = !string.IsNullOrWhiteSpace(phone) && p.Phone == phone;

                    if (sameBirth || samePhone)
                        return p;
                }

                return null;
            }
        }

        public bool MedicalRecordNumberExists(string number)
        {
            using (var db = new CabiNetDbContext())
            {
                return db.Patients.Any(p => p.MedicalRecordNumber == number);
            }
        }

        public int CountPatientsCreatedInYear(int year)
        {
            DateTime start = new DateTime(year, 1, 1);
            DateTime end = start.AddYears(1);

            using (var db = new CabiNetDbContext())
            {
                return db.Patients.Count(p => p.CreatedAt >= start && p.CreatedAt < end);
            }
        }

        public List<Appointment> GetFutureBlockingAppointments(int patientId)
        {
            DateTime now = DateTime.Now;
            using (var db = new CabiNetDbContext())
            {
                return db.Appointments.AsNoTracking()
                    .Where(a => a.PatientId == patientId &&
                                a.AppointmentDate >= now &&
                                BlockingStatuses.Contains(a.Status))
                    .OrderBy(a => a.AppointmentDate)
                    .ToList();
            }
        }

        public List<Appointment> GetAppointmentsForPatient(int patientId)
        {
            using (var db = new CabiNetDbContext())
            {
                return db.Appointments.AsNoTracking()
                    .Where(a => a.PatientId == patientId)
                    .OrderByDescending(a => a.AppointmentDate)
                    .Take(200)
                    .ToList();
            }
        }

        // ==========================================
        // ÉCRITURE
        // ==========================================

        public int Add(Patient patient)
        {
            using (var db = new CabiNetDbContext())
            {
                db.Patients.Add(patient);
                db.SaveChanges();
                return patient.PatientId;
            }
        }

        public void Update(Patient patient)
        {
            using (var db = new CabiNetDbContext())
            {
                var current = db.Patients.FirstOrDefault(p => p.PatientId == patient.PatientId);
                if (current == null)
                    throw new InvalidOperationException("Patient introuvable.");

                current.FirstName = patient.FirstName;
                current.LastName = patient.LastName;
                current.DateOfBirth = patient.DateOfBirth;
                current.Gender = patient.Gender;
                current.Phone = patient.Phone;
                current.Email = patient.Email;
                current.Address = patient.Address;
                current.EmergencyContactName = patient.EmergencyContactName;
                current.EmergencyContactPhone = patient.EmergencyContactPhone;
                current.UpdatedAt = DateTime.Now;
                db.SaveChanges();
            }
        }

        /// <summary>
        /// Archive (suppression logique) ou réactive un patient.
        /// Lors de l'archivage, ses rendez-vous futurs sont annulés dans
        /// la même transaction et tracés dans l'historique.
        /// SQL direct : IsActive / Status sont des colonnes à valeur par défaut
        /// côté SQL Server, ignorées par EF lors des mises à jour.
        /// </summary>
        public int SetActive(int patientId, bool isActive, int userId)
        {
            using (var db = new CabiNetDbContext())
            using (var tx = db.Database.BeginTransaction())
            {
                int updated = db.Database.ExecuteSqlCommand(
                    "UPDATE dbo.Patients SET IsActive = @p0, UpdatedAt = GETDATE() WHERE PatientId = @p1",
                    isActive, patientId);

                if (updated != 1)
                    throw new InvalidOperationException("Patient introuvable.");

                int cancelled = 0;

                if (!isActive)
                {
                    DateTime now = DateTime.Now;
                    var ids = db.Appointments
                        .Where(a => a.PatientId == patientId &&
                                    a.AppointmentDate >= now &&
                                    BlockingStatuses.Contains(a.Status))
                        .Select(a => a.AppointmentId)
                        .ToList();

                    foreach (int id in ids)
                    {
                        db.Database.ExecuteSqlCommand(
                            "UPDATE dbo.Appointments SET Status = 'Cancelled', UpdatedAt = GETDATE(), " +
                            "Notes = LEFT(ISNULL(Notes + ' | ', '') + @p0, 500) WHERE AppointmentId = @p1",
                            "Annulé : dossier patient archivé.", id);

                        db.AppointmentHistories.Add(new AppointmentHistory
                        {
                            AppointmentId = id,
                            Action = "Annulation",
                            Details = "Annulation automatique suite à l'archivage du dossier patient.",
                            ChangedByUserId = userId,
                            ChangedAt = DateTime.Now
                        });
                        cancelled++;
                    }

                    db.SaveChanges();
                }

                tx.Commit();
                return cancelled;
            }
        }
    }
}
