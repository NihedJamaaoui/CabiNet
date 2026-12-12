using System;

namespace CabiNet.Models.Entities
{
    /// <summary>
    /// Plage de travail hebdomadaire d'un médecin (table DoctorWorkingHours).
    /// DayOfWeek : 1 = lundi ... 7 = dimanche (norme ISO).
    /// Un médecin peut avoir plusieurs plages le même jour (ex. matin / après-midi).
    /// </summary>
    public class DoctorWorkingHours
    {
        public int DoctorWorkingHoursId { get; set; }
        public int DoctorId { get; set; }
        public int DayOfWeek { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public int SlotMinutes { get; set; }
        public bool IsActive { get; set; }
    }
}
