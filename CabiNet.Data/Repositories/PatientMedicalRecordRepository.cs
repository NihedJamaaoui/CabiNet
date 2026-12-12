
using System;
using System.Linq;
using System.Data.Entity.Infrastructure;
using System.Data.Entity.Validation;

using CabiNet.Data.Context;
using CabiNet.Models.DTOs;
using CabiNet.Models.Entities;

namespace CabiNet.Data.Repositories
{
    public class PatientMedicalRecordRepository
    {
        public PatientMedicalRecordData GetRecord(int patientId)
        {
            if (patientId <= 0)
                throw new ArgumentException("Identifiant patient invalide.");

            using (var db = new CabiNetDbContext())
            {
                var patient = db.Patients.FirstOrDefault(p =>
                    p.PatientId == patientId && p.IsActive);

                if (patient == null)
                    throw new InvalidOperationException(
                        "Dossier patient introuvable ou inactif.");

                var data = new PatientMedicalRecordData
                {
                    PatientId = patient.PatientId,
                    MedicalRecordNumber = patient.MedicalRecordNumber,
                    FirstName = patient.FirstName,
                    LastName = patient.LastName,
                    DateOfBirth = patient.DateOfBirth,
                    Gender = patient.Gender,
                    Phone = patient.Phone,
                    Email = patient.Email,
                    Address = patient.Address,
                    EmergencyContactName = patient.EmergencyContactName,
                    EmergencyContactPhone = patient.EmergencyContactPhone
                };

                // CONSULTATIONS
                data.Consultations = (
                    from c in db.Consultations
                    join u in db.Users on c.DoctorId equals u.UserId
                    join dp0 in db.DoctorProfiles
                        on c.DoctorId equals dp0.DoctorId into dpGroup
                    from dp in dpGroup.DefaultIfEmpty()
                    join sp0 in db.Specialties
                        on dp.SpecialtyId equals sp0.SpecialtyId into spGroup
                    from sp in spGroup.DefaultIfEmpty()
                    where c.PatientId == patientId
                    orderby c.ConsultationDate descending
                    select new PatientConsultationRow
                    {
                        ConsultationId = c.ConsultationId,
                        ConsultationDate = c.ConsultationDate,
                        DoctorName = u.FirstName + " " + u.LastName,
                        SpecialtyName = sp == null
                            ? "Non renseignée"
                            : sp.Name,
                        Reason = c.Reason,
                        Diagnosis = c.Diagnosis,
                        Status = c.Status,
                        AppointmentId = c.AppointmentId
                    }).ToList();

                // MESURES MÉDICALES
                data.Measurements = (
                    from m in db.MedicalMeasurements
                    join mt in db.MeasurementTypes
                        on m.MeasurementTypeId equals mt.MeasurementTypeId
                    where m.PatientId == patientId
                    orderby m.RecordedAt descending
                    select new PatientMeasurementRow
                    {
                        MeasurementId = m.MeasurementId,
                        RecordedAt = m.RecordedAt,
                        MeasurementName = mt.Name,
                        Value = m.MeasurementValue,
                        Unit = m.UnitSnapshot,
                        Notes = m.Notes
                    }).ToList();

                // ALERTES
                data.Alerts = db.MedicalAlerts
                    .Where(a => a.PatientId == patientId)
                    .OrderByDescending(a => a.CreatedAt)
                    .Select(a => new PatientAlertRow
                    {
                        MedicalAlertId = a.MedicalAlertId,
                        CreatedAt = a.CreatedAt,
                        Title = a.Title,
                        Description = a.Description,
                        Priority = a.Priority,
                        Status = a.Status
                    }).ToList();

                // OBSERVATIONS
                data.Observations = (
                    from o in db.MedicalObservations
                    join u in db.Users
                        on o.RecordedByUserId equals u.UserId
                    where o.PatientId == patientId
                    orderby o.CreatedAt descending
                    select new PatientObservationRow
                    {
                        ObservationId = o.ObservationId,
                        CreatedAt = o.CreatedAt,
                        Type = o.ObservationType,
                        Content = o.Content,
                        RecordedBy = u.FirstName + " " + u.LastName
                    }).ToList();

                // PRESCRIPTIONS
                var prescriptions = (
                    from p in db.Prescriptions
                    join u in db.Users on p.DoctorId equals u.UserId
                    where p.PatientId == patientId
                    orderby p.CreatedAt descending
                    select new PatientPrescriptionRow
                    {
                        PrescriptionId = p.PrescriptionId,
                        CreatedAt = p.CreatedAt,
                        DoctorName = u.FirstName + " " + u.LastName,
                        Status = p.Status,
                        Instructions = p.Instructions,
                        MedicationSummary = ""
                    }).ToList();

                foreach (var prescription in prescriptions)
                {
                    var items = (
                        from pi in db.PrescriptionItems
                        join med in db.Medications
                            on pi.MedicationId equals med.MedicationId
                        where pi.PrescriptionId ==
                              prescription.PrescriptionId
                        select med.Name + " (" +
                               pi.Dosage + ", " +
                               pi.Frequency + ")"
                    ).ToList();

                    prescription.MedicationSummary =
                        String.Join("; ", items);
                }

                data.Prescriptions = prescriptions;

                return data;
            }
        }

        // JOURNALISATION DES ACCÈS AU DOSSIER
        public void LogAccess(int userId, int patientId)
        {
            if (userId <= 0)
                throw new ArgumentException("Utilisateur invalide.");

            if (patientId <= 0)
                throw new ArgumentException("Patient invalide.");

            try
            {
                using (var db = new CabiNetDbContext())
                {
                    var log = new MedicalAccessLog
                    {
                        UserId = userId,
                        PatientId = patientId,

                        // Valeur autorisée par CK_MedicalAccessLogs_Type
                        AccessType = "View",

                        Reason = "Consultation du dossier patient depuis le module médecin.",
                        IsEmergencyAccess = false,
                        AccessedAt = DateTime.Now
                    };

                    db.MedicalAccessLogs.Add(log);
                    db.SaveChanges();
                }
            }
            catch (DbEntityValidationException ex)
            {
                string details = "";

                foreach (var entityError in ex.EntityValidationErrors)
                {
                    foreach (var error in entityError.ValidationErrors)
                    {
                        details += Environment.NewLine
                            + error.PropertyName
                            + " : "
                            + error.ErrorMessage;
                    }
                }

                throw new Exception(
                    "Erreur de validation du journal d'accès :" +
                    Environment.NewLine + details, ex);
            }
            catch (DbUpdateException ex)
            {
                string details = ex.ToString();

                if (ex.InnerException != null)
                    details = ex.InnerException.ToString();

                throw new Exception(
                    "Erreur SQL lors de l'enregistrement dans MedicalAccessLogs :" +
                    Environment.NewLine + details, ex);
            }
        }
    }
}
