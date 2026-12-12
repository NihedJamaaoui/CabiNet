using System;

namespace CabiNet.Models.Entities
{
    /// <summary>Rendez-vous. PatientId reste null tant que la personne n'est pas identifiée au cabinet.</summary>
    public class Appointment
    {
        public int AppointmentId { get; set; }
        public int? PatientId { get; set; }
        public int DoctorId { get; set; }
        public string PatientNameSnapshot { get; set; }
        public string PatientPhoneSnapshot { get; set; }
        public DateTime AppointmentDate { get; set; }
        public int DurationMinutes { get; set; }
        public string Reason { get; set; }
        public string Status { get; set; }
        public int CreatedByUserId { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string Notes { get; set; }
    }
}
