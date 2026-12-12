using System;

namespace CabiNet.Models.Entities
{
    /// <summary>MedicalAlertId et MeasurementId sont BIGINT dans SQL Server.</summary>
    public class MedicalAlert
    {
        public long MedicalAlertId { get; set; }
        public int PatientId { get; set; }
        public long? MeasurementId { get; set; }
        public int? AlertRuleId { get; set; }
        public int? MedicalAlertRuleGroupId { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Priority { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public int? ReviewedByUserId { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public int? ClosedByUserId { get; set; }
        public DateTime? ClosedAt { get; set; }
    }
}
