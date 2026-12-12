using System;
using System.Collections.Generic;
using System.Linq;
using CabiNet.Data.Repositories;
using CabiNet.Models.DTOs;
using CabiNet.Models.Entities;

namespace CabiNet.Business.Services
{
    /// <summary>
    /// Espace soins infirmiers : suivi des patients, prise de constantes,
    /// notes de soins / transmissions et traitement des alertes.
    ///
    /// Valeur ajoutée :
    ///  - prise de plusieurs constantes en une fois, toutes horodatées
    ///    identiquement (permet aux règles combinées ET/OU de se déclencher) ;
    ///  - chaque constante est classée Normal / Hors seuil / Critique à partir
    ///    des règles configurées (AlertRules) — aucun seuil codé en dur ;
    ///  - niveau de risque du patient calculé (Stable, Surveillance, Élevé, Critique) ;
    ///  - détection automatique des alertes réutilisant le moteur existant ;
    ///  - clôture d'alerte tracée par une note de soins.
    /// </summary>
    public class NursingService
    {
        public const string PermissionDashboard = "nursing.dashboard.view";
        public const string PermissionFollowUp = "nursing.followup.view";
        public const string PermissionAlerts = "nursing.alerts.view";
        public const string PermissionNotes = "nursing_notes.create";
        public const string PermissionMeasureView = "measurements.view";
        public const string PermissionMeasureCreate = "measurements.create";
        public const string PermissionNotifications = "notifications.view";

        public static readonly string[] NoteCategories =
        {
            "Soin réalisé", "Observation", "Administration de traitement",
            "Éducation du patient", "Transmission", "Incident"
        };

        private readonly NursingRepository _repository = new NursingRepository();
        private readonly MedicalMeasurementRepository _measurements = new MedicalMeasurementRepository();
        private readonly MedicalAlertWorkflowService _workflow = new MedicalAlertWorkflowService();
        private readonly PermissionAuthorizationService _authorization = new PermissionAuthorizationService();

        // ==========================================
        // TABLEAU DE BORD
        // ==========================================

        public NurseDashboardData GetDashboard(int nurseId)
        {
            Require(nurseId, PermissionDashboard);

            var data = _repository.GetDashboardCounters(nurseId);
            data.UrgentAlerts = _repository.GetAlerts(true, null, null, 200)
                .Where(a => a.Priority == "Critical" || a.Priority == "High")
                .Take(15)
                .ToList();
            data.Queue = _repository.GetTodayQueue();
            data.WaitingForVitals = data.Queue.Count(q =>
                q.AppointmentStatus == AppointmentStatus.CheckedIn && !q.VitalsTakenToday);
            return data;
        }

        // ==========================================
        // SUIVI DES PATIENTS
        // ==========================================

        public List<NursePatientRow> SearchPatients(int nurseId, string keyword)
        {
            Require(nurseId, PermissionFollowUp);
            return _repository.SearchPatients(keyword);
        }

        public List<MeasurementType> GetMeasurementTypes(int nurseId)
        {
            Require(nurseId, PermissionMeasureView);
            return _repository.GetActiveTypes();
        }

        public List<AlertRule> GetActiveRules(int nurseId)
        {
            Require(nurseId, PermissionMeasureView);
            return _repository.GetActiveSingleRules();
        }

        /// <summary>Synthèse du patient + dernières constantes classées.</summary>
        public PatientFollowUpSummary GetFollowUp(int nurseId, int patientId, out List<VitalSignStatus> vitals)
        {
            Require(nurseId, PermissionFollowUp);
            Require(nurseId, PermissionMeasureView);

            var patient = _repository.GetPatient(patientId);
            if (patient == null)
                throw new InvalidOperationException("Patient introuvable ou dossier archivé.");

            var types = _repository.GetActiveTypes();
            var rules = _repository.GetActiveSingleRules();
            var recent = _repository.GetRecentMeasurements(patientId, 400);

            vitals = new List<VitalSignStatus>();
            foreach (var type in types)
            {
                var ofType = recent.Where(m => m.MeasurementTypeId == type.MeasurementTypeId).Take(2).ToList();
                var typeRules = rules.Where(r => r.MeasurementTypeId == type.MeasurementTypeId).ToList();

                var status = new VitalSignStatus
                {
                    MeasurementTypeId = type.MeasurementTypeId,
                    Code = type.Code,
                    Name = type.Name,
                    Unit = type.Unit,
                    LastValue = ofType.Count > 0 ? ofType[0].MeasurementValue : (decimal?)null,
                    LastRecordedAt = ofType.Count > 0 ? ofType[0].RecordedAt : (DateTime?)null,
                    PreviousValue = ofType.Count > 1 ? ofType[1].MeasurementValue : (decimal?)null,
                    MinimumValue = typeRules.Where(r => r.MinimumValue.HasValue).Select(r => r.MinimumValue).Max(),
                    MaximumValue = typeRules.Where(r => r.MaximumValue.HasValue).Select(r => r.MaximumValue).Min()
                };
                status.Level = status.LastValue.HasValue
                    ? Classify(typeRules, status.LastValue.Value)
                    : VitalLevel.NoData;
                vitals.Add(status);
            }

            var priorities = _repository.GetOpenAlertPriorities(patientId);
            int outOfRange = vitals.Count(v => v.Level == VitalLevel.OutOfRange || v.Level == VitalLevel.Critical);

            return new PatientFollowUpSummary
            {
                PatientId = patient.PatientId,
                FullName = (patient.LastName + " " + patient.FirstName).Trim(),
                MedicalRecordNumber = patient.MedicalRecordNumber,
                DateOfBirth = patient.DateOfBirth,
                Gender = patient.Gender,
                Phone = patient.Phone,
                EmergencyContact = string.IsNullOrWhiteSpace(patient.EmergencyContactName)
                    ? null : patient.EmergencyContactName + " (" + patient.EmergencyContactPhone + ")",
                OpenAlerts = priorities.Count,
                HighestOpenPriority = priorities.OrderByDescending(AlertLabels.Rank).FirstOrDefault(),
                LastMeasurementAt = recent.Count > 0 ? recent[0].RecordedAt : (DateTime?)null,
                OutOfRangeVitals = outOfRange,
                RiskLevel = NursingRepository.RiskFromPriorities(priorities, outOfRange)
            };
        }

        /// <summary>
        /// Classe une valeur selon les règles d'alerte simples de son type :
        /// Critique si une règle de priorité Critique est franchie,
        /// Hors seuil si une autre règle est franchie, sinon Normal.
        /// </summary>
        public static string Classify(IEnumerable<AlertRule> typeRules, decimal value)
        {
            bool outOfRange = false;
            foreach (var rule in typeRules)
            {
                bool below = rule.MinimumValue.HasValue && value < rule.MinimumValue.Value;
                bool above = rule.MaximumValue.HasValue && value > rule.MaximumValue.Value;
                if (!below && !above) continue;

                string p = (rule.Priority ?? "").Trim().ToLowerInvariant();
                if (p == "critical" || p == "critique" || p == "urgent")
                    return VitalLevel.Critical;
                outOfRange = true;
            }
            return outOfRange ? VitalLevel.OutOfRange : VitalLevel.Normal;
        }

        public List<PatientMeasurementRow> GetMeasurementHistory(int nurseId, int patientId, int? measurementTypeId)
        {
            Require(nurseId, PermissionMeasureView);
            return new MedicalStatisticsService().GetPatientMeasurements(nurseId, patientId, measurementTypeId);
        }

        public List<PatientMeasurementRow> GetTrend(int nurseId, int patientId, int measurementTypeId)
        {
            Require(nurseId, PermissionMeasureView);
            return new MedicalStatisticsService().GetTrend(nurseId, patientId, measurementTypeId);
        }

        /// <summary>
        /// Enregistre une série de constantes au même horodatage puis déclenche
        /// l'analyse des alertes pour chacune.
        /// </summary>
        public VitalsRecordResult RecordVitals(
            int nurseId, int patientId, List<VitalInput> inputs, DateTime recordedAt, string notes)
        {
            Require(nurseId, PermissionMeasureCreate);

            if (patientId <= 0) throw new ArgumentException("Patient invalide.");
            if (inputs == null || inputs.Count == 0)
                throw new ArgumentException("Saisissez au moins une constante.");
            if (inputs.GroupBy(i => i.MeasurementTypeId).Any(g => g.Count() > 1))
                throw new ArgumentException("Une même constante ne peut être saisie qu'une fois par série.");
            if (recordedAt > DateTime.Now.AddMinutes(5))
                throw new ArgumentException("L'heure de mesure ne peut pas être dans le futur.");
            if (recordedAt < DateTime.Now.AddDays(-7))
                throw new ArgumentException("Une saisie rétroactive de plus de 7 jours n'est pas autorisée.");
            if (inputs.Any(i => i.Value <= 0 || i.Value > 100000))
                throw new ArgumentException("Une des valeurs saisies est invalide.");

            notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
            if (notes != null && notes.Length > 500) notes = notes.Substring(0, 500);

            var result = new VitalsRecordResult();
            var detector = new MedicalAlertDetectionService();

            // On enregistre toutes les mesures avant d'évaluer les alertes : ainsi
            // une règle combinée (ex. FC élevée ET SpO2 basse) voit toute la série.
            var savedIds = new List<long>();
            foreach (var input in inputs)
            {
                try
                {
                    long id = _measurements.Add(new MedicalMeasurement
                    {
                        PatientId = patientId,
                        MeasurementTypeId = input.MeasurementTypeId,
                        RecordedByUserId = nurseId,
                        MeasurementValue = input.Value,
                        RecordedAt = recordedAt,
                        Notes = notes,
                        ConsultationId = null
                    });
                    _repository.SetMeasurementTime(id, recordedAt);
                    savedIds.Add(id);
                    result.SavedCount++;
                }
                catch (Exception ex)
                {
                    result.Errors.Add(ex.Message);
                }
            }

            foreach (long id in savedIds)
            {
                try
                {
                    result.AlertsCreated += detector.EvaluateMeasurement(id);
                }
                catch (Exception ex)
                {
                    result.Errors.Add("Analyse des alertes impossible : " + ex.Message);
                }
            }

            return result;
        }

        // ==========================================
        // NOTES DE SOINS / TRANSMISSIONS
        // ==========================================

        public List<NursingNoteRow> GetNotes(int nurseId, int patientId)
        {
            Require(nurseId, PermissionFollowUp);
            return _repository.GetNotes(patientId, 200);
        }

        public long AddNote(int nurseId, int patientId, string category, string content, bool isHandover)
        {
            Require(nurseId, PermissionNotes);

            if (_repository.GetPatient(patientId) == null)
                throw new InvalidOperationException("Patient introuvable ou dossier archivé.");
            if (!NoteCategories.Contains(category))
                throw new ArgumentException("Catégorie de note invalide.");
            if (string.IsNullOrWhiteSpace(content) || content.Trim().Length < 3)
                throw new ArgumentException("Le contenu de la note est obligatoire.");
            if (content.Trim().Length > 2000)
                throw new ArgumentException("La note ne doit pas dépasser 2000 caractères.");

            return _repository.AddNote(new NursingNote
            {
                PatientId = patientId,
                RecordedByUserId = nurseId,
                Category = category,
                Content = content.Trim(),
                IsHandover = isHandover || category == "Transmission",
                CreatedAt = DateTime.Now
            });
        }

        // ==========================================
        // ALERTES
        // ==========================================

        public List<NurseAlertRow> GetAlerts(int nurseId, bool openOnly, string priority, string keyword)
        {
            Require(nurseId, PermissionAlerts);
            return _repository.GetAlerts(openOnly, priority, keyword, 500);
        }

        public void TakeAlert(int nurseId, long alertId)
        {
            Require(nurseId, PermissionAlerts);
            _workflow.TakeOwnership(alertId, nurseId);
        }

        /// <summary>Clôture une alerte prise en charge ; le commentaire est conservé en note de soins.</summary>
        public void CloseAlert(int nurseId, NurseAlertRow alert, string comment)
        {
            Require(nurseId, PermissionAlerts);
            if (alert == null) throw new ArgumentNullException("alert");
            if (string.IsNullOrWhiteSpace(comment) || comment.Trim().Length < 5)
                throw new ArgumentException("Décrivez l'action réalisée avant de clôturer (5 caractères minimum).");

            _workflow.Close(alert.MedicalAlertId, nurseId);

            if (_authorization.HasPermission(nurseId, PermissionNotes))
            {
                string content = "Clôture de l'alerte « " + alert.Title + " » : " + comment.Trim();
                if (content.Length > 2000) content = content.Substring(0, 2000);
                _repository.AddNote(new NursingNote
                {
                    PatientId = alert.PatientId,
                    RecordedByUserId = nurseId,
                    Category = "Soin réalisé",
                    Content = content,
                    IsHandover = true,
                    CreatedAt = DateTime.Now
                });
            }
        }

        // ==========================================
        // NOTIFICATIONS TEMPS RÉEL
        // ==========================================

        public long GetLastNotificationId(int userId)
        {
            Require(userId, PermissionNotifications);
            return _repository.GetLastNotificationId(userId);
        }

        public List<NurseAlertRow> GetNewNotifications(int userId, long lastNotificationId)
        {
            Require(userId, PermissionNotifications);
            return _repository.GetUnreadNotificationsSince(userId, lastNotificationId);
        }

        private void Require(int userId, string permission)
        {
            if (userId <= 0) throw new ArgumentException("Session utilisateur invalide.");
            _authorization.EnsurePermission(userId, permission);
        }
    }
}
