using System;
using System.Collections.Generic;
using CabiNet.Business.Services;
using CabiNet.Models.DTOs;
using CabiNet.Models.Entities;

namespace CabiNet.Presentation.Controllers
{
    /// <summary>Point d'entrée de la couche Présentation pour les mesures.</summary>
    public class MedicalMeasurementController
    {
        private readonly int _userId;
        private readonly MedicalStatisticsService _service;

        public MedicalMeasurementController(int userId)
        {
            if (userId <= 0)
                throw new ArgumentException("Session utilisateur invalide.");

            _userId = userId;
            _service = new MedicalStatisticsService();
        }

        public List<MeasurementType> LoadTypes()
        {
            return _service.GetActiveTypes(_userId);
        }

        public List<PatientMeasurementRow> LoadPatientMeasurements(
            int patientId, int? measurementTypeId)
        {
            return _service.GetPatientMeasurements(
                _userId, patientId, measurementTypeId);
        }

        public List<PatientMeasurementRow> LoadTrend(
            int patientId, int measurementTypeId)
        {
            return _service.GetTrend(_userId, patientId, measurementTypeId);
        }

        public long Add(
            int patientId, int measurementTypeId,
            decimal value, DateTime recordedAt, string notes)
        {
            return _service.AddMeasurement(
                _userId, patientId, measurementTypeId,
                value, recordedAt, notes);
        }
    }
}
