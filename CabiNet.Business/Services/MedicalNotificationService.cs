
using System;
using System.Collections.Generic;
using System.Linq;
using System.Data.Entity;
using CabiNet.Data.Context;
using CabiNet.Models.Entities;

namespace CabiNet.Business.Services
{
    public sealed class MedicalNotificationService
    {
        private readonly PermissionAuthorizationService _authorization =
            new PermissionAuthorizationService();

        public List<MedicalNotification> GetForUser(int userId)
        {
            if (userId <= 0)
                throw new ArgumentException("Utilisateur invalide.");

            _authorization.EnsurePermission(userId, "notifications.view");

            using (var db = new CabiNetDbContext())
            {
                return db.MedicalNotifications.AsNoTracking()
                    .Where(x => x.UserId == userId)
                    .OrderByDescending(x => x.CreatedAt)
                    .Take(200)
                    .ToList();
            }
        }

        public int CountUnread(int userId)
        {
            if (userId <= 0)
                throw new ArgumentException("Utilisateur invalide.");

            _authorization.EnsurePermission(userId, "notifications.view");

            using (var db = new CabiNetDbContext())
            {
                return db.MedicalNotifications.Count(
                    x => x.UserId == userId && !x.IsRead);
            }
        }

        public void MarkAsRead(int userId, long notificationId)
        {
            if (userId <= 0 || notificationId <= 0)
                throw new ArgumentException("Identifiants invalides.");

            _authorization.EnsurePermission(userId, "notifications.view");

            using (var db = new CabiNetDbContext())
            {
                var item = db.MedicalNotifications.FirstOrDefault(x =>
                    x.MedicalNotificationId == notificationId &&
                    x.UserId == userId);

                if (item == null) return;

                if (!item.IsRead)
                {
                    item.IsRead = true;
                    item.ReadAt = DateTime.Now;
                    db.SaveChanges();
                }
            }
        }

        public void MarkAllAsRead(int userId)
        {
            if (userId <= 0)
                throw new ArgumentException("Utilisateur invalide.");

            _authorization.EnsurePermission(userId, "notifications.view");

            using (var db = new CabiNetDbContext())
            {
                var items = db.MedicalNotifications
                    .Where(x => x.UserId == userId && !x.IsRead)
                    .ToList();

                foreach (var item in items)
                {
                    item.IsRead = true;
                    item.ReadAt = DateTime.Now;
                }

                db.SaveChanges();
            }
        }

        // Récupérer les détails d'une notification
        public MedicalAlertDetails GetDetails(int userId, long notificationId)
        {
            if (userId <= 0 || notificationId <= 0)
                throw new ArgumentException("Identifiants invalides.");

            _authorization.EnsurePermission(userId, "notifications.view");

            using (var db = new CabiNetDbContext())
            {
                var notification = db.MedicalNotifications.FirstOrDefault(x =>
                    x.MedicalNotificationId == notificationId &&
                    x.UserId == userId);

                if (notification == null)
                    return null;

                var alert = db.MedicalAlerts.AsNoTracking()
                    .FirstOrDefault(x =>
                        x.MedicalAlertId == notification.MedicalAlertId);

                if (alert == null)
                    return null;

                var patient = db.Patients.AsNoTracking()
                    .FirstOrDefault(x => x.PatientId == alert.PatientId);

                if (patient == null)
                    return null;

                MedicalMeasurement measurement = null;
                MeasurementType measurementType = null;

                if (alert.MeasurementId.HasValue)
                {
                    measurement = db.MedicalMeasurements.AsNoTracking()
                        .FirstOrDefault(x =>
                            x.MeasurementId == alert.MeasurementId.Value);

                    if (measurement != null)
                    {
                        measurementType = db.MeasurementTypes.AsNoTracking()
                            .FirstOrDefault(x =>
                                x.MeasurementTypeId ==
                                measurement.MeasurementTypeId);
                    }
                }

                if (!notification.IsRead)
                {
                    notification.IsRead = true;
                    notification.ReadAt = DateTime.Now;
                    db.SaveChanges();
                }

                return new MedicalAlertDetails
                {
                    NotificationId = notification.MedicalNotificationId,
                    AlertId = alert.MedicalAlertId,

                    PatientName = patient.FirstName + " " + patient.LastName,
                    MedicalRecordNumber = patient.MedicalRecordNumber,

                    AlertTitle = alert.Title,
                    Description = alert.Description,
                    Priority = alert.Priority,
                    Status = alert.Status,
                    AlertDate = alert.CreatedAt,

                    MeasurementName = measurementType == null
                        ? "Non disponible"
                        : measurementType.Name,

                    MeasurementValue = measurement == null
                        ? (decimal?)null
                        : measurement.MeasurementValue,

                    MeasurementUnit = measurement == null
                        ? ""
                        : measurement.UnitSnapshot,

                    MeasurementDate = measurement == null
                        ? (DateTime?)null
                        : measurement.RecordedAt
                };
            }
        }

        // Clôturer une alerte
        public void ResolveAlert(int userId, long notificationId)
        {
            if (userId <= 0 || notificationId <= 0)
                throw new ArgumentException("Identifiants invalides.");

            _authorization.EnsurePermission(userId, "medical_alerts.close");

            using (var db = new CabiNetDbContext())
            {
                var notification = db.MedicalNotifications.FirstOrDefault(x =>
                    x.MedicalNotificationId == notificationId &&
                    x.UserId == userId);

                if (notification == null)
                    throw new InvalidOperationException(
                        "Notification introuvable ou accès non autorisé.");

                var alert = db.MedicalAlerts.FirstOrDefault(x =>
                    x.MedicalAlertId == notification.MedicalAlertId);

                if (alert == null)
                    throw new InvalidOperationException("Alerte introuvable.");

                if (alert.Status == "Closed")
                    return;

                alert.Status = "Closed";
                alert.ClosedByUserId = userId;
                alert.ClosedAt = DateTime.Now;

                notification.IsRead = true;
                notification.ReadAt = DateTime.Now;

                db.SaveChanges();
            }
        }
    }
}
