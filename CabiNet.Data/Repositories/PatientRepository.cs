
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;

using CabiNet.Data.Context;
using CabiNet.Models.Entities;

namespace CabiNet.Data.Repositories
{
    /// <summary>
    /// Repository responsable de l'accès aux données des patients.
    /// Utilise Entity Framework 6.
    /// </summary>
    public class PatientRepository
    {
        // ==========================================
        // 1. RÉCUPÉRER TOUS LES PATIENTS ACTIFS
        // ==========================================

        public List<Patient> GetAll()
        {
            using (var context = new CabiNetDbContext())
            {
                return context.Patients
                    .AsNoTracking()
                    .Where(p => p.IsActive)
                    .OrderBy(p => p.LastName)
                    .ThenBy(p => p.FirstName)
                    .ToList();
            }
        }

        // ==========================================
        // 2. RÉCUPÉRER UN PATIENT PAR SON ID
        // ==========================================

        public Patient GetById(int patientId)
        {
            using (var context = new CabiNetDbContext())
            {
                return context.Patients
                    .AsNoTracking()
                    .FirstOrDefault(p =>
                        p.PatientId == patientId &&
                        p.IsActive);
            }
        }

        // ==========================================
        // 3. RECHERCHER UN PATIENT
        // ==========================================

        public List<Patient> Search(string keyword)
        {
            using (var context = new CabiNetDbContext())
            {
                var query = context.Patients
                    .AsNoTracking()
                    .Where(p => p.IsActive);

                if (!string.IsNullOrWhiteSpace(keyword))
                {
                    keyword = keyword.Trim();

                    query = query.Where(p =>
                        p.FirstName.Contains(keyword) ||
                        p.LastName.Contains(keyword) ||
                        p.MedicalRecordNumber.Contains(keyword) ||
                        (p.Phone != null &&
                         p.Phone.Contains(keyword)));
                }

                return query
                    .OrderBy(p => p.LastName)
                    .ThenBy(p => p.FirstName)
                    .ToList();
            }
        }

        // ==========================================
        // 4. RÉCUPÉRER UN PATIENT PAR SON NUMÉRO
        // ==========================================

        public Patient GetByMedicalRecordNumber(string number)
        {
            if (string.IsNullOrWhiteSpace(number))
                return null;

            using (var context = new CabiNetDbContext())
            {
                return context.Patients
                    .AsNoTracking()
                    .FirstOrDefault(p =>
                        p.MedicalRecordNumber == number.Trim());
            }
        }

        // ==========================================
        // 5. AJOUTER UN PATIENT
        // ==========================================

        public void Add(Patient patient)
        {
            if (patient == null)
                throw new ArgumentNullException(nameof(patient));

            using (var context = new CabiNetDbContext())
            {
                context.Patients.Add(patient);
                context.SaveChanges();
            }
        }

        // ==========================================
        // 6. MODIFIER UN PATIENT
        // ==========================================

        public void Update(Patient patient)
        {
            if (patient == null)
                throw new ArgumentNullException(nameof(patient));

            using (var context = new CabiNetDbContext())
            {
                var existingPatient = context.Patients
                    .FirstOrDefault(p =>
                        p.PatientId == patient.PatientId &&
                        p.IsActive);

                if (existingPatient == null)
                    throw new InvalidOperationException(
                        "Patient introuvable.");

                existingPatient.FirstName = patient.FirstName;
                existingPatient.LastName = patient.LastName;
                existingPatient.DateOfBirth = patient.DateOfBirth;
                existingPatient.Gender = patient.Gender;
                existingPatient.Phone = patient.Phone;
                existingPatient.Email = patient.Email;
                existingPatient.Address = patient.Address;
                existingPatient.EmergencyContactName =
                    patient.EmergencyContactName;
                existingPatient.EmergencyContactPhone =
                    patient.EmergencyContactPhone;

                existingPatient.UpdatedAt = DateTime.Now;

                context.SaveChanges();
            }
        }

        // ==========================================
        // 7. DÉSACTIVER UN PATIENT
        // ==========================================

        public void Deactivate(int patientId)
        {
            using (var context = new CabiNetDbContext())
            {
                var patient = context.Patients
                    .FirstOrDefault(p =>
                        p.PatientId == patientId &&
                        p.IsActive);

                if (patient == null)
                    throw new InvalidOperationException(
                        "Patient introuvable.");

                // Suppression logique : on conserve le dossier médical.
                patient.IsActive = false;
                patient.UpdatedAt = DateTime.Now;

                context.SaveChanges();
            }
        }
    }
}
