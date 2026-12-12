
using System;
using System.Collections.Generic;
using System.Linq;
using CabiNet.Data.Repositories;
using CabiNet.Models.DTOs;
using CabiNet.Models.Entities;

namespace CabiNet.Business.Services
{
    /// <summary>
    /// Gère la logique métier des mesures médicales :
    /// consultation des types, historique, tendances et enregistrement.
    /// Les autorisations sont vérifiées avant chaque opération.
    /// </summary>
    public class MedicalStatisticsService
    {
        private readonly MedicalMeasurementRepository _repository;
        private readonly PermissionAuthorizationService _authorization;

        public MedicalStatisticsService()
        {
            _repository = new MedicalMeasurementRepository();
            _authorization = new PermissionAuthorizationService();
        }

        /// <summary>
        /// Retourne les types de mesures actifs.
        /// Permission nécessaire : measurements.view.
        /// </summary>
        public List<MeasurementType> GetActiveTypes(int userId)
        {
            EnsureUser(userId);
            _authorization.EnsurePermission(userId, "measurements.view");

            return _repository.GetActiveTypes();
        }

        /// <summary>
        /// Retourne les mesures d'un patient.
        /// Si measurementTypeId est renseigné, le résultat est filtré.
        /// </summary>
        public List<PatientMeasurementRow> GetPatientMeasurements(
            int userId,
            int patientId,
            int? measurementTypeId)
        {
            EnsureUser(userId);
            EnsurePatient(patientId);

            _authorization.EnsurePermission(userId, "measurements.view");

            var measurements = _repository.GetForPatient(
                patientId,
                measurementTypeId);

            return MapMeasurements(measurements);
        }

        /// <summary>
        /// Retourne l'historique chronologique d'un type de mesure.
        /// Les données sont triées de la plus ancienne à la plus récente
        /// pour permettre un affichage correct du graphique.
        /// </summary>
        public List<PatientMeasurementRow> GetTrend(
            int userId,
            int patientId,
            int measurementTypeId)
        {
            EnsureUser(userId);
            EnsurePatient(patientId);

            if (measurementTypeId <= 0)
                throw new ArgumentException("Type de mesure invalide.");

            _authorization.EnsurePermission(userId, "measurements.view");

            var measurements = _repository.GetHistory(
                patientId,
                measurementTypeId);

            return MapMeasurements(measurements)
                .OrderBy(x => x.RecordedAt)
                .ToList();
        }

        /// <summary>
        /// Enregistre une nouvelle mesure médicale.
        /// L'utilisateur connecté est automatiquement enregistré
        /// comme auteur de la mesure.
        /// </summary>
        public long AddMeasurement(
            int userId,
            int patientId,
            int measurementTypeId,
            decimal value,
            DateTime recordedAt,
            string notes)
        {
            EnsureUser(userId);
            EnsurePatient(patientId);

            if (measurementTypeId <= 0)
                throw new ArgumentException("Type de mesure invalide.");

            if (recordedAt == DateTime.MinValue)
                recordedAt = DateTime.Now;

            if (recordedAt > DateTime.Now)
                throw new InvalidOperationException(
                    "La date de la mesure ne peut pas être dans le futur.");

            _authorization.EnsurePermission(userId, "measurements.create");

            var measurement = new MedicalMeasurement
            {
                PatientId = patientId,
                MeasurementTypeId = measurementTypeId,
                RecordedByUserId = userId,
                MeasurementValue = value,
                RecordedAt = recordedAt,
                Notes = string.IsNullOrWhiteSpace(notes)
                    ? null
                    : notes.Trim(),

                // Une mesure peut être enregistrée directement
                // dans le dossier patient, sans consultation associée.
                ConsultationId = null
            };

            long measurementId = _repository.Add(measurement);

            // Détection automatique après confirmation de l'enregistrement.
            // Une erreur de notification ne doit pas annuler la mesure déjà enregistrée.
            try
            {
                new MedicalAlertDetectionService()
                    .EvaluateMeasurement(measurementId);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(
                    "Échec de la détection des alertes pour la mesure " +
                    measurementId + " : " + ex);
            }

            return measurementId;
        }

        /// <summary>
        /// Convertit les entités MedicalMeasurement en DTO
        /// utilisés par l'interface et le graphique.
        /// </summary>
        private List<PatientMeasurementRow> MapMeasurements(
            List<MedicalMeasurement> measurements)
        {
            if (measurements == null || measurements.Count == 0)
                return new List<PatientMeasurementRow>();

            // On récupère les noms des types pour éviter
            // d'effectuer une requête SQL pour chaque mesure.
            var types = _repository.GetActiveTypes()
                .ToDictionary(x => x.MeasurementTypeId, x => x.Name);

            return measurements.Select(m =>
            {
                string measurementName;

                if (!types.TryGetValue(m.MeasurementTypeId, out measurementName))
                    measurementName = "Mesure médicale";

                return new PatientMeasurementRow
                {
                    MeasurementId = m.MeasurementId,
                    RecordedAt = m.RecordedAt,
                    MeasurementName = measurementName,
                    Value = m.MeasurementValue,
                    Unit = m.UnitSnapshot,
                    Notes = m.Notes
                };
            }).ToList();
        }

        private void EnsureUser(int userId)
        {
            if (userId <= 0)
                throw new ArgumentException("Utilisateur connecté invalide.");
        }

        private void EnsurePatient(int patientId)
        {
            if (patientId <= 0)
                throw new ArgumentException("Identifiant patient invalide.");
        }
    }
}
