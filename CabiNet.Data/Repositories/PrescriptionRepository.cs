using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using CabiNet.Data.Context;
using CabiNet.Models.DTOs;
using CabiNet.Models.Entities;

namespace CabiNet.Data.Repositories
{
    public class PrescriptionRepository
    {
        public List<PrescriptionHistoryRow> GetHistory(
            int doctorId,
            string keyword,
            string status,
            int? patientId = null)
        {
            using (var db = new CabiNetDbContext())
            {
                var q = from p in db.Prescriptions
                        join patient in db.Patients on p.PatientId equals patient.PatientId
                        join doctor in db.Users on p.DoctorId equals doctor.UserId
                        where p.DoctorId == doctorId
                        select new PrescriptionHistoryRow
                        {
                            PrescriptionId = p.PrescriptionId,
                            PatientId = p.PatientId,
                            ConsultationId = p.ConsultationId,
                            DoctorId = p.DoctorId,
                            CreatedAt = p.CreatedAt,
                            Status = p.Status,
                            Instructions = p.Instructions,
                            PatientName = patient.FirstName + " " + patient.LastName,
                            MedicalRecordNumber = patient.MedicalRecordNumber,
                            DoctorName = doctor.FirstName + " " + doctor.LastName,
                            MedicationCount = db.PrescriptionItems.Count(i => i.PrescriptionId == p.PrescriptionId)
                        };

                // Dans le dossier médical, limiter l'historique au patient ouvert.
                // Dans le menu principal, patientId est null : historique global du médecin.
                if (patientId.HasValue)
                    q = q.Where(x => x.PatientId == patientId.Value);

                if (!string.IsNullOrWhiteSpace(status) && status != "Tous")
                    q = q.Where(x => x.Status == status);
                if (!string.IsNullOrWhiteSpace(keyword))
                {
                    string term = keyword.Trim();
                    q = q.Where(x => x.PatientName.Contains(term) ||
                                     x.MedicalRecordNumber.Contains(term) ||
                                     x.Instructions.Contains(term));
                }

                return q.OrderByDescending(x => x.CreatedAt).ToList();
            }
        }

        public List<Patient> GetActivePatients()
        {
            using (var db = new CabiNetDbContext())
                return db.Patients.AsNoTracking().Where(p => p.IsActive)
                    .OrderBy(p => p.LastName).ThenBy(p => p.FirstName).ToList();
        }

        public List<Consultation> GetCompletedConsultations(int patientId, int doctorId)
        {
            using (var db = new CabiNetDbContext())
                return db.Consultations.AsNoTracking()
                    .Where(c => c.PatientId == patientId && c.DoctorId == doctorId && c.Status == "Completed")
                    .OrderByDescending(c => c.ConsultationDate).ToList();
        }

        public List<Medication> GetMedications(bool includeInactive)
        {
            using (var db = new CabiNetDbContext())
            {
                var q = db.Medications.AsNoTracking().AsQueryable();
                if (!includeInactive) q = q.Where(m => m.IsActive);
                return q.OrderBy(m => m.Name).ToList();
            }
        }

        public int Create(Prescription prescription, IList<PrescriptionItem> items, int doctorId)
        {
            using (var db = new CabiNetDbContext())
            using (var tx = db.Database.BeginTransaction())
            {
                var consultation = db.Consultations.FirstOrDefault(c =>
                    c.ConsultationId == prescription.ConsultationId &&
                    c.PatientId == prescription.PatientId &&
                    c.DoctorId == doctorId &&
                    c.Status == "Completed");

                if (consultation == null)
                    throw new InvalidOperationException("La consultation sélectionnée est introuvable, non terminée ou ne vous appartient pas.");

                if (!db.Patients.Any(p => p.PatientId == prescription.PatientId && p.IsActive))
                    throw new InvalidOperationException("Le patient est introuvable ou inactif.");

                var medicationIds = items.Select(i => i.MedicationId).Distinct().ToList();
                int validCount = db.Medications.Count(m => medicationIds.Contains(m.MedicationId) && m.IsActive);
                if (validCount != medicationIds.Count)
                    throw new InvalidOperationException("Un médicament sélectionné est introuvable ou inactif.");

                prescription.DoctorId = doctorId;
                prescription.CreatedAt = DateTime.Now;
                prescription.Status = "Active";
                db.Prescriptions.Add(prescription);
                db.SaveChanges();

                foreach (var item in items)
                {
                    item.PrescriptionId = prescription.PrescriptionId;
                    db.PrescriptionItems.Add(item);
                }
                db.SaveChanges();
                tx.Commit();
                return prescription.PrescriptionId;
            }
        }

        public void Cancel(int prescriptionId, int doctorId, string reason)
        {
            using (var db = new CabiNetDbContext())
            {
                var item = db.Prescriptions.FirstOrDefault(p =>
                    p.PrescriptionId == prescriptionId && p.DoctorId == doctorId);
                if (item == null) throw new InvalidOperationException("Ordonnance introuvable.");
                if (item.Status == "Cancelled") throw new InvalidOperationException("Cette ordonnance est déjà annulée.");
                item.Status = "Cancelled";
                string note = Environment.NewLine + "[ANNULATION " +
                    DateTime.Now.ToString("dd/MM/yyyy HH:mm") + "] " + reason.Trim();
                string existing = item.Instructions ?? "";
                item.Instructions = (existing + note);
                if (item.Instructions.Length > 1000)
                    item.Instructions = item.Instructions.Substring(item.Instructions.Length - 1000);
                db.SaveChanges();
            }
        }

        public PrescriptionHistoryRow GetHeader(int prescriptionId, int doctorId)
        {
            using (var db = new CabiNetDbContext())
            {
                return (from p in db.Prescriptions
                        join patient in db.Patients on p.PatientId equals patient.PatientId
                        join doctor in db.Users on p.DoctorId equals doctor.UserId
                        where p.PrescriptionId == prescriptionId && p.DoctorId == doctorId
                        select new PrescriptionHistoryRow
                        {
                            PrescriptionId = p.PrescriptionId,
                            PatientId = p.PatientId,
                            ConsultationId = p.ConsultationId,
                            DoctorId = p.DoctorId,
                            CreatedAt = p.CreatedAt,
                            Status = p.Status,
                            Instructions = p.Instructions,
                            PatientName = patient.FirstName + " " + patient.LastName,
                            MedicalRecordNumber = patient.MedicalRecordNumber,
                            DoctorName = doctor.FirstName + " " + doctor.LastName
                        }).FirstOrDefault();
            }
        }

        public List<PrescriptionItem> GetItems(int prescriptionId)
        {
            using (var db = new CabiNetDbContext())
                return db.PrescriptionItems.AsNoTracking()
                    .Where(i => i.PrescriptionId == prescriptionId).ToList();
        }

        public List<Medication> GetMedicationsForPrescription(int prescriptionId)
        {
            using (var db = new CabiNetDbContext())
            {
                return (from i in db.PrescriptionItems
                        join m in db.Medications on i.MedicationId equals m.MedicationId
                        where i.PrescriptionId == prescriptionId
                        select m).AsNoTracking().ToList();
            }
        }

        public void AddMedication(Medication medication)
        {
            using (var db = new CabiNetDbContext())
            {
                if (db.Medications.Any(m => m.Name == medication.Name && m.Strength == medication.Strength && m.Form == medication.Form))
                    throw new InvalidOperationException("Ce médicament existe déjà dans le catalogue.");
                medication.CreatedAt = DateTime.Now;
                medication.IsActive = true;
                db.Medications.Add(medication);
                db.SaveChanges();
            }
        }

        public void SetMedicationActive(int medicationId, bool active)
        {
            using (var db = new CabiNetDbContext())
            {
                var med = db.Medications.FirstOrDefault(m => m.MedicationId == medicationId);
                if (med == null) throw new InvalidOperationException("Médicament introuvable.");
                med.IsActive = active;
                db.SaveChanges();
            }
        }
    }
}
