
using System;

namespace CabiNet.Models.Entities
{
    public class MedicalAlertDetails
    {
        public long NotificationId { get; set; }
        public long AlertId { get; set; }

        public string PatientName { get; set; }
        public string MedicalRecordNumber { get; set; }

        public string AlertTitle { get; set; }
        public string Description { get; set; }
        public string Priority { get; set; }
        public string Status { get; set; }

        public DateTime AlertDate { get; set; }

        public string MeasurementName { get; set; }
        public decimal? MeasurementValue { get; set; }
        public string MeasurementUnit { get; set; }
        public DateTime? MeasurementDate { get; set; }
    }
}
