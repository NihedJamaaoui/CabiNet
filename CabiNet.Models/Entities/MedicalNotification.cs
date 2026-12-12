using System;

namespace CabiNet.Models.Entities
{
    public class MedicalNotification
    {
        public long MedicalNotificationId { get; set; }
        public int UserId { get; set; }
        public long MedicalAlertId { get; set; }
        public string Title { get; set; }
        public string Message { get; set; }
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ReadAt { get; set; }
    }
}
