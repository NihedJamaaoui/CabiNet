using System;
using System.Collections.Generic;

namespace CabiNet.Models.DTOs
{
    // =====================================================================
    // DTOs DE L'ESPACE SOINS INFIRMIERS
    // =====================================================================

    /// <summary>Niveaux de vigilance utilisés pour colorer les constantes et les patients.</summary>
    public static class VitalLevel
    {
        public const string NoData = "Aucune donnée";
        public const string Normal = "Normal";
        public const string OutOfRange = "Hors seuil";
        public const string Critical = "Critique";
    }

    /// <summary>Dernière valeur connue d'une constante, comparée aux seuils configurés.</summary>
    public class VitalSignStatus
    {
        public int MeasurementTypeId { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string Unit { get; set; }
        public decimal? LastValue { get; set; }
        public DateTime? LastRecordedAt { get; set; }
        public decimal? PreviousValue { get; set; }
        public decimal? MinimumValue { get; set; }
        public decimal? MaximumValue { get; set; }
        public string Level { get; set; }

        public string ValueText
        {
            get { return LastValue.HasValue ? LastValue.Value.ToString("0.##") + " " + Unit : "—"; }
        }

        /// <summary>Flèche de tendance par rapport à la mesure précédente.</summary>
        public string Trend
        {
            get
            {
                if (!LastValue.HasValue || !PreviousValue.HasValue) return "";
                if (LastValue.Value > PreviousValue.Value) return "↑";
                if (LastValue.Value < PreviousValue.Value) return "↓";
                return "→";
            }
        }

        public string ReferenceText
        {
            get
            {
                if (MinimumValue.HasValue && MaximumValue.HasValue)
                    return "Seuils : " + MinimumValue.Value.ToString("0.##") + " – " + MaximumValue.Value.ToString("0.##");
                if (MinimumValue.HasValue)
                    return "Seuil min : " + MinimumValue.Value.ToString("0.##");
                if (MaximumValue.HasValue)
                    return "Seuil max : " + MaximumValue.Value.ToString("0.##");
                return "Aucun seuil configuré";
            }
        }
    }

    /// <summary>Saisie d'une constante dans le formulaire « Prise de constantes ».</summary>
    public class VitalInput
    {
        public int MeasurementTypeId { get; set; }
        public decimal Value { get; set; }
    }

    /// <summary>Résultat de l'enregistrement d'une série de constantes.</summary>
    public class VitalsRecordResult
    {
        public int SavedCount { get; set; }
        public int AlertsCreated { get; set; }
        public List<string> Errors { get; set; } = new List<string>();
    }

    /// <summary>Alerte médicale enrichie pour la vue infirmière.</summary>
    public class NurseAlertRow
    {
        public long MedicalAlertId { get; set; }
        public int PatientId { get; set; }
        public string PatientName { get; set; }
        public string MedicalRecordNumber { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Priority { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public int? ReviewedByUserId { get; set; }
        public string ReviewedByName { get; set; }

        public string PriorityLabel
        {
            get { return AlertLabels.Priority(Priority); }
        }

        public string StatusLabel
        {
            get { return AlertLabels.Status(Status); }
        }

        public string ElapsedText
        {
            get
            {
                TimeSpan span = DateTime.Now - CreatedAt;
                if (span.TotalMinutes < 1) return "à l'instant";
                if (span.TotalMinutes < 60) return "il y a " + (int)span.TotalMinutes + " min";
                if (span.TotalHours < 24) return "il y a " + (int)span.TotalHours + " h";
                return "il y a " + (int)span.TotalDays + " j";
            }
        }
    }

    /// <summary>Patient attendu ou présent au cabinet aujourd'hui (file de prise de constantes).</summary>
    public class NurseQueueRow
    {
        public int AppointmentId { get; set; }
        public int? PatientId { get; set; }
        public string PatientName { get; set; }
        public string MedicalRecordNumber { get; set; }
        public string DoctorName { get; set; }
        public DateTime AppointmentDate { get; set; }
        public string AppointmentStatus { get; set; }
        public bool VitalsTakenToday { get; set; }
        public string HighestOpenAlert { get; set; }

        public string StatusLabel
        {
            get { return DTOs.AppointmentStatus.ToFrench(AppointmentStatus); }
        }

        public string VitalsLabel
        {
            get { return VitalsTakenToday ? "✔ Prises" : "À prendre"; }
        }
    }

    public class NurseDashboardData
    {
        public int CriticalOpen { get; set; }
        public int HighOpen { get; set; }
        public int NewAlerts { get; set; }
        public int MyAlertsInProgress { get; set; }
        public int MeasurementsToday { get; set; }
        public int PatientsMeasuredToday { get; set; }
        public int WaitingForVitals { get; set; }
        public List<NurseAlertRow> UrgentAlerts { get; set; } = new List<NurseAlertRow>();
        public List<NurseQueueRow> Queue { get; set; } = new List<NurseQueueRow>();
    }

    /// <summary>Synthèse d'un patient suivi : identité + niveau de risque calculé.</summary>
    public class PatientFollowUpSummary
    {
        public int PatientId { get; set; }
        public string FullName { get; set; }
        public string MedicalRecordNumber { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string Gender { get; set; }
        public string Phone { get; set; }
        public string EmergencyContact { get; set; }
        public int OpenAlerts { get; set; }
        public string HighestOpenPriority { get; set; }
        public DateTime? LastMeasurementAt { get; set; }
        public int OutOfRangeVitals { get; set; }

        /// <summary>Stable / Surveillance / Élevé / Critique.</summary>
        public string RiskLevel { get; set; }

        public string AgeText
        {
            get { return DateOfBirth.HasValue ? PatientAge.Compute(DateOfBirth.Value) + " ans" : "âge inconnu"; }
        }
    }

    public class NursingNoteRow
    {
        public long NursingNoteId { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Category { get; set; }
        public string Content { get; set; }
        public bool IsHandover { get; set; }
        public string AuthorName { get; set; }

        public string HandoverLabel
        {
            get { return IsHandover ? "Transmission" : ""; }
        }
    }

    /// <summary>Patient trouvé dans la recherche de l'espace infirmier.</summary>
    public class NursePatientRow
    {
        public int PatientId { get; set; }
        public string FullName { get; set; }
        public string MedicalRecordNumber { get; set; }
        public string RiskLevel { get; set; }

        public override string ToString()
        {
            return FullName + "  (" + MedicalRecordNumber + ")";
        }
    }

    public static class AlertLabels
    {
        public static string Priority(string value)
        {
            switch (value)
            {
                case "Critical": return "Critique";
                case "High": return "Élevée";
                case "Medium": return "Moyenne";
                case "Low": return "Faible";
                default: return value ?? "";
            }
        }

        public static string Status(string value)
        {
            switch (value)
            {
                case "New": return "Nouvelle";
                case "Reviewed": return "Prise en charge";
                case "Resolved": return "Résolue";
                case "Closed": return "Clôturée";
                default: return value ?? "";
            }
        }

        public static int Rank(string priority)
        {
            switch (priority)
            {
                case "Critical": return 4;
                case "High": return 3;
                case "Medium": return 2;
                case "Low": return 1;
                default: return 0;
            }
        }
    }
}
