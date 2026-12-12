
using System.ComponentModel.DataAnnotations.Schema;
using System.Data.Entity;
using CabiNet.Models.Entities;

namespace CabiNet.Data.Context
{
    /// <summary>
    /// Contexte Entity Framework 6 de CabiNet.
    ///
    /// Il utilise la base CabiNet_DB déjà existante.
    /// EF6 ne doit pas créer, supprimer ou modifier automatiquement
    /// les tables de la base.
    /// </summary>
    public class CabiNetDbContext : DbContext
    {
        // Désactive toute création ou migration automatique de la base.
        static CabiNetDbContext()
        {
            Database.SetInitializer<CabiNetDbContext>(null);
        }

        public CabiNetDbContext()
            : base("name=CabiNetConnection")
        {
            // Évite le chargement automatique des relations.
            Configuration.LazyLoadingEnabled = false;

            // Désactive les proxies dynamiques EF.
            Configuration.ProxyCreationEnabled = false;
        }

        // =========================================================
        // TABLES ADMINISTRATION EXISTANTES
        // =========================================================

        public DbSet<User> Users { get; set; }

        public DbSet<Role> Roles { get; set; }

        // =========================================================
        // TABLES MÉDICALES
        // =========================================================

        public DbSet<Patient> Patients { get; set; }

        public DbSet<Appointment> Appointments { get; set; }

        public DbSet<Specialty> Specialties { get; set; }

        public DbSet<DoctorProfile> DoctorProfiles { get; set; }

        public DbSet<Consultation> Consultations { get; set; }

        public DbSet<MedicalObservation> MedicalObservations { get; set; }

        public DbSet<MeasurementType> MeasurementTypes { get; set; }

        public DbSet<MedicalMeasurement> MedicalMeasurements { get; set; }

        public DbSet<Medication> Medications { get; set; }

        public DbSet<Prescription> Prescriptions { get; set; }

        public DbSet<PrescriptionItem> PrescriptionItems { get; set; }

        public DbSet<AlertRule> AlertRules { get; set; }

        public DbSet<MedicalAlert> MedicalAlerts { get; set; }

        public DbSet<MedicalNotification> MedicalNotifications { get; set; }

        public DbSet<MedicalAlertRuleGroup> MedicalAlertRuleGroups { get; set; }

        public DbSet<MedicalAlertRuleCondition> MedicalAlertRuleConditions { get; set; }

        public DbSet<MedicalAccessLog> MedicalAccessLogs { get; set; }

        // =========================================================
        // TABLES SECRÉTARIAT ET SOINS INFIRMIERS
        // (créées par Database/01_Extension_Secretaire_Infirmiere.sql)
        // =========================================================

        public DbSet<DoctorWorkingHours> DoctorWorkingHours { get; set; }

        public DbSet<DoctorAbsence> DoctorAbsences { get; set; }

        public DbSet<AppointmentHistory> AppointmentHistories { get; set; }

        public DbSet<NursingNote> NursingNotes { get; set; }


        // =========================================================
        // CONFIGURATION DES ENTITÉS
        // =========================================================

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // -----------------------------------------------------
            // 1. ROLES
            // -----------------------------------------------------

            modelBuilder.Entity<Role>().ToTable("Roles");

            modelBuilder.Entity<Role>()
                .HasKey(x => x.RoleId);

            modelBuilder.Entity<Role>()
                .Property(x => x.RoleName)
                .IsRequired()
                .HasMaxLength(100);

            modelBuilder.Entity<Role>()
                .Property(x => x.Description)
                .HasMaxLength(255);


            // -----------------------------------------------------
            // 2. USERS
            // -----------------------------------------------------

            modelBuilder.Entity<User>().ToTable("Users");

            modelBuilder.Entity<User>()
                .HasKey(x => x.UserId);

            // Propriétés calculées ou non persistées.
            modelBuilder.Entity<User>().Ignore(x => x.FullName);
            modelBuilder.Entity<User>().Ignore(x => x.RoleName);

            modelBuilder.Entity<User>()
                .Property(x => x.FirstName)
                .IsRequired()
                .HasMaxLength(100);

            modelBuilder.Entity<User>()
                .Property(x => x.LastName)
                .IsRequired()
                .HasMaxLength(100);

            modelBuilder.Entity<User>()
                .Property(x => x.Email)
                .IsRequired()
                .HasMaxLength(150);

            modelBuilder.Entity<User>()
                .Property(x => x.Username)
                .IsRequired()
                .HasMaxLength(50);

            modelBuilder.Entity<User>()
                .Property(x => x.PasswordHash)
                .IsRequired()
                .HasMaxLength(500);

            modelBuilder.Entity<User>()
                .Property(x => x.CreatedAt)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            modelBuilder.Entity<User>()
                .Property(x => x.IsActive)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);


            // -----------------------------------------------------
            // 3. PATIENTS
            // -----------------------------------------------------

            modelBuilder.Entity<Patient>().ToTable("Patients");

            modelBuilder.Entity<Patient>()
                .HasKey(x => x.PatientId);

            modelBuilder.Entity<Patient>()
                .Property(x => x.PatientId)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            modelBuilder.Entity<Patient>()
                .Property(x => x.MedicalRecordNumber)
                .IsRequired()
                .HasMaxLength(30);

            modelBuilder.Entity<Patient>()
                .Property(x => x.FirstName)
                .IsRequired()
                .HasMaxLength(100);

            modelBuilder.Entity<Patient>()
                .Property(x => x.LastName)
                .IsRequired()
                .HasMaxLength(100);

            modelBuilder.Entity<Patient>()
                .Property(x => x.Gender)
                .HasMaxLength(20);

            modelBuilder.Entity<Patient>()
                .Property(x => x.Phone)
                .HasMaxLength(30);

            modelBuilder.Entity<Patient>()
                .Property(x => x.Email)
                .HasMaxLength(150);

            modelBuilder.Entity<Patient>()
                .Property(x => x.Address)
                .HasMaxLength(300);

            modelBuilder.Entity<Patient>()
                .Property(x => x.EmergencyContactName)
                .HasMaxLength(150);

            modelBuilder.Entity<Patient>()
                .Property(x => x.EmergencyContactPhone)
                .HasMaxLength(30);

            modelBuilder.Entity<Patient>()
                .Property(x => x.CreatedAt)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            modelBuilder.Entity<Patient>()
                .Property(x => x.IsActive)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);


            // -----------------------------------------------------
            // 4. APPOINTMENTS
            // -----------------------------------------------------

            modelBuilder.Entity<Appointment>().ToTable("Appointments");

            modelBuilder.Entity<Appointment>()
                .HasKey(x => x.AppointmentId);

            modelBuilder.Entity<Appointment>()
                .Property(x => x.AppointmentId)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            modelBuilder.Entity<Appointment>()
                .Property(x => x.PatientNameSnapshot)
                .IsRequired()
                .HasMaxLength(201);

            modelBuilder.Entity<Appointment>()
                .Property(x => x.PatientPhoneSnapshot)
                .HasMaxLength(30);

            modelBuilder.Entity<Appointment>()
                .Property(x => x.Reason)
                .HasMaxLength(500);

            modelBuilder.Entity<Appointment>()
                .Property(x => x.Status)
                .IsRequired()
                .HasMaxLength(20);

            modelBuilder.Entity<Appointment>()
                .Property(x => x.Status)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            modelBuilder.Entity<Appointment>()
                .Property(x => x.Notes)
                .HasMaxLength(500);

            modelBuilder.Entity<Appointment>()
                .Property(x => x.CreatedAt)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);


            // -----------------------------------------------------
            // 5. SPECIALTIES
            // -----------------------------------------------------

            modelBuilder.Entity<Specialty>().ToTable("Specialties");

            modelBuilder.Entity<Specialty>()
                .HasKey(x => x.SpecialtyId);

            modelBuilder.Entity<Specialty>()
                .Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(100);

            modelBuilder.Entity<Specialty>()
                .Property(x => x.Description)
                .HasMaxLength(500);

            modelBuilder.Entity<Specialty>()
                .Property(x => x.CreatedAt)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            modelBuilder.Entity<Specialty>()
                .Property(x => x.IsActive)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);


            // -----------------------------------------------------
            // 6. DOCTOR PROFILES
            // -----------------------------------------------------

            modelBuilder.Entity<DoctorProfile>().ToTable("DoctorProfiles");

            // DoctorId est une clé primaire partagée avec Users.UserId.
            modelBuilder.Entity<DoctorProfile>()
                .HasKey(x => x.DoctorId);

            modelBuilder.Entity<DoctorProfile>()
                .Property(x => x.ProfessionalPhone)
                .HasMaxLength(30);

            modelBuilder.Entity<DoctorProfile>()
                .Property(x => x.Biography)
                .HasMaxLength(1000);

            modelBuilder.Entity<DoctorProfile>()
                .Property(x => x.CreatedAt)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            modelBuilder.Entity<DoctorProfile>()
                .Property(x => x.IsAvailable)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);



            // -----------------------------------------------------
            // 7. CONSULTATIONS
            // -----------------------------------------------------

            modelBuilder.Entity<Consultation>()
                .ToTable("Consultations");

            modelBuilder.Entity<Consultation>()
                .HasKey(x => x.ConsultationId);

            // IMPORTANT : SQL Server génère automatiquement l'identifiant.
            modelBuilder.Entity<Consultation>()
                .Property(x => x.ConsultationId)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            // Motif : NVARCHAR(500)
            modelBuilder.Entity<Consultation>()
                .Property(x => x.Reason)
                .HasMaxLength(500);

            // Symptômes : NVARCHAR(MAX)
            modelBuilder.Entity<Consultation>()
                .Property(x => x.Symptoms)
                .IsMaxLength();

            // Diagnostic : NVARCHAR(MAX)
            modelBuilder.Entity<Consultation>()
                .Property(x => x.Diagnosis)
                .IsMaxLength();

            // Conclusion : NVARCHAR(MAX)
            modelBuilder.Entity<Consultation>()
                .Property(x => x.Conclusion)
                .IsMaxLength();

            // Statut : NVARCHAR(20), obligatoire
            modelBuilder.Entity<Consultation>()
                .Property(x => x.Status)
                .IsRequired()
                .HasMaxLength(20);

            // ConsultationDate et CreatedAt sont renseignées par le service.
            // Elles ne doivent PAS être déclarées Identity.
            modelBuilder.Entity<Consultation>()
                .Property(x => x.ConsultationDate)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.None);

            modelBuilder.Entity<Consultation>()
                .Property(x => x.CreatedAt)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.None);

            // CompletedAt est renseignée lors de la terminaison.
            modelBuilder.Entity<Consultation>()
                .Property(x => x.CompletedAt)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.None);


            // -----------------------------------------------------
            // 8. MEDICAL OBSERVATIONS
            // -----------------------------------------------------

            modelBuilder.Entity<MedicalObservation>()
                .ToTable("MedicalObservations");

            modelBuilder.Entity<MedicalObservation>()
                .HasKey(x => x.ObservationId);

            modelBuilder.Entity<MedicalObservation>()
                .Property(x => x.ObservationType)
                .IsRequired()
                .HasMaxLength(50);

            modelBuilder.Entity<MedicalObservation>()
                .Property(x => x.ObservationType)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            modelBuilder.Entity<MedicalObservation>()
                .Property(x => x.Content)
                .IsRequired()
                .IsMaxLength();

            modelBuilder.Entity<MedicalObservation>()
                .Property(x => x.CreatedAt)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            modelBuilder.Entity<MedicalObservation>()
                .Property(x => x.IsCorrection)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);


            // -----------------------------------------------------
            // 9. MEASUREMENT TYPES
            // -----------------------------------------------------

            modelBuilder.Entity<MeasurementType>()
                .ToTable("MeasurementTypes");

            modelBuilder.Entity<MeasurementType>()
                .HasKey(x => x.MeasurementTypeId);

            modelBuilder.Entity<MeasurementType>()
                .Property(x => x.Code)
                .IsRequired()
                .HasMaxLength(50);

            modelBuilder.Entity<MeasurementType>()
                .Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(100);

            modelBuilder.Entity<MeasurementType>()
                .Property(x => x.Unit)
                .IsRequired()
                .HasMaxLength(30);

            modelBuilder.Entity<MeasurementType>()
                .Property(x => x.Description)
                .HasMaxLength(300);

            modelBuilder.Entity<MeasurementType>()
                .Property(x => x.IsActive)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);


            // -----------------------------------------------------
            // 10. MEDICAL MEASUREMENTS
            // -----------------------------------------------------

            modelBuilder.Entity<MedicalMeasurement>()
                .ToTable("MedicalMeasurements");

            modelBuilder.Entity<MedicalMeasurement>()
                .HasKey(x => x.MeasurementId);

            // SQL BIGINT correspond à C# long.
            modelBuilder.Entity<MedicalMeasurement>()
                .Property(x => x.MeasurementId)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            modelBuilder.Entity<MedicalMeasurement>()
                .Property(x => x.MeasurementValue)
                .HasPrecision(12, 3);

            modelBuilder.Entity<MedicalMeasurement>()
                .Property(x => x.UnitSnapshot)
                .IsRequired()
                .HasMaxLength(30);

            modelBuilder.Entity<MedicalMeasurement>()
                .Property(x => x.RecordedAt)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            modelBuilder.Entity<MedicalMeasurement>()
                .Property(x => x.Notes)
                .HasMaxLength(500);


            // -----------------------------------------------------
            // 11. MEDICATIONS
            // -----------------------------------------------------

            modelBuilder.Entity<Medication>().ToTable("Medications");

            modelBuilder.Entity<Medication>()
                .HasKey(x => x.MedicationId);

            modelBuilder.Entity<Medication>()
                .Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(200);

            modelBuilder.Entity<Medication>()
                .Property(x => x.ActiveIngredient)
                .HasMaxLength(200);

            modelBuilder.Entity<Medication>()
                .Property(x => x.Form)
                .HasMaxLength(100);

            modelBuilder.Entity<Medication>()
                .Property(x => x.Strength)
                .HasMaxLength(100);

            modelBuilder.Entity<Medication>()
                .Property(x => x.MedicationId)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            modelBuilder.Entity<Medication>()
                .Property(x => x.IsActive)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.None);

            modelBuilder.Entity<Medication>()
                .Property(x => x.CreatedAt)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.None);


            // -----------------------------------------------------
            // 12. PRESCRIPTIONS
            // -----------------------------------------------------

            modelBuilder.Entity<Prescription>().ToTable("Prescriptions");

            modelBuilder.Entity<Prescription>()
                .HasKey(x => x.PrescriptionId);

            modelBuilder.Entity<Prescription>()
                .Property(x => x.PrescriptionId)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            modelBuilder.Entity<Prescription>()
                .Property(x => x.Status)
                .IsRequired()
                .HasMaxLength(20);

            modelBuilder.Entity<Prescription>()
                .Property(x => x.Status)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.None);

            modelBuilder.Entity<Prescription>()
                .Property(x => x.Instructions)
                .HasMaxLength(1000);

            modelBuilder.Entity<Prescription>()
                .Property(x => x.CreatedAt)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.None);


            // -----------------------------------------------------
            // 13. PRESCRIPTION ITEMS
            // -----------------------------------------------------

            modelBuilder.Entity<PrescriptionItem>()
                .ToTable("PrescriptionItems");

            modelBuilder.Entity<PrescriptionItem>()
                .HasKey(x => x.PrescriptionItemId);

            modelBuilder.Entity<PrescriptionItem>()
                .Property(x => x.PrescriptionItemId)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            modelBuilder.Entity<PrescriptionItem>()
                .Property(x => x.Dosage)
                .IsRequired()
                .HasMaxLength(100);

            modelBuilder.Entity<PrescriptionItem>()
                .Property(x => x.Frequency)
                .IsRequired()
                .HasMaxLength(200);

            modelBuilder.Entity<PrescriptionItem>()
                .Property(x => x.Duration)
                .HasMaxLength(100);

            modelBuilder.Entity<PrescriptionItem>()
                .Property(x => x.Quantity)
                .HasMaxLength(100);

            modelBuilder.Entity<PrescriptionItem>()
                .Property(x => x.Instructions)
                .HasMaxLength(500);


            // -----------------------------------------------------
            // 14. ALERT RULES
            // -----------------------------------------------------

            modelBuilder.Entity<AlertRule>().ToTable("AlertRules");

            modelBuilder.Entity<AlertRule>()
                .HasKey(x => x.AlertRuleId);

            modelBuilder.Entity<AlertRule>()
                .Property(x => x.RuleName)
                .IsRequired()
                .HasMaxLength(150);

            modelBuilder.Entity<AlertRule>()
                .Property(x => x.MinimumValue)
                .HasPrecision(12, 3);

            modelBuilder.Entity<AlertRule>()
                .Property(x => x.MaximumValue)
                .HasPrecision(12, 3);

            modelBuilder.Entity<AlertRule>()
                .Property(x => x.Priority)
                .IsRequired()
                .HasMaxLength(20);

            modelBuilder.Entity<AlertRule>()
                .Property(x => x.IsActive)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            modelBuilder.Entity<AlertRule>()
                .Property(x => x.CreatedAt)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);


            // -----------------------------------------------------
            // 14 BIS. REGLES COMBINEES D'ALERTES
            // -----------------------------------------------------

            modelBuilder.Entity<MedicalAlertRuleGroup>().ToTable("MedicalAlertRuleGroups");
            modelBuilder.Entity<MedicalAlertRuleGroup>().HasKey(x => x.MedicalAlertRuleGroupId);
            modelBuilder.Entity<MedicalAlertRuleGroup>()
                .Property(x => x.MedicalAlertRuleGroupId)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);
            modelBuilder.Entity<MedicalAlertRuleGroup>().Property(x => x.RuleName).IsRequired().HasMaxLength(150);
            modelBuilder.Entity<MedicalAlertRuleGroup>().Property(x => x.Description).HasMaxLength(500);
            modelBuilder.Entity<MedicalAlertRuleGroup>().Property(x => x.Priority).IsRequired().HasMaxLength(20);
            modelBuilder.Entity<MedicalAlertRuleGroup>().Property(x => x.LogicOperator).IsRequired().HasMaxLength(3);
            modelBuilder.Entity<MedicalAlertRuleGroup>().Property(x => x.IsActive)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);
            modelBuilder.Entity<MedicalAlertRuleGroup>().Property(x => x.CreatedAt)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            modelBuilder.Entity<MedicalAlertRuleCondition>().ToTable("MedicalAlertRuleConditions");
            modelBuilder.Entity<MedicalAlertRuleCondition>().HasKey(x => x.MedicalAlertRuleConditionId);
            modelBuilder.Entity<MedicalAlertRuleCondition>().Property(x => x.MedicalAlertRuleConditionId)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);
            modelBuilder.Entity<MedicalAlertRuleCondition>().Property(x => x.ComparisonOperator).IsRequired().HasMaxLength(10);
            modelBuilder.Entity<MedicalAlertRuleCondition>().Property(x => x.ThresholdValue).HasPrecision(12, 3);
            modelBuilder.Entity<MedicalAlertRuleCondition>().Property(x => x.UpperThresholdValue).HasPrecision(12, 3);

            // -----------------------------------------------------
            // 15. MEDICAL ALERTS
            // -----------------------------------------------------

            modelBuilder.Entity<MedicalAlert>().ToTable("MedicalAlerts");

            modelBuilder.Entity<MedicalAlert>()
                .HasKey(x => x.MedicalAlertId);

            // SQL BIGINT correspond à C# long.
            modelBuilder.Entity<MedicalAlert>()
                .Property(x => x.MedicalAlertId)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            modelBuilder.Entity<MedicalAlert>()
                .Property(x => x.Title)
                .IsRequired()
                .HasMaxLength(200);

            modelBuilder.Entity<MedicalAlert>()
                .Property(x => x.Description)
                .IsMaxLength();

            modelBuilder.Entity<MedicalAlert>()
                .Property(x => x.Priority)
                .IsRequired()
                .HasMaxLength(20);

            modelBuilder.Entity<MedicalAlert>()
                .Property(x => x.Status)
                .IsRequired()
                .HasMaxLength(20);

            modelBuilder.Entity<MedicalAlert>()
                .Property(x => x.CreatedAt)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);


            // -----------------------------------------------------
            // 15 BIS. NOTIFICATIONS MEDICALES
            // -----------------------------------------------------

            modelBuilder.Entity<MedicalNotification>()
                .ToTable("MedicalNotifications");

            modelBuilder.Entity<MedicalNotification>()
                .HasKey(x => x.MedicalNotificationId);

            modelBuilder.Entity<MedicalNotification>()
                .Property(x => x.MedicalNotificationId)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            modelBuilder.Entity<MedicalNotification>()
                .Property(x => x.Title)
                .IsRequired()
                .HasMaxLength(200);

            modelBuilder.Entity<MedicalNotification>()
                .Property(x => x.Message)
                .IsRequired()
                .HasMaxLength(1000);

            modelBuilder.Entity<MedicalNotification>()
                .Property(x => x.CreatedAt)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);


            // -----------------------------------------------------
            // 16. MEDICAL ACCESS LOGS
            // -----------------------------------------------------

            modelBuilder.Entity<MedicalAccessLog>()
                .ToTable("MedicalAccessLogs");

            modelBuilder.Entity<MedicalAccessLog>()
                .HasKey(x => x.MedicalAccessLogId);

            modelBuilder.Entity<MedicalAccessLog>()
                .Property(x => x.MedicalAccessLogId)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            modelBuilder.Entity<MedicalAccessLog>()
                .Property(x => x.AccessType)
                .IsRequired()
                .HasMaxLength(30);

            modelBuilder.Entity<MedicalAccessLog>()
                .Property(x => x.Reason)
                .HasMaxLength(500);

            modelBuilder.Entity<MedicalAccessLog>()
                .Property(x => x.IsEmergencyAccess)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            modelBuilder.Entity<MedicalAccessLog>()
                .Property(x => x.AccessedAt)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);


            // -----------------------------------------------------
            // 17. HORAIRES DE TRAVAIL DES MÉDECINS
            // -----------------------------------------------------

            modelBuilder.Entity<DoctorWorkingHours>().ToTable("DoctorWorkingHours");
            modelBuilder.Entity<DoctorWorkingHours>().HasKey(x => x.DoctorWorkingHoursId);
            modelBuilder.Entity<DoctorWorkingHours>()
                .Property(x => x.DoctorWorkingHoursId)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);
            modelBuilder.Entity<DoctorWorkingHours>()
                .Property(x => x.StartTime).HasColumnType("time");
            modelBuilder.Entity<DoctorWorkingHours>()
                .Property(x => x.EndTime).HasColumnType("time");


            // -----------------------------------------------------
            // 18. ABSENCES DES MÉDECINS
            // -----------------------------------------------------

            modelBuilder.Entity<DoctorAbsence>().ToTable("DoctorAbsences");
            modelBuilder.Entity<DoctorAbsence>().HasKey(x => x.DoctorAbsenceId);
            modelBuilder.Entity<DoctorAbsence>()
                .Property(x => x.DoctorAbsenceId)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);
            modelBuilder.Entity<DoctorAbsence>()
                .Property(x => x.Reason).HasMaxLength(300);


            // -----------------------------------------------------
            // 19. HISTORIQUE DES RENDEZ-VOUS
            // -----------------------------------------------------

            modelBuilder.Entity<AppointmentHistory>().ToTable("AppointmentHistory");
            modelBuilder.Entity<AppointmentHistory>().HasKey(x => x.AppointmentHistoryId);
            modelBuilder.Entity<AppointmentHistory>()
                .Property(x => x.AppointmentHistoryId)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);
            modelBuilder.Entity<AppointmentHistory>()
                .Property(x => x.Action).IsRequired().HasMaxLength(50);
            modelBuilder.Entity<AppointmentHistory>()
                .Property(x => x.Details).HasMaxLength(1000);


            // -----------------------------------------------------
            // 20. NOTES DE SOINS INFIRMIERS
            // -----------------------------------------------------

            modelBuilder.Entity<NursingNote>().ToTable("NursingNotes");
            modelBuilder.Entity<NursingNote>().HasKey(x => x.NursingNoteId);
            modelBuilder.Entity<NursingNote>()
                .Property(x => x.NursingNoteId)
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);
            modelBuilder.Entity<NursingNote>()
                .Property(x => x.Category).IsRequired().HasMaxLength(50);
            modelBuilder.Entity<NursingNote>()
                .Property(x => x.Content).IsRequired().HasMaxLength(2000);
        }
    }
}
