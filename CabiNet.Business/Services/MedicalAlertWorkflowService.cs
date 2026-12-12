
using System;
using System.Collections.Generic;
using System.Linq;
using System.Data.Entity;
using CabiNet.Data.Context;
using CabiNet.Models.Entities;

namespace CabiNet.Business.Services
{
    public sealed class MedicalAlertWorkflowService
    {
        private readonly PermissionAuthorizationService _authorization =
            new PermissionAuthorizationService();

        // Consulter les alertes d'un patient
        public List<MedicalAlert> GetForPatient(int userId, int patientId)
        {
            if (userId <= 0)
                throw new ArgumentException("Utilisateur invalide.");

            if (patientId <= 0)
                throw new ArgumentException("Patient invalide.");

            _authorization.EnsurePermission(
                userId, "medical_alerts.view");

            using (var db = new CabiNetDbContext())
            {
                return db.MedicalAlerts
                    .AsNoTracking()
                    .Where(x => x.PatientId == patientId)
                    .OrderByDescending(x => x.CreatedAt)
                    .ToList();
            }
        }

        // 1. Prendre en charge une alerte
        public void TakeOwnership(long alertId, int userId)
        {
            if (alertId <= 0 || userId <= 0)
                throw new ArgumentException("Identifiants invalides.");

            _authorization.EnsurePermission(
                userId, "medical_alerts.review");

            using (var db = new CabiNetDbContext())
            {
                var alert = db.MedicalAlerts.FirstOrDefault(
                    x => x.MedicalAlertId == alertId);

                if (alert == null)
                    throw new InvalidOperationException(
                        "Alerte introuvable.");

                if (alert.Status == "Closed")
                    throw new InvalidOperationException(
                        "Cette alerte est déjà clôturée.");

                if (alert.Status == "Reviewed" &&
                    alert.ReviewedByUserId.HasValue &&
                    alert.ReviewedByUserId.Value != userId)
                {
                    throw new InvalidOperationException(
                        "Cette alerte est déjà prise en charge par un autre professionnel.");
                }

                if (alert.Status == "Reviewed" &&
                    alert.ReviewedByUserId == userId)
                {
                    throw new InvalidOperationException(
                        "Vous avez déjà pris en charge cette alerte.");
                }

                alert.Status = "Reviewed";
                alert.ReviewedByUserId = userId;
                alert.ReviewedAt = DateTime.Now;

                db.SaveChanges();
            }
        }

        // 2. Clôturer une alerte prise en charge
        public void Close(long alertId, int userId)
        {
            if (alertId <= 0 || userId <= 0)
                throw new ArgumentException("Identifiants invalides.");

            _authorization.EnsurePermission(
                userId, "medical_alerts.close");

            using (var db = new CabiNetDbContext())
            {
                var alert = db.MedicalAlerts.FirstOrDefault(
                    x => x.MedicalAlertId == alertId);

                if (alert == null)
                    throw new InvalidOperationException(
                        "Alerte introuvable.");

                if (alert.Status == "Closed")
                    throw new InvalidOperationException(
                        "Cette alerte est déjà clôturée.");

                if (alert.Status != "Reviewed")
                    throw new InvalidOperationException(
                        "Vous devez d'abord prendre en charge cette alerte.");

                if (alert.ReviewedByUserId != userId)
                    throw new InvalidOperationException(
                        "Seul le professionnel qui suit cette alerte peut la clôturer.");

                alert.Status = "Closed";
                alert.ClosedByUserId = userId;
                alert.ClosedAt = DateTime.Now;

                db.SaveChanges();
            }
        }
    }
}
