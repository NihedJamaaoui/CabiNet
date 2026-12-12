using System;
using CabiNet.Business.Services;
using CabiNet.Models.DTOs;

namespace CabiNet.Presentation.Controllers
{
    public class PatientMedicalRecordController
    {
        private readonly PatientMedicalRecordService _service;
        private readonly int _doctorId;

        public PatientMedicalRecordController(int doctorId)
        {
            if (doctorId <= 0)
                throw new ArgumentException("Session médecin invalide.");

            _doctorId = doctorId;
            _service = new PatientMedicalRecordService();
        }

        public PatientMedicalRecordData Open(int patientId)
        {
            return _service.OpenRecord(patientId, _doctorId);
        }
    }
}
