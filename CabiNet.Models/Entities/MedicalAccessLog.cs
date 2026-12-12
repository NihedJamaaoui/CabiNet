using System;

namespace CabiNet.Models.Entities
{
    public class MedicalAccessLog
    {
        public long MedicalAccessLogId { get; set; }
        public int UserId { get; set; }
        public int PatientId { get; set; }
        public string AccessType { get; set; }
        public string Reason { get; set; }
        public bool IsEmergencyAccess { get; set; }
        public DateTime AccessedAt { get; set; }
    }
}
