
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using CabiNet.Data.Context;
using CabiNet.Models.Entities;

namespace CabiNet.Data.Repositories
{
    public class ConsultationRepository
    {
        // =========================================================
        // 1. Récupérer ou créer une consultation depuis un rendez-vous
        // =========================================================
        public Consultation GetOrCreateFromAppointment(
            int appointmentId,
            int doctorId)
        {
            if (appointmentId <= 0)
                throw new ArgumentException(
                    "Identifiant du rendez-vous invalide.");

            if (doctorId <= 0)
                throw new ArgumentException(
                    "Identifiant du médecin invalide.");

            using (var db = new CabiNetDbContext())
            using (var transaction = db.Database.BeginTransaction(
                System.Data.IsolationLevel.Serializable))
            {
                var appointment = db.Appointments.FirstOrDefault(a =>
                    a.AppointmentId == appointmentId &&
                    a.DoctorId == doctorId);

                if (appointment == null)
                    throw new InvalidOperationException(
                        "Rendez-vous introuvable pour ce médecin.");

                if (!appointment.PatientId.HasValue)
                    throw new InvalidOperationException(
                        "Ce rendez-vous n'est pas associé à un patient.");

                int patientId = appointment.PatientId.Value;

                bool patientActive = db.Patients.Any(p =>
                    p.PatientId == patientId && p.IsActive);

                if (!patientActive)
                    throw new InvalidOperationException(
                        "Le patient est introuvable ou inactif.");

                // Récupérer une consultation existante avant
                // de vérifier le statut du rendez-vous.
                var existing = db.Consultations.FirstOrDefault(c =>
                    c.AppointmentId == appointmentId);

                if (existing != null)
                {
                    if (existing.DoctorId != doctorId ||
                        existing.PatientId != patientId)
                    {
                        throw new InvalidOperationException(
                            "La consultation existante ne correspond pas au rendez-vous.");
                    }

                    transaction.Commit();
                    return existing;
                }

                // Seuls les rendez-vous planifiés ou confirmés
                // permettent la création d'une nouvelle consultation.
                if (appointment.Status != "Scheduled" &&
                    appointment.Status != "Confirmed")
                {
                    throw new InvalidOperationException(
                        "Seuls les rendez-vous planifiés ou confirmés " +
                        "permettent de démarrer une nouvelle consultation.");
                }

                var doctorProfile = db.DoctorProfiles.FirstOrDefault(d =>
                    d.DoctorId == doctorId);

                if (doctorProfile == null)
                    throw new InvalidOperationException(
                        "Le profil professionnel du médecin est introuvable.");

                DateTime now = DateTime.Now;

                var consultation = new Consultation
                {
                    // ConsultationId n'est pas renseigné :
                    // SQL Server le génère automatiquement.
                    PatientId = patientId,
                    AppointmentId = appointmentId,
                    DoctorId = doctorId,
                    SpecialtyId = doctorProfile.SpecialtyId,
                    ConsultationDate = now,
                    Reason = appointment.Reason,
                    Symptoms = null,
                    Diagnosis = null,
                    Conclusion = null,
                    Status = "Draft",
                    CreatedAt = now,
                    CompletedAt = null
                };

                db.Consultations.Add(consultation);
                SaveChangesWithDetails(db);

                transaction.Commit();

                return consultation;
            }
        }

        // =========================================================
        // 2. Enregistrer avec détails d'erreur
        // =========================================================
        private static void SaveChangesWithDetails(
            CabiNetDbContext db)
        {
            try
            {
                db.SaveChanges();
            }
            catch (System.Data.Entity.Infrastructure.DbUpdateException ex)
            {
                Exception current = ex;
                string details = ex.Message;

                while (current.InnerException != null)
                {
                    current = current.InnerException;
                    details += Environment.NewLine + current.Message;
                }

                throw new InvalidOperationException(
                    "Erreur lors de l'enregistrement de la consultation : " +
                    details,
                    ex);
            }
        }

        // =========================================================
        // 3. Liste des consultations du médecin
        // =========================================================

        public List<Consultation> GetForDoctor(
            int doctorId,
            DateTime from,
            DateTime to,
            string status,
            string keyword)
        {
            return GetFiltered(
                doctorId,
                false,
                from,
                to,
                status,
                keyword,
                null,
                null);
        }

        // Vue globale réservée aux utilisateurs autorisés.
        public List<Consultation> GetAllForAuthorizedUser(
            DateTime from,
            DateTime to,
            string status,
            string keyword,
            int? doctorFilter,
            int? specialtyFilter)
        {
            return GetFiltered(
                0,
                true,
                from,
                to,
                status,
                keyword,
                doctorFilter,
                specialtyFilter);
        }

        private List<Consultation> GetFiltered(
            int doctorId,
            bool globalView,
            DateTime from,
            DateTime to,
            string status,
            string keyword,
            int? doctorFilter,
            int? specialtyFilter)
        {
            using (var db = new CabiNetDbContext())
            {
                var query = db.Consultations
                    .AsNoTracking()
                    .Where(c =>
                        c.ConsultationDate >= from &&
                        c.ConsultationDate < to);

                // Restriction obligatoire pour la vue personnelle.
                if (!globalView)
                    query = query.Where(c => c.DoctorId == doctorId);

                // Filtres facultatifs.
                if (doctorFilter.HasValue)
                    query = query.Where(c => c.DoctorId == doctorFilter.Value);

                if (specialtyFilter.HasValue)
                    query = query.Where(c => c.SpecialtyId == specialtyFilter.Value);

                if (!string.IsNullOrWhiteSpace(status) && status != "Tous")
                    query = query.Where(c => c.Status == status);

                if (!string.IsNullOrWhiteSpace(keyword))
                {
                    string search = keyword.Trim();

                    query = query.Where(c =>
                        (c.Reason != null && c.Reason.Contains(search)) ||
                        (c.Diagnosis != null && c.Diagnosis.Contains(search)) ||
                        (c.Symptoms != null && c.Symptoms.Contains(search)) ||
                        db.Patients.Any(p =>
                            p.PatientId == c.PatientId &&
                            (
                                (p.FirstName != null && p.FirstName.Contains(search)) ||
                                (p.LastName != null && p.LastName.Contains(search)) ||
                                (p.MedicalRecordNumber != null &&
                                 p.MedicalRecordNumber.Contains(search))
                            )
                        )
                    );
                }

                return query
                    .OrderByDescending(c => c.ConsultationDate)
                    .ToList();
            }
        }

        // Identifiants des médecins présents dans les consultations.
        public List<int> GetConsultationDoctorIds()
        {
            using (var db = new CabiNetDbContext())
            {
                return db.Consultations
                    .AsNoTracking()
                    .Select(c => c.DoctorId)
                    .Distinct()
                    .OrderBy(id => id)
                    .ToList();
            }
        }

        // Identifiants des spécialités présentes dans les consultations.
        public List<int> GetConsultationSpecialtyIds()
        {
            using (var db = new CabiNetDbContext())
            {
                return db.Consultations
                    .AsNoTracking()
                    .Where(c => c.SpecialtyId.HasValue)
                    .Select(c => c.SpecialtyId.Value)
                    .Distinct()
                    .OrderBy(id => id)
                    .ToList();
            }
        }

        // =========================================================
        // 4. Récupérer une consultation par médecin
        // =========================================================
        public Consultation GetByIdForDoctor(
            int id,
            int doctorId)
        {
            using (var db = new CabiNetDbContext())
            {
                return db.Consultations
                    .AsNoTracking()
                    .FirstOrDefault(c =>
                        c.ConsultationId == id &&
                        c.DoctorId == doctorId);
            }
        }

        // =========================================================
        // 5. Liste des patients actifs
        // =========================================================
        public List<Patient> GetActivePatients()
        {
            using (var db = new CabiNetDbContext())
            {
                return db.Patients
                    .AsNoTracking()
                    .Where(p => p.IsActive)
                    .OrderBy(p => p.LastName)
                    .ThenBy(p => p.FirstName)
                    .ToList();
            }
        }

        // =========================================================
        // 6. Vérifier l'existence du patient
        // =========================================================
        public bool PatientExistsAndIsActive(int patientId)
        {
            using (var db = new CabiNetDbContext())
            {
                return db.Patients.Any(p =>
                    p.PatientId == patientId &&
                    p.IsActive);
            }
        }

        // =========================================================
        // 7. Vérifier le rendez-vous
        // =========================================================
        public bool AppointmentBelongsToDoctorAndPatient(
            int appointmentId,
            int doctorId,
            int patientId)
        {
            using (var db = new CabiNetDbContext())
            {
                return db.Appointments.Any(a =>
                    a.AppointmentId == appointmentId &&
                    a.DoctorId == doctorId &&
                    a.PatientId == patientId &&
                    (a.Status == "Scheduled" ||
                     a.Status == "Confirmed"));
            }
        }

        // =========================================================
        // 8. Vérifier les consultations existantes
        // =========================================================
        public bool HasConsultationForAppointment(
            int appointmentId,
            int? excludedConsultationId)
        {
            using (var db = new CabiNetDbContext())
            {
                return db.Consultations.Any(c =>
                    c.AppointmentId == appointmentId &&
                    (!excludedConsultationId.HasValue ||
                     c.ConsultationId != excludedConsultationId.Value));
            }
        }

        // =========================================================
        // 9. Ajouter une consultation sans rendez-vous
        // =========================================================
        public int Add(Consultation item)
        {
            if (item == null)
                throw new ArgumentNullException("item");

            using (var db = new CabiNetDbContext())
            {
                // Laisser SQL Server générer l'identifiant.
                item.ConsultationId = 0;

                db.Consultations.Add(item);

                SaveChangesWithDetails(db);

                return item.ConsultationId;
            }
        }

        // =========================================================
        // 10. Modifier un brouillon
        // =========================================================
        public void UpdateDraft(
            Consultation item,
            int doctorId)
        {
            if (item == null)
                throw new ArgumentNullException("item");

            using (var db = new CabiNetDbContext())
            {
                var current = db.Consultations.FirstOrDefault(c =>
                    c.ConsultationId == item.ConsultationId &&
                    c.DoctorId == doctorId);

                if (current == null)
                    throw new InvalidOperationException(
                        "Consultation introuvable.");

                if (current.Status != "Draft")
                    throw new InvalidOperationException(
                        "Seule une consultation en brouillon peut être modifiée.");

                if (current.PatientId != item.PatientId ||
                    current.AppointmentId != item.AppointmentId)
                {
                    throw new InvalidOperationException(
                        "Le patient et le rendez-vous ne peuvent pas être modifiés.");
                }

                current.ConsultationDate = item.ConsultationDate;
                current.Reason = item.Reason;
                current.Symptoms = item.Symptoms;
                current.Diagnosis = item.Diagnosis;
                current.Conclusion = item.Conclusion;

                SaveChangesWithDetails(db);
            }
        }

        // =========================================================
        // 11. Terminer une consultation
        // =========================================================
        public void Complete(
            int consultationId,
            int doctorId)
        {
            using (var db = new CabiNetDbContext())
            {
                var current = db.Consultations.FirstOrDefault(c =>
                    c.ConsultationId == consultationId &&
                    c.DoctorId == doctorId);

                if (current == null)
                    throw new InvalidOperationException(
                        "Consultation introuvable.");

                if (current.Status != "Draft")
                    throw new InvalidOperationException(
                        "Cette consultation n'est plus en brouillon.");

                if (string.IsNullOrWhiteSpace(current.Diagnosis))
                    throw new InvalidOperationException(
                        "Le diagnostic est obligatoire.");

                current.Status = "Completed";
                current.CompletedAt = DateTime.Now;

                SaveChangesWithDetails(db);
            }
        }

        // =========================================================
        // 12. CONSULTATIONS : VUE GLOBALE
        // =========================================================
        public List<Consultation> GetAllConsultations(
            DateTime from,
            DateTime to,
            string status,
            string keyword,
            int? doctorId,
            int? specialtyId)
        {
            using (var db = new CabiNetDbContext())
            {
                var query = db.Consultations
                    .AsNoTracking()
                    .Where(c =>
                        c.ConsultationDate >= from &&
                        c.ConsultationDate < to);

                if (doctorId.HasValue)
                    query = query.Where(c => c.DoctorId == doctorId.Value);

                if (specialtyId.HasValue)
                    query = query.Where(c => c.SpecialtyId == specialtyId.Value);

                if (!string.IsNullOrWhiteSpace(status) && status != "Tous")
                    query = query.Where(c => c.Status == status);

                if (!string.IsNullOrWhiteSpace(keyword))
                {
                    string search = keyword.Trim();

                    query = query.Where(c =>
                        (c.Reason != null && c.Reason.Contains(search)) ||
                        (c.Diagnosis != null && c.Diagnosis.Contains(search)) ||
                        (c.Symptoms != null && c.Symptoms.Contains(search)) ||
                        db.Patients.Any(p =>
                            p.PatientId == c.PatientId &&
                            (
                                (p.FirstName != null && p.FirstName.Contains(search)) ||
                                (p.LastName != null && p.LastName.Contains(search)) ||
                                (p.MedicalRecordNumber != null &&
                                 p.MedicalRecordNumber.Contains(search))
                            )
                        ));
                }

                return query
                    .OrderByDescending(c => c.ConsultationDate)
                    .ToList();
            }
        }

        // =========================================================
        // 13. LISTE DES MÉDECINS AYANT UN PROFIL PROFESSIONNEL
        // =========================================================
        public List<User> GetConsultationDoctors()
        {
            using (var db = new CabiNetDbContext())
            {
                return (
                    from profile in db.DoctorProfiles
                    join user in db.Users
                        on profile.DoctorId equals user.UserId
                    where user.IsActive
                    orderby user.LastName, user.FirstName
                    select user
                ).AsNoTracking().ToList();
            }
        }

        // =========================================================
        // 14. LISTE DES SPÉCIALITÉS
        // =========================================================
        public List<Specialty> GetConsultationSpecialties()
        {
            using (var db = new CabiNetDbContext())
            {
                return db.Specialties
                    .AsNoTracking()
                    .Where(s => s.IsActive)
                    .OrderBy(s => s.Name)
                    .ToList();
            }
        }

        // =========================================================
        // 15. RÉCUPÉRER UNE CONSULTATION SANS FILTRE MÉDECIN
        // Réservé à la consultation globale autorisée.
        // =========================================================
        public Consultation GetById(int consultationId)
        {
            using (var db = new CabiNetDbContext())
            {
                return db.Consultations
                    .AsNoTracking()
                    .FirstOrDefault(c =>
                        c.ConsultationId == consultationId);
            }
        }

    }
}
