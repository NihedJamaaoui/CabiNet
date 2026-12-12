using System;

namespace CabiNet.Models.Entities
{
    /// <summary>Journal des actions sur un rendez-vous (création, report, annulation...).</summary>
    public class AppointmentHistory
    {
        public long AppointmentHistoryId { get; set; }
        public int AppointmentId { get; set; }
        public string Action { get; set; }
        public string Details { get; set; }
        public int ChangedByUserId { get; set; }
        public DateTime ChangedAt { get; set; }
    }
}
