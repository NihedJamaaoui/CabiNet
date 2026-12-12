
using System;

namespace CabiNet.Models.Entities
{
    public class Consultation
    {
        public int ConsultationId { get; set; }

        public int PatientId { get; set; }

        public int DoctorId { get; set; }

        public int? SpecialtyId { get; set; }

        public int? AppointmentId { get; set; }

        public DateTime ConsultationDate { get; set; }

        public string Reason { get; set; }

        public string Symptoms { get; set; }

        public string Diagnosis { get; set; }

        public string Conclusion { get; set; }

        public string Status { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? CompletedAt { get; set; }
    }
}
