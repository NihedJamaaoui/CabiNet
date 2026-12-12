using System;

namespace CabiNet.Models.Entities
{
    /// <summary>Période d'indisponibilité d'un médecin (congé, formation, garde...).</summary>
    public class DoctorAbsence
    {
        public int DoctorAbsenceId { get; set; }
        public int DoctorId { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string Reason { get; set; }
        public int CreatedByUserId { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
