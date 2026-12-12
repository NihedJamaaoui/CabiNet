using System;
using CabiNet.Data.Repositories;
using CabiNet.Models.DTOs;

namespace CabiNet.Business.Services
{
    public class PatientMedicalRecordService
    {
        private readonly PatientMedicalRecordRepository _repository;
        private readonly PermissionAuthorizationService _authorization;

        public PatientMedicalRecordService()
        {
            _repository = new PatientMedicalRecordRepository();
            _authorization = new PermissionAuthorizationService();
        }

        public PatientMedicalRecordData OpenRecord(int patientId, int doctorId)
        {
            if (doctorId <= 0)
                throw new ArgumentException("Session médecin invalide.");

            if (patientId <= 0)
                throw new ArgumentException("Identifiant patient invalide.");

            _authorization.EnsurePermission(doctorId, "patients.view");

            // Enregistrer l'accès avant de retourner les données médicales.
            _repository.LogAccess(doctorId, patientId);

            return _repository.GetRecord(patientId);
        }
    }
}
