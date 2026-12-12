using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using CabiNet.Data.Context;
using CabiNet.Models.Entities;

namespace CabiNet.Data.Repositories
{
    /// <summary>Recherche et rattachement d'un patient lors de son arrivée au cabinet.</summary>
    public class PatientReceptionRepository
    {
        public List<Patient> SearchPatients(string keyword)
        {
            using (var db = new CabiNetDbContext())
            {
                var q = db.Patients.AsNoTracking().Where(p => p.IsActive);
                if (!string.IsNullOrWhiteSpace(keyword))
                {
                    keyword = keyword.Trim();
                    q = q.Where(p => p.MedicalRecordNumber.Contains(keyword) ||
                        p.FirstName.Contains(keyword) || p.LastName.Contains(keyword) ||
                        (p.Phone != null && p.Phone.Contains(keyword)));
                }
                return q.OrderBy(p => p.LastName).ThenBy(p => p.FirstName).Take(100).ToList();
            }
        }

        public Appointment GetAppointment(int appointmentId, int doctorId)
        {
            using (var db = new CabiNetDbContext())
                return db.Appointments.AsNoTracking().FirstOrDefault(a =>
                    a.AppointmentId == appointmentId && a.DoctorId == doctorId);
        }

        /// <summary>Rattache un patient existant au rendez-vous dans une transaction.</summary>
        public void AttachExistingPatient(int appointmentId, int doctorId, int patientId)
        {
            using (var db = new CabiNetDbContext())
            using (var tx = db.Database.BeginTransaction())
            {
                var a = db.Appointments.FirstOrDefault(x => x.AppointmentId == appointmentId && x.DoctorId == doctorId);
                var p = db.Patients.FirstOrDefault(x => x.PatientId == patientId && x.IsActive);
                if (a == null) throw new InvalidOperationException("Rendez-vous introuvable pour ce médecin.");
                if (p == null) throw new InvalidOperationException("Patient introuvable ou dossier inactif.");
                if (a.Status != "CheckedIn") throw new InvalidOperationException("Le patient doit d'abord être marqué comme arrivé.");
                if (a.PatientId.HasValue && a.PatientId.Value != patientId)
                    throw new InvalidOperationException("Ce rendez-vous est déjà associé à un autre patient.");
                a.PatientId = p.PatientId;
                a.PatientNameSnapshot = p.LastName + " " + p.FirstName;
                a.PatientPhoneSnapshot = p.Phone;
                a.UpdatedAt = DateTime.Now;
                db.SaveChanges();
                tx.Commit();
            }
        }

        /// <summary>Crée le dossier seulement après identification physique, puis lie le rendez-vous.</summary>
        public int CreatePatientAndAttach(int appointmentId, int doctorId, int createdByUserId, Patient patient)
        {
            using (var db = new CabiNetDbContext())
            using (var tx = db.Database.BeginTransaction())
            {
                var a = db.Appointments.FirstOrDefault(x => x.AppointmentId == appointmentId && x.DoctorId == doctorId);
                if (a == null) throw new InvalidOperationException("Rendez-vous introuvable pour ce médecin.");
                if (a.Status != "CheckedIn") throw new InvalidOperationException("Le patient doit d'abord être marqué comme arrivé.");
                if (a.PatientId.HasValue) throw new InvalidOperationException("Ce rendez-vous possède déjà un dossier patient.");

                // Vérification anti-doublon prudente : téléphone + nom + prénom exacts.
                var phone = (patient.Phone ?? a.PatientPhoneSnapshot ?? "").Trim();
                Patient match = null;
                if (phone.Length > 0)
                {
                    match = db.Patients.FirstOrDefault(p => p.IsActive && p.Phone == phone &&
                        p.FirstName == patient.FirstName.Trim() && p.LastName == patient.LastName.Trim());
                }
                if (match != null)
                {
                    a.PatientId = match.PatientId;
                    a.PatientNameSnapshot = match.LastName + " " + match.FirstName;
                    a.PatientPhoneSnapshot = match.Phone;
                    a.UpdatedAt = DateTime.Now;
                    db.SaveChanges();
                    tx.Commit();
                    return match.PatientId;
                }

                patient.MedicalRecordNumber = "SC-" + Guid.NewGuid().ToString("N").Substring(0, 12).ToUpperInvariant();
                patient.CreatedByUserId = createdByUserId;
                patient.CreatedAt = DateTime.Now;
                patient.IsActive = true;
                patient.Phone = string.IsNullOrWhiteSpace(patient.Phone) ? a.PatientPhoneSnapshot : patient.Phone.Trim();
                db.Patients.Add(patient);
                db.SaveChanges();
                a.PatientId = patient.PatientId;
                a.PatientNameSnapshot = patient.LastName + " " + patient.FirstName;
                a.PatientPhoneSnapshot = patient.Phone;
                a.UpdatedAt = DateTime.Now;
                db.SaveChanges();
                tx.Commit();
                return patient.PatientId;
            }
        }
    }
}
