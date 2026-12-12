using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using CabiNet.Data.Context;
using CabiNet.Models.Entities;

namespace CabiNet.Data.Repositories
{
    /// <summary>
    /// Accès aux mesures médicales et aux types de mesure.
    /// Aucune création ou modification du schéma SQL n'est effectuée ici.
    /// </summary>
    public class MedicalMeasurementRepository
    {
        public List<MeasurementType> GetActiveTypes()
        {
            using (var db = new CabiNetDbContext())
            {
                return db.MeasurementTypes
                    .AsNoTracking()
                    .Where(x => x.IsActive)
                    .OrderBy(x => x.Name)
                    .ToList();
            }
        }

        public List<MedicalMeasurement> GetForPatient(int patientId, int? measurementTypeId)
        {
            if (patientId <= 0)
                throw new ArgumentException("Identifiant patient invalide.");

            using (var db = new CabiNetDbContext())
            {
                var query = db.MedicalMeasurements
                    .AsNoTracking()
                    .Where(x => x.PatientId == patientId);

                if (measurementTypeId.HasValue && measurementTypeId.Value > 0)
                    query = query.Where(x => x.MeasurementTypeId == measurementTypeId.Value);

                return query.OrderByDescending(x => x.RecordedAt).ToList();
            }
        }

        public List<MedicalMeasurement> GetHistory(int patientId, int measurementTypeId)
        {
            if (patientId <= 0 || measurementTypeId <= 0)
                throw new ArgumentException("Patient ou type de mesure invalide.");

            using (var db = new CabiNetDbContext())
            {
                return db.MedicalMeasurements
                    .AsNoTracking()
                    .Where(x => x.PatientId == patientId &&
                                x.MeasurementTypeId == measurementTypeId)
                    .OrderBy(x => x.RecordedAt)
                    .ToList();
            }
        }

        public long Add(MedicalMeasurement measurement)
        {
            if (measurement == null)
                throw new ArgumentNullException("measurement");

            using (var db = new CabiNetDbContext())
            {
                bool patientExists = db.Patients.Any(x =>
                    x.PatientId == measurement.PatientId && x.IsActive);

                if (!patientExists)
                    throw new InvalidOperationException("Le patient est introuvable ou inactif.");

                bool userExists = db.Users.Any(x =>
                    x.UserId == measurement.RecordedByUserId && x.IsActive);

                if (!userExists)
                    throw new InvalidOperationException("L'utilisateur connecté est introuvable ou inactif.");

                var type = db.MeasurementTypes.FirstOrDefault(x =>
                    x.MeasurementTypeId == measurement.MeasurementTypeId && x.IsActive);

                if (type == null)
                    throw new InvalidOperationException("Le type de mesure est introuvable ou inactif.");

                // Si la mesure est liée à une consultation, celle-ci doit
                // appartenir au même patient.
                if (measurement.ConsultationId.HasValue)
                {
                    bool consultationExists = db.Consultations.Any(x =>
                        x.ConsultationId == measurement.ConsultationId.Value &&
                        x.PatientId == measurement.PatientId);

                    if (!consultationExists)
                        throw new InvalidOperationException(
                            "La consultation sélectionnée ne correspond pas à ce patient.");
                }

                // L'unité est figée au moment de l'enregistrement afin
                // de conserver l'historique même si le type évolue plus tard.
                measurement.UnitSnapshot = type.Unit;
                db.MedicalMeasurements.Add(measurement);
                db.SaveChanges();

                return measurement.MeasurementId;
            }
        }
    }
}
