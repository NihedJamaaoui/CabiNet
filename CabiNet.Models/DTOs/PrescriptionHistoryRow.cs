using System;

namespace CabiNet.Models.DTOs
{
    public class PrescriptionHistoryRow
    {
        public int PrescriptionId { get; set; }
        public int PatientId { get; set; }
        public int ConsultationId { get; set; }
        public int DoctorId { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Status { get; set; }
        public string Instructions { get; set; }
        public string PatientName { get; set; }
        public string MedicalRecordNumber { get; set; }
        public string DoctorName { get; set; }
        public int MedicationCount { get; set; }
    }
}
