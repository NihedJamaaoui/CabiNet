using System;

namespace CabiNet.Models.Entities
{
    /// <summary>MeasurementId est BIGINT dans SQL Server : son type C# est long.</summary>
    public class MedicalMeasurement
    {
        public long MeasurementId { get; set; }
        public int PatientId { get; set; }
        public int? ConsultationId { get; set; }
        public int MeasurementTypeId { get; set; }
        public int RecordedByUserId { get; set; }
        public decimal MeasurementValue { get; set; }
        public string UnitSnapshot { get; set; }
        public DateTime RecordedAt { get; set; }
        public string Notes { get; set; }
    }
}
