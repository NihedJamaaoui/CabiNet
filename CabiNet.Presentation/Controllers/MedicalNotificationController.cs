
using System;
using System.Collections.Generic;
using CabiNet.Business.Services;
using CabiNet.Models.Entities;

namespace CabiNet.Presentation.Controllers
{
    public sealed class MedicalNotificationController
    {
        private readonly int _userId;
        private readonly MedicalNotificationService _service;

        public MedicalNotificationController(int userId)
        {
            if (userId <= 0)
                throw new ArgumentException("Session invalide.");

            _userId = userId;
            _service = new MedicalNotificationService();
        }

        public List<MedicalNotification> Load()
        {
            return _service.GetForUser(_userId);
        }

        public int CountUnread()
        {
            return _service.CountUnread(_userId);
        }

        public void MarkAsRead(long id)
        {
            _service.MarkAsRead(_userId, id);
        }

        public void MarkAllAsRead()
        {
            _service.MarkAllAsRead(_userId);
        }

        public MedicalAlertDetails GetDetails(long notificationId)
        {
            return _service.GetDetails(_userId, notificationId);
        }

        public void ResolveAlert(long notificationId)
        {
            _service.ResolveAlert(_userId, notificationId);
        }
    }
}
