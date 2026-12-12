using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using CabiNet.Data.Context;
using CabiNet.Models.Entities;

namespace CabiNet.Business.Services
{
    /// <summary>
    /// Moteur de règles explicites : seuils simples (AlertRules) et règles
    /// combinées AND/OR (MedicalAlertRuleGroups/Conditions).
    /// Aucun seuil clinique n'est codé en dur.
    /// </summary>
    public sealed class MedicalAlertDetectionService
    {
        public int EvaluateMeasurement(long measurementId)
        {
            if (measurementId <= 0)
                throw new ArgumentException("Identifiant de mesure invalide.");

            using (var db = new CabiNetDbContext())
            {
                var measurement = db.MedicalMeasurements.AsNoTracking()
                    .FirstOrDefault(x => x.MeasurementId == measurementId);
                if (measurement == null)
                    throw new InvalidOperationException("Mesure introuvable.");

                var type = db.MeasurementTypes.AsNoTracking()
                    .FirstOrDefault(x => x.MeasurementTypeId == measurement.MeasurementTypeId);
                if (type == null) return 0;

                int created = EvaluateSingleRules(db, measurement, type);
                created += EvaluateCombinedRules(db, measurement);
                return created;
            }
        }

        private int EvaluateSingleRules(CabiNetDbContext db,
            MedicalMeasurement measurement, MeasurementType type)
        {
            var rules = db.AlertRules.AsNoTracking()
                .Where(x => x.IsActive &&
                    x.MeasurementTypeId == measurement.MeasurementTypeId &&
                    (x.MinimumValue.HasValue || x.MaximumValue.HasValue))
                .ToList();

            int created = 0;
            foreach (var rule in rules)
            {
                bool below = rule.MinimumValue.HasValue &&
                             measurement.MeasurementValue < rule.MinimumValue.Value;
                bool above = rule.MaximumValue.HasValue &&
                             measurement.MeasurementValue > rule.MaximumValue.Value;
                if (!below && !above) continue;

                bool duplicate = db.MedicalAlerts.Any(x =>
                    x.MeasurementId == measurement.MeasurementId &&
                    x.AlertRuleId == rule.AlertRuleId);
                if (duplicate) continue;

                string direction = below ? "inférieure" : "supérieure";
                string limit = below
                    ? rule.MinimumValue.Value.ToString("0.###")
                    : rule.MaximumValue.Value.ToString("0.###");

                var alert = new MedicalAlert
                {
                    PatientId = measurement.PatientId,
                    MeasurementId = measurement.MeasurementId,
                    AlertRuleId = rule.AlertRuleId,
                    Title = String.IsNullOrWhiteSpace(rule.RuleName)
                        ? "Valeur hors seuil : " + type.Name : rule.RuleName,
                    Description = "Mesure « " + type.Name + " » : " +
                        measurement.MeasurementValue.ToString("0.###") + " " +
                        measurement.UnitSnapshot + ", valeur " + direction +
                        " au seuil configuré (" + limit + "). Vérification clinique requise ; ceci n'est pas un diagnostic.",
                    Priority = NormalizePriority(rule.Priority),
                    Status = "New",
                    CreatedAt = DateTime.Now
                };
                SaveAlertAndNotify(db, alert);
                created++;
            }
            return created;
        }

        private int EvaluateCombinedRules(CabiNetDbContext db,
            MedicalMeasurement trigger)
        {
            var groups = db.MedicalAlertRuleGroups.AsNoTracking()
                .Where(x => x.IsActive)
                .ToList();
            int created = 0;

            foreach (var group in groups)
            {
                var conditions = db.MedicalAlertRuleConditions.AsNoTracking()
                    .Where(x => x.MedicalAlertRuleGroupId == group.MedicalAlertRuleGroupId)
                    .ToList();

                // Une règle combinée doit contenir au moins deux conditions.
                if (conditions.Count < 2 ||
                    !conditions.Any(x => x.MeasurementTypeId == trigger.MeasurementTypeId))
                    continue;

                // Empêche de recréer la même alerte tant que l'ancienne est ouverte.
                bool openAlertExists = db.MedicalAlerts.Any(x =>
                    x.PatientId == trigger.PatientId &&
                    x.MedicalAlertRuleGroupId == group.MedicalAlertRuleGroupId &&
                    x.Status != "Resolved" && x.Status != "Closed");
                if (openAlertExists) continue;

                int window = group.WindowMinutes <= 0 ? 60 : Math.Min(group.WindowMinutes, 10080);
                DateTime from = trigger.RecordedAt.AddMinutes(-window);
                var details = new List<string>();
                int matched = 0;

                foreach (var condition in conditions)
                {
                    var latest = db.MedicalMeasurements.AsNoTracking()
                        .Where(x => x.PatientId == trigger.PatientId &&
                                    x.MeasurementTypeId == condition.MeasurementTypeId &&
                                    x.RecordedAt >= from &&
                                    x.RecordedAt <= trigger.RecordedAt)
                        .OrderByDescending(x => x.RecordedAt)
                        .ThenByDescending(x => x.MeasurementId)
                        .FirstOrDefault();

                    if (latest == null)
                    {
                        details.Add("Type " + condition.MeasurementTypeId + " : donnée absente/récente indisponible");
                        continue;
                    }

                    bool conditionMet = Compare(latest.MeasurementValue, condition);
                    if (conditionMet) matched++;

                    var mt = db.MeasurementTypes.AsNoTracking()
                        .FirstOrDefault(x => x.MeasurementTypeId == condition.MeasurementTypeId);
                    string name = mt == null ? "Mesure " + condition.MeasurementTypeId : mt.Name;
                    details.Add(name + " = " + latest.MeasurementValue.ToString("0.###") +
                        " " + latest.UnitSnapshot + " (" +
                        condition.ComparisonOperator + " " +
                        condition.ThresholdValue.ToString("0.###") +
                        (condition.UpperThresholdValue.HasValue
                            ? " - " + condition.UpperThresholdValue.Value.ToString("0.###") : "") + ")");
                }

                bool isAnd = String.Equals(group.LogicOperator, "AND", StringComparison.OrdinalIgnoreCase);
                bool triggered = isAnd ? matched == conditions.Count : matched > 0;
                if (!triggered) continue;

                var alert = new MedicalAlert
                {
                    PatientId = trigger.PatientId,
                    MeasurementId = trigger.MeasurementId,
                    AlertRuleId = null,
                    MedicalAlertRuleGroupId = group.MedicalAlertRuleGroupId,
                    Title = group.RuleName,
                    Description = "Règle combinée " + (isAnd ? "ET" : "OU") +
                        " déclenchée dans une fenêtre de " + window +
                        " minute(s). Conditions : " + String.Join(" ; ", details) +
                        ". Vérification clinique requise ; ceci n'est pas un diagnostic.",
                    Priority = NormalizePriority(group.Priority),
                    Status = "New",
                    CreatedAt = DateTime.Now
                };
                SaveAlertAndNotify(db, alert);
                created++;
            }
            return created;
        }

        private static bool Compare(decimal value, MedicalAlertRuleCondition c)
        {
            switch ((c.ComparisonOperator ?? "").Trim().ToUpperInvariant())
            {
                case "GT": return value > c.ThresholdValue;
                case "GE": return value >= c.ThresholdValue;
                case "LT": return value < c.ThresholdValue;
                case "LE": return value <= c.ThresholdValue;
                case "BETWEEN":
                    return c.UpperThresholdValue.HasValue &&
                           value >= c.ThresholdValue &&
                           value <= c.UpperThresholdValue.Value;
                default: return false;
            }
        }


        private static void SaveAlertAndNotify(
            CabiNetDbContext db, MedicalAlert alert)
        {
            // Enregistrer l'alerte.
            db.MedicalAlerts.Add(alert);
            db.SaveChanges();

            // Récupérer les informations du patient.
            var patient = db.Patients
                .AsNoTracking()
                .FirstOrDefault(p => p.PatientId == alert.PatientId);

            string patientName = patient == null
                ? "Patient inconnu"
                : ((patient.FirstName ?? "") + " " +
                   (patient.LastName ?? "")).Trim();

            if (string.IsNullOrWhiteSpace(patientName))
                patientName = "Patient inconnu";

            string recordNumber = patient == null ||
                string.IsNullOrWhiteSpace(patient.MedicalRecordNumber)
                ? "Numéro de dossier indisponible"
                : patient.MedicalRecordNumber;

            // Récupérer les médecins et infirmiers actifs.
            var recipients = (
                from user in db.Users
                join role in db.Roles
                    on user.RoleId equals role.RoleId
                where user.IsActive &&
                    (role.RoleName.ToLower().Contains("médecin") ||
                     role.RoleName.ToLower().Contains("medecin") ||
                     role.RoleName.ToLower().Contains("doctor") ||
                     // "infirm" couvre Infirmier, Infirmière, Infirmier(ère).
                     role.RoleName.ToLower().Contains("infirm") ||
                     role.RoleName.ToLower().Contains("nurse"))
                select user.UserId
            ).Distinct().ToList();

            // Créer une notification pour chaque destinataire.
            foreach (int userId in recipients)
            {
                db.MedicalNotifications.Add(new MedicalNotification
                {
                    UserId = userId,
                    MedicalAlertId = alert.MedicalAlertId,

                    Title = "Alerte médicale — " + patientName
                            + " — Dossier " + recordNumber,

                    Message = alert.Title + " | "
                              + alert.Description
                              + " | Priorité : " + alert.Priority,

                    IsRead = false,
                    CreatedAt = DateTime.Now
                });
            }

            db.SaveChanges();
        }


        private static string NormalizePriority(string value)
        {
            string p = (value ?? "").Trim().ToLowerInvariant();

            if (p == "critique" || p == "critical" || p == "urgent")
                return "Critical";

            if (p == "avertissement" || p == "warning" || p == "high")
                return "High";

            if (p == "moyen" || p == "medium")
                return "Medium";

            if (p == "faible" || p == "low" || p == "information")
                return "Low";

            return "Medium";
        }
    }
}
