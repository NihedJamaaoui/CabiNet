using System;
using System.Collections.Generic;
using System.Linq;
using CabiNet.Business.Services;
using CabiNet.Data.Repositories;
using CabiNet.Models.DTOs;
using CabiNet.Models.Entities;

namespace CabiNet.Business.Services
{
    public class PrescriptionService
    {
        private readonly PrescriptionRepository _repository = new PrescriptionRepository();
        private readonly PermissionAuthorizationService _authorization = new PermissionAuthorizationService();

        private static void RequireUser(int userId)
        {
            if (userId <= 0) throw new ArgumentException("Utilisateur invalide.");
        }

        public List<PrescriptionHistoryRow> GetHistory(
            int userId,
            string keyword,
            string status,
            int? patientId = null)
        {
            RequireUser(userId);
            _authorization.EnsurePermission(userId, "prescriptions.view");

            if (patientId.HasValue && patientId.Value <= 0)
                throw new ArgumentException("Patient invalide.");

            return _repository.GetHistory(userId, keyword, status, patientId);
        }

        public List<Patient> GetPatients(int userId)
        {
            RequireUser(userId);
            _authorization.EnsurePermission(userId, "prescriptions.create");
            return _repository.GetActivePatients();
        }

        public List<Consultation> GetCompletedConsultations(int userId, int patientId)
        {
            RequireUser(userId);
            _authorization.EnsurePermission(userId, "prescriptions.create");
            if (patientId <= 0) throw new ArgumentException("Patient invalide.");
            return _repository.GetCompletedConsultations(patientId, userId);
        }

        public List<Medication> GetMedications(int userId)
        {
            RequireUser(userId);
            _authorization.EnsurePermission(userId, "prescriptions.view");
            return _repository.GetMedications(false);
        }

        public List<Medication> GetMedicationCatalog(int userId)
        {
            RequireUser(userId);
            _authorization.EnsurePermission(userId, "prescriptions.medications.manage");
            return _repository.GetMedications(true);
        }

        public void AddMedication(int userId, Medication medication)
        {
            RequireUser(userId);
            _authorization.EnsurePermission(userId, "prescriptions.medications.manage");
            if (medication == null || string.IsNullOrWhiteSpace(medication.Name))
                throw new ArgumentException("Le nom du médicament est obligatoire.");
            medication.Name = medication.Name.Trim();
            medication.ActiveIngredient = Clean(medication.ActiveIngredient);
            medication.Form = Clean(medication.Form);
            medication.Strength = Clean(medication.Strength);
            _repository.AddMedication(medication);
        }

        public void SetMedicationActive(int userId, int medicationId, bool active)
        {
            RequireUser(userId);
            _authorization.EnsurePermission(userId, "prescriptions.medications.manage");
            _repository.SetMedicationActive(medicationId, active);
        }

        public int Create(int userId, int patientId, int consultationId,
            string instructions, IList<PrescriptionItem> items)
        {
            RequireUser(userId);
            _authorization.EnsurePermission(userId, "prescriptions.create");
            if (patientId <= 0 || consultationId <= 0)
                throw new ArgumentException("Sélectionnez un patient et une consultation terminée.");
            if (items == null || items.Count == 0)
                throw new ArgumentException("Ajoutez au moins un médicament à l'ordonnance.");

            foreach (var item in items)
            {
                if (item.MedicationId <= 0) throw new ArgumentException("Médicament invalide.");
                if (string.IsNullOrWhiteSpace(item.Dosage)) throw new ArgumentException("Le dosage est obligatoire.");
                if (string.IsNullOrWhiteSpace(item.Frequency)) throw new ArgumentException("La fréquence est obligatoire.");
                if (string.IsNullOrWhiteSpace(item.Duration)) throw new ArgumentException("La durée est obligatoire.");
                if (string.IsNullOrWhiteSpace(item.Quantity)) throw new ArgumentException("La quantité est obligatoire.");
                item.Dosage = item.Dosage.Trim();
                item.Frequency = item.Frequency.Trim();
                item.Duration = item.Duration.Trim();
                item.Quantity = item.Quantity.Trim();
                item.Instructions = Clean(item.Instructions);
            }

            var prescription = new Prescription
            {
                PatientId = patientId,
                ConsultationId = consultationId,
                DoctorId = userId,
                Instructions = Clean(instructions),
                Status = "Active",
                CreatedAt = DateTime.Now
            };
            return _repository.Create(prescription, items, userId);
        }

        public void Cancel(int userId, int prescriptionId, string reason)
        {
            RequireUser(userId);
            _authorization.EnsurePermission(userId, "prescriptions.cancel");
            if (prescriptionId <= 0) throw new ArgumentException("Ordonnance invalide.");
            if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5)
                throw new ArgumentException("Indiquez un motif d'annulation (5 caractères minimum).");
            _repository.Cancel(prescriptionId, userId, reason);
        }

        public PrescriptionHistoryRow GetHeader(int userId, int prescriptionId)
        {
            RequireUser(userId);
            _authorization.EnsurePermission(userId, "prescriptions.view");
            var header = _repository.GetHeader(prescriptionId, userId);
            if (header == null) throw new InvalidOperationException("Ordonnance introuvable.");
            return header;
        }

        public List<PrescriptionItem> GetItems(int userId, int prescriptionId)
        {
            RequireUser(userId);
            _authorization.EnsurePermission(userId, "prescriptions.view");
            GetHeader(userId, prescriptionId);
            return _repository.GetItems(prescriptionId);
        }

        public List<Medication> GetMedicationsForPrescription(int userId, int prescriptionId)
        {
            RequireUser(userId);
            _authorization.EnsurePermission(userId, "prescriptions.view");
            GetHeader(userId, prescriptionId);
            return _repository.GetMedicationsForPrescription(prescriptionId);
        }

        private static string Clean(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
