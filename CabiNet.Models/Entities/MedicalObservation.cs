using System;

namespace CabiNet.Models.Entities
{
    public class MedicalObservation
    {
        public int ObservationId { get; set; }
        public int PatientId { get; set; }
        public int? ConsultationId { get; set; }
        public int RecordedByUserId { get; set; }
        public string ObservationType { get; set; }
        public string Content { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsCorrection { get; set; }
        public int? CorrectsObservationId { get; set; }
    }
}
