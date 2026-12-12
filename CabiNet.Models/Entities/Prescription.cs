using System;

namespace CabiNet.Models.Entities
{
    public class Prescription
    {
        public int PrescriptionId { get; set; }
        public int PatientId { get; set; }
        public int ConsultationId { get; set; }
        public int DoctorId { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Status { get; set; }
        public string Instructions { get; set; }
    }
}
