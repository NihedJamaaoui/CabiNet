using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using CabiNet.Data.Repositories;
using CabiNet.Models.DTOs;
using CabiNet.Models.Entities;

namespace CabiNet.Business.Services
{
    /// <summary>
    /// Gestion administrative des patients par le secrétariat :
    /// création, modification, archivage (suppression logique), réactivation.
    ///
    /// Règles métier :
    ///  - numéro de dossier unique généré automatiquement (SC-AAAA-NNNNN) ;
    ///  - détection des doublons probables (même identité + même naissance ou téléphone) ;
    ///  - validation stricte des champs (format téléphone, e-mail, date de naissance) ;
    ///  - un dossier n'est jamais supprimé physiquement (historique médical conservé) ;
    ///  - l'archivage annule automatiquement les rendez-vous futurs du patient.
    /// </summary>
    public class PatientManagementService
    {
        public const string PermissionView = "patients.manage";
        public const string PermissionCreate = "patients.create";
        public const string PermissionEdit = "patients.edit";
        public const string PermissionArchive = "patients.delete";

        public static readonly string[] Genders = { "Homme", "Femme", "Autre" };

        private static readonly Regex NameRegex =
            new Regex(@"^[\p{L}][\p{L}\s'\-\.]{0,99}$", RegexOptions.Compiled);
        private static readonly Regex PhoneRegex =
            new Regex(@"^\+?[0-9\s\.\-]{8,20}$", RegexOptions.Compiled);
        private static readonly Regex EmailRegex =
            new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]{2,}$", RegexOptions.Compiled);

        private readonly PatientManagementRepository _repository = new PatientManagementRepository();
        private readonly PermissionAuthorizationService _authorization = new PermissionAuthorizationService();

        // ==========================================
        // LECTURE
        // ==========================================

        public List<PatientListRow> Search(int userId, string keyword, bool includeArchived)
        {
            Require(userId, PermissionView);
            return _repository.Search(keyword, includeArchived);
        }

        public Patient GetById(int userId, int patientId)
        {
            Require(userId, PermissionView);
            return _repository.GetById(patientId);
        }

        public List<Appointment> GetAppointments(int userId, int patientId)
        {
            Require(userId, PermissionView);
            return _repository.GetAppointmentsForPatient(patientId);
        }

        /// <summary>
        /// Renvoie un éventuel doublon probable afin que l'interface demande
        /// confirmation avant d'enregistrer.
        /// </summary>
        public Patient FindProbableDuplicate(Patient patient)
        {
            if (patient == null) return null;
            Normalize(patient);
            return _repository.FindProbableDuplicate(
                patient.FirstName, patient.LastName, patient.DateOfBirth, patient.Phone,
                patient.PatientId > 0 ? (int?)patient.PatientId : null);
        }

        // ==========================================
        // ÉCRITURE
        // ==========================================

        public int Create(int userId, Patient patient)
        {
            Require(userId, PermissionCreate);
            Normalize(patient);
            Validate(patient);

            patient.PatientId = 0;
            patient.MedicalRecordNumber = GenerateMedicalRecordNumber();
            patient.CreatedByUserId = userId;
            patient.CreatedAt = DateTime.Now;
            patient.UpdatedAt = null;
            patient.IsActive = true;

            return _repository.Add(patient);
        }

        public void Update(int userId, Patient patient)
        {
            Require(userId, PermissionEdit);
            Normalize(patient);
            Validate(patient);

            var existing = _repository.GetById(patient.PatientId);
            if (existing == null)
                throw new InvalidOperationException("Patient introuvable.");
            if (!existing.IsActive)
                throw new InvalidOperationException(
                    "Ce dossier est archivé : réactivez-le avant de le modifier.");

            _repository.Update(patient);
        }

        /// <summary>Archive le patient ; renvoie le nombre de rendez-vous futurs annulés.</summary>
        public int Archive(int userId, int patientId)
        {
            Require(userId, PermissionArchive);

            var existing = _repository.GetById(patientId);
            if (existing == null)
                throw new InvalidOperationException("Patient introuvable.");
            if (!existing.IsActive)
                throw new InvalidOperationException("Ce dossier est déjà archivé.");

            return _repository.SetActive(patientId, false, userId);
        }

        public void Reactivate(int userId, int patientId)
        {
            Require(userId, PermissionArchive);

            var existing = _repository.GetById(patientId);
            if (existing == null)
                throw new InvalidOperationException("Patient introuvable.");
            if (existing.IsActive)
                throw new InvalidOperationException("Ce dossier est déjà actif.");

            _repository.SetActive(patientId, true, userId);
        }

        public int CountFutureAppointments(int userId, int patientId)
        {
            Require(userId, PermissionView);
            return _repository.GetFutureBlockingAppointments(patientId).Count;
        }

        // ==========================================
        // RÈGLES
        // ==========================================

        private string GenerateMedicalRecordNumber()
        {
            int year = DateTime.Now.Year;
            int sequence = _repository.CountPatientsCreatedInYear(year) + 1;

            // Boucle de sécurité : en cas de suppression/collision on avance.
            for (int attempt = 0; attempt < 1000; attempt++)
            {
                string number = "SC-" + year + "-" + (sequence + attempt).ToString("00000");
                if (!_repository.MedicalRecordNumberExists(number))
                    return number;
            }

            return "SC-" + year + "-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
        }

        private static void Normalize(Patient p)
        {
            if (p == null) throw new ArgumentNullException("patient");

            p.FirstName = Capitalize(Clean(p.FirstName));
            p.LastName = Clean(p.LastName) == null ? null : Clean(p.LastName).ToUpperInvariant();
            p.Gender = Clean(p.Gender);
            p.Phone = Clean(p.Phone);
            p.Email = Clean(p.Email) == null ? null : Clean(p.Email).ToLowerInvariant();
            p.Address = Clean(p.Address);
            p.EmergencyContactName = Clean(p.EmergencyContactName);
            p.EmergencyContactPhone = Clean(p.EmergencyContactPhone);
            if (p.DateOfBirth.HasValue) p.DateOfBirth = p.DateOfBirth.Value.Date;
        }

        private static void Validate(Patient p)
        {
            var errors = new List<string>();

            if (string.IsNullOrEmpty(p.LastName) || !NameRegex.IsMatch(p.LastName))
                errors.Add("Le nom est obligatoire (lettres, espaces, tirets ; 100 caractères max).");

            if (string.IsNullOrEmpty(p.FirstName) || !NameRegex.IsMatch(p.FirstName))
                errors.Add("Le prénom est obligatoire (lettres, espaces, tirets ; 100 caractères max).");

            if (!p.DateOfBirth.HasValue)
                errors.Add("La date de naissance est obligatoire.");
            else if (p.DateOfBirth.Value > DateTime.Today)
                errors.Add("La date de naissance ne peut pas être dans le futur.");
            else if (p.DateOfBirth.Value < DateTime.Today.AddYears(-130))
                errors.Add("La date de naissance est invraisemblable (plus de 130 ans).");

            if (p.Gender != null && !Genders.Contains(p.Gender))
                errors.Add("Le genre doit être : " + string.Join(", ", Genders) + ".");

            if (string.IsNullOrEmpty(p.Phone))
                errors.Add("Le téléphone est obligatoire (pour confirmer les rendez-vous).");
            else if (!PhoneRegex.IsMatch(p.Phone))
                errors.Add("Le téléphone est invalide (8 à 20 chiffres, + autorisé).");

            if (p.Email != null && (p.Email.Length > 150 || !EmailRegex.IsMatch(p.Email)))
                errors.Add("L'adresse e-mail est invalide.");

            if (p.Address != null && p.Address.Length > 300)
                errors.Add("L'adresse ne doit pas dépasser 300 caractères.");

            if (p.EmergencyContactName != null && p.EmergencyContactName.Length > 150)
                errors.Add("Le nom du contact d'urgence ne doit pas dépasser 150 caractères.");

            if (p.EmergencyContactPhone != null && !PhoneRegex.IsMatch(p.EmergencyContactPhone))
                errors.Add("Le téléphone du contact d'urgence est invalide.");

            if (p.EmergencyContactPhone != null && p.EmergencyContactPhone == p.Phone)
                errors.Add("Le contact d'urgence doit avoir un numéro différent de celui du patient.");

            // Un mineur doit avoir un contact d'urgence (responsable légal).
            if (p.DateOfBirth.HasValue && p.DateOfBirth.Value <= DateTime.Today &&
                PatientAge.Compute(p.DateOfBirth.Value) < 18 &&
                (p.EmergencyContactName == null || p.EmergencyContactPhone == null))
                errors.Add("Patient mineur : le responsable légal (contact d'urgence) est obligatoire.");

            if (errors.Count > 0)
                throw new ArgumentException(string.Join(Environment.NewLine, errors));
        }

        private static string Clean(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            return Regex.Replace(value.Trim(), @"\s+", " ");
        }

        private static string Capitalize(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            var parts = value.ToLowerInvariant().Split(' ');
            for (int i = 0; i < parts.Length; i++)
            {
                var sub = parts[i].Split('-');
                for (int j = 0; j < sub.Length; j++)
                    if (sub[j].Length > 0)
                        sub[j] = char.ToUpperInvariant(sub[j][0]) + sub[j].Substring(1);
                parts[i] = string.Join("-", sub);
            }
            return string.Join(" ", parts);
        }

        private void Require(int userId, string permission)
        {
            if (userId <= 0) throw new ArgumentException("Session utilisateur invalide.");
            _authorization.EnsurePermission(userId, permission);
        }
    }
}
