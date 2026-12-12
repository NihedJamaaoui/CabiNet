using System;
using System.Collections.Generic;
using CabiNet.Business.Services;
using CabiNet.Data.Repositories;
using CabiNet.Models.Entities;

namespace CabiNet.Business.Services
{
    /// <summary>Règles métier et autorisations des rendez-vous du médecin connecté.</summary>
    public class AppointmentService
    {
        private readonly AppointmentRepository _repository;
        private readonly PermissionAuthorizationService _authorization;

        public AppointmentService()
        {
            _repository = new AppointmentRepository();
            _authorization = new PermissionAuthorizationService();
        }

        public List<Appointment> GetForDoctor(
            int doctorId, DateTime day, string status, string keyword)
        {
            RequireUser(doctorId);
            _authorization.EnsurePermission(doctorId, "appointments.view");
            return _repository.GetForDoctor(doctorId, day, status, keyword);
        }

        public int Create(Appointment appointment, int currentUserId)
        {
            RequireUser(currentUserId);
            _authorization.EnsurePermission(currentUserId, "appointments.create");
            Validate(appointment);

            appointment.DoctorId = currentUserId;
            appointment.CreatedByUserId = currentUserId;
            appointment.CreatedAt = DateTime.Now;
            appointment.Status = "Scheduled";
            appointment.UpdatedAt = null;

            ValidatePatient(appointment.PatientId);
            EnsureNoConflict(appointment, null);

            return _repository.Add(appointment);
        }

        public void Update(Appointment appointment, int currentUserId)
        {
            RequireUser(currentUserId);
            _authorization.EnsurePermission(currentUserId, "appointments.edit");
            Validate(appointment);

            var existing = _repository.GetByIdForDoctor(
                appointment.AppointmentId, currentUserId);

            if (existing == null)
                throw new InvalidOperationException("Rendez-vous introuvable.");

            if (existing.Status == "Cancelled" ||
                existing.Status == "Completed" ||
                existing.Status == "NoShow")
                throw new InvalidOperationException(
                    "Un rendez-vous annulé, terminé ou marqué absent ne peut plus être modifié.");

            appointment.DoctorId = currentUserId;
            appointment.Status = existing.Status;
            appointment.CreatedByUserId = existing.CreatedByUserId;
            appointment.CreatedAt = existing.CreatedAt;

            ValidatePatient(appointment.PatientId);
            EnsureNoConflict(appointment, appointment.AppointmentId);
            _repository.Update(appointment);
        }

        public void ChangeStatus(int appointmentId, int currentUserId, string newStatus)
        {
            RequireUser(currentUserId);
            if (newStatus == "Cancelled")
                _authorization.EnsurePermission(currentUserId, "appointments.cancel");
            else
                _authorization.EnsurePermission(currentUserId, "appointments.edit");

            var current = _repository.GetByIdForDoctor(appointmentId, currentUserId);
            if (current == null)
                throw new InvalidOperationException("Rendez-vous introuvable.");

            bool allowed =
                (current.Status == "Scheduled" &&
                    (newStatus == "Confirmed" || newStatus == "Cancelled" ||
                     newStatus == "NoShow" || newStatus == "CheckedIn")) ||
                (current.Status == "Confirmed" &&
                    (newStatus == "Cancelled" || newStatus == "NoShow" ||
                     newStatus == "CheckedIn")) ||
                (current.Status == "CheckedIn" &&
                    (newStatus == "Completed" || newStatus == "Cancelled"));

            if (!allowed)
                throw new InvalidOperationException(
                    "Cette transition de statut n'est pas autorisée.");

            _repository.UpdateStatus(appointmentId, currentUserId, newStatus);
        }

        private void EnsureNoConflict(Appointment appointment, int? excludedId)
        {
            if (_repository.HasTimeConflict(
                appointment.DoctorId, appointment.AppointmentDate,
                appointment.DurationMinutes, excludedId))
                throw new InvalidOperationException(
                    "Ce créneau chevauche un autre rendez-vous du médecin.");
        }

        private void ValidatePatient(int? patientId)
        {
            if (patientId.HasValue &&
                !_repository.PatientExistsAndIsActive(patientId.Value))
                throw new InvalidOperationException(
                    "Le patient indiqué n'existe pas ou son dossier est inactif.");
        }

        private static void Validate(Appointment appointment)
        {
            if (appointment == null)
                throw new ArgumentNullException("appointment");

            if (string.IsNullOrWhiteSpace(appointment.PatientNameSnapshot))
                throw new ArgumentException("Le nom du patient est obligatoire.");

            appointment.PatientNameSnapshot =
                appointment.PatientNameSnapshot.Trim();

            if (appointment.PatientNameSnapshot.Length > 201)
                throw new ArgumentException("Le nom du patient ne doit pas dépasser 201 caractères.");

            if (!string.IsNullOrWhiteSpace(appointment.PatientPhoneSnapshot) &&
                appointment.PatientPhoneSnapshot.Trim().Length > 30)
                throw new ArgumentException("Le téléphone ne doit pas dépasser 30 caractères.");

            if (appointment.DurationMinutes < 5 || appointment.DurationMinutes > 480)
                throw new ArgumentException("La durée doit être comprise entre 5 et 480 minutes.");

            if (appointment.AppointmentDate == DateTime.MinValue)
                throw new ArgumentException("La date du rendez-vous est invalide.");

            if (!string.IsNullOrWhiteSpace(appointment.Reason) &&
                appointment.Reason.Trim().Length > 500)
                throw new ArgumentException("Le motif ne doit pas dépasser 500 caractères.");

            if (!string.IsNullOrWhiteSpace(appointment.Notes) &&
                appointment.Notes.Trim().Length > 500)
                throw new ArgumentException("Les notes ne doivent pas dépasser 500 caractères.");

            appointment.PatientNameSnapshot = appointment.PatientNameSnapshot.Trim();
            appointment.PatientPhoneSnapshot =
                string.IsNullOrWhiteSpace(appointment.PatientPhoneSnapshot)
                    ? null : appointment.PatientPhoneSnapshot.Trim();
            appointment.Reason =
                string.IsNullOrWhiteSpace(appointment.Reason)
                    ? null : appointment.Reason.Trim();
            appointment.Notes =
                string.IsNullOrWhiteSpace(appointment.Notes)
                    ? null : appointment.Notes.Trim();
        }

        private static void RequireUser(int userId)
        {
            if (userId <= 0)
                throw new ArgumentException("Session utilisateur invalide.");
        }
    }
}
