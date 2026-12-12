
using System;
using System.Collections.Generic;
using CabiNet.Data.Repositories;
using CabiNet.Models.Entities;

namespace CabiNet.Business.Services
{
    public class ConsultationService
    {
        private readonly ConsultationRepository _repository;
        private readonly PermissionAuthorizationService _authorization;

        public ConsultationService()
        {
            _repository = new ConsultationRepository();
            _authorization = new PermissionAuthorizationService();
        }

        // =========================================================
        // 1. Démarrer ou récupérer une consultation depuis un RDV
        // =========================================================
        public Consultation StartFromAppointment(
            int appointmentId,
            int doctorId)
        {
            RequireDoctor(doctorId);

            _authorization.EnsurePermission(
                doctorId, "consultations.create");

            _authorization.EnsurePermission(
                doctorId, "appointments.view");

            if (appointmentId <= 0)
                throw new ArgumentException(
                    "Identifiant du rendez-vous invalide.");

            return _repository.GetOrCreateFromAppointment(
                appointmentId, doctorId);
        }

        // =========================================================
        // 2. Liste des consultations du médecin
        // =========================================================

        public List<Consultation> GetForDoctor(
            int doctorId,
            DateTime day,
            string status,
            string keyword)
        {
            RequireDoctor(doctorId);

            _authorization.EnsurePermission(
                doctorId,
                "consultations.view");

            return _repository.GetForDoctor(
                doctorId,
                day.Date,
                day.Date.AddDays(1),
                status,
                keyword);
        }

        public List<Consultation> GetAllConsultations(
            int userId,
            DateTime day,
            string status,
            string keyword,
            int? doctorFilter,
            int? specialtyFilter)
        {
            RequireDoctor(userId);

            _authorization.EnsurePermission(
                userId,
                "consultations.view");

            _authorization.EnsurePermission(
                userId,
                "consultations.view.all");

            if (doctorFilter.HasValue && doctorFilter.Value <= 0)
                throw new ArgumentException("Filtre médecin invalide.");

            if (specialtyFilter.HasValue && specialtyFilter.Value <= 0)
                throw new ArgumentException("Filtre spécialité invalide.");

            return _repository.GetAllForAuthorizedUser(
                day.Date,
                day.Date.AddDays(1),
                status,
                keyword,
                doctorFilter,
                specialtyFilter);
        }

        public List<int> GetDoctorFilters(int userId)
        {
            RequireDoctor(userId);

            _authorization.EnsurePermission(
                userId,
                "consultations.view.all");

            return _repository.GetConsultationDoctorIds();
        }

        public List<int> GetSpecialtyFilters(int userId)
        {
            RequireDoctor(userId);

            _authorization.EnsurePermission(
                userId,
                "consultations.view.all");

            return _repository.GetConsultationSpecialtyIds();
        }


        // =========================================================
        // 3. Patients actifs
        // =========================================================
        public List<Patient> GetActivePatients(int doctorId)
        {
            RequireDoctor(doctorId);

            _authorization.EnsurePermission(
                doctorId, "consultations.view");

            return _repository.GetActivePatients();
        }

        // =========================================================
        // 4. Récupérer une consultation
        // =========================================================
        public Consultation GetById(int consultationId, int doctorId)
        {
            RequireDoctor(doctorId);

            _authorization.EnsurePermission(
                doctorId, "consultations.view");

            if (consultationId <= 0)
                throw new ArgumentException(
                    "Identifiant de consultation invalide.");

            var item = _repository.GetByIdForDoctor(
                consultationId, doctorId);

            if (item == null)
                throw new InvalidOperationException(
                    "Consultation introuvable.");

            return item;
        }

        // =========================================================
        // 5. Créer une consultation sans rendez-vous
        // =========================================================
        public int Create(Consultation item, int doctorId)
        {
            RequireDoctor(doctorId);

            _authorization.EnsurePermission(
                doctorId, "consultations.create");

            Validate(item);

            if (!_repository.PatientExistsAndIsActive(item.PatientId))
                throw new InvalidOperationException(
                    "Le patient sélectionné n'existe pas ou est inactif.");

            // Si un rendez-vous est fourni, vérifier son appartenance.
            if (item.AppointmentId.HasValue)
            {
                ValidateNewAppointment(item, doctorId);
            }

            item.DoctorId = doctorId;

            if (item.ConsultationDate == DateTime.MinValue)
                item.ConsultationDate = DateTime.Now;

            item.Status = "Draft";
            item.CreatedAt = DateTime.Now;
            item.CompletedAt = null;

            return _repository.Add(item);
        }

        // =========================================================
        // 6. Modifier un brouillon
        // =========================================================
        public void UpdateDraft(Consultation item, int doctorId)
        {
            RequireDoctor(doctorId);

            _authorization.EnsurePermission(
                doctorId, "consultations.edit");

            Validate(item);

            if (item.ConsultationId <= 0)
                throw new ArgumentException(
                    "Identifiant de consultation invalide.");

            var existing = _repository.GetByIdForDoctor(
                item.ConsultationId, doctorId);

            if (existing == null)
                throw new InvalidOperationException(
                    "Consultation introuvable.");

            if (existing.Status != "Draft")
                throw new InvalidOperationException(
                    "Seule une consultation en brouillon peut être modifiée.");

            // Les identifiants du patient et du rendez-vous sont immuables.
            if (existing.PatientId != item.PatientId ||
                existing.AppointmentId != item.AppointmentId)
            {
                throw new InvalidOperationException(
                    "Le patient et le rendez-vous ne peuvent pas être modifiés.");
            }

            if (!_repository.PatientExistsAndIsActive(existing.PatientId))
                throw new InvalidOperationException(
                    "Le patient est introuvable ou inactif.");

            // Ne pas revalider le statut du rendez-vous ici :
            // un brouillon déjà créé doit pouvoir être repris.
            item.DoctorId = doctorId;

            _repository.UpdateDraft(item, doctorId);
        }

        // =========================================================
        // 7. Terminer une consultation
        // =========================================================
        public void Complete(int consultationId, int doctorId)
        {
            RequireDoctor(doctorId);

            _authorization.EnsurePermission(
                doctorId, "consultations.complete");

            if (consultationId <= 0)
                throw new ArgumentException(
                    "Identifiant de consultation invalide.");

            var existing = _repository.GetByIdForDoctor(
                consultationId, doctorId);

            if (existing == null)
                throw new InvalidOperationException(
                    "Consultation introuvable.");

            if (existing.Status != "Draft")
                throw new InvalidOperationException(
                    "Cette consultation n'est plus en brouillon.");

            if (string.IsNullOrWhiteSpace(existing.Diagnosis))
                throw new InvalidOperationException(
                    "Saisissez le diagnostic avant de terminer la consultation.");

            _repository.Complete(consultationId, doctorId);
        }

        // =========================================================
        // 8. Vérifier un nouveau rendez-vous
        // =========================================================
        private void ValidateNewAppointment(
            Consultation item,
            int doctorId)
        {
            bool valid = _repository.AppointmentBelongsToDoctorAndPatient(
                item.AppointmentId.Value,
                doctorId,
                item.PatientId);

            if (!valid)
                throw new InvalidOperationException(
                    "Le rendez-vous ne correspond pas au médecin ou au patient, " +
                    "ou son statut ne permet pas de créer une consultation.");

            if (_repository.HasConsultationForAppointment(
                item.AppointmentId.Value, null))
            {
                throw new InvalidOperationException(
                    "Une consultation existe déjà pour ce rendez-vous.");
            }
        }

        // =========================================================
        // 9. Validation générale
        // =========================================================
        private static void Validate(Consultation item)
        {
            if (item == null)
                throw new ArgumentNullException("item");

            if (item.PatientId <= 0)
                throw new InvalidOperationException(
                    "Patient obligatoire.");

            if (string.IsNullOrWhiteSpace(item.Reason))
                throw new InvalidOperationException(
                    "Le motif de consultation est obligatoire.");

            if (item.Reason.Trim().Length > 500)
                throw new InvalidOperationException(
                    "Le motif ne doit pas dépasser 500 caractères.");
        }

        // =========================================================
        // 10. Vérification de la session
        // =========================================================
        private static void RequireDoctor(int doctorId)
        {
            if (doctorId <= 0)
                throw new ArgumentException(
                    "Session médecin invalide.");
        }

       
        // =========================================================
        // 12. CHARGER LES MÉDECINS POUR LE FILTRE
        // =========================================================
        public List<User> GetConsultationDoctors(int userId)
        {
            RequireDoctor(userId);

            _authorization.EnsurePermission(
                userId, "consultations.view.all");

            return _repository.GetConsultationDoctors();
        }

        // =========================================================
        // 13. CHARGER LES SPÉCIALITÉS POUR LE FILTRE
        // =========================================================
        public List<Specialty> GetConsultationSpecialties(int userId)
        {
            RequireDoctor(userId);

            _authorization.EnsurePermission(
                userId, "consultations.view.all");

            return _repository.GetConsultationSpecialties();
        }

        // =========================================================
        // 14. CONSULTER UNE CONSULTATION EN VUE GLOBALE
        // =========================================================
        public Consultation GetByIdGlobal(int consultationId, int userId)
        {
            RequireDoctor(userId);

            _authorization.EnsurePermission(
                userId, "consultations.view");

            _authorization.EnsurePermission(
                userId, "consultations.view.all");

            if (consultationId <= 0)
                throw new ArgumentException(
                    "Identifiant de consultation invalide.");

            var item = _repository.GetById(consultationId);

            if (item == null)
                throw new InvalidOperationException(
                    "Consultation introuvable.");

            return item;
        }

    }
}
