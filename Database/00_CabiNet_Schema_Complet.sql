/* =====================================================================
   CabiNet — Script 00 : Création COMPLÈTE de la base CabiNet_DB
   ---------------------------------------------------------------------
   À UTILISER SEULEMENT si vous n'avez pas la base d'origine.
   La méthode recommandée reste d'obtenir le script de la collègue
   (SSMS > clic droit sur CabiNet_DB > Tâches > Générer des scripts,
   « Schéma et données »).

   Ce script a été reconstruit à partir du code (entités EF6 et requêtes
   SQL des repositories). Il crée la base si elle n'existe pas, puis
   chaque table seulement si elle est absente.

   Ordre d'exécution :  00 (si besoin)  →  01  →  02 (démo, facultatif)

   Comptes créés :  admin / Admin@2026     medecin / Medecin@2026
   ===================================================================== */

IF DB_ID(N'CabiNet_DB') IS NULL
    CREATE DATABASE CabiNet_DB;
GO
USE CabiNet_DB;
GO
SET NOCOUNT ON;
GO

/* ------------------------------ SÉCURITÉ ------------------------------ */
IF OBJECT_ID(N'dbo.Roles', N'U') IS NULL
CREATE TABLE dbo.Roles
(
    RoleId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
    RoleName    NVARCHAR(100) NOT NULL CONSTRAINT UQ_Roles_Name UNIQUE,
    Description NVARCHAR(255) NULL
);
GO
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
CREATE TABLE dbo.Users
(
    UserId       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    FirstName    NVARCHAR(100) NOT NULL,
    LastName     NVARCHAR(100) NOT NULL,
    Email        NVARCHAR(150) NOT NULL CONSTRAINT UQ_Users_Email UNIQUE,
    Username     NVARCHAR(50)  NOT NULL CONSTRAINT UQ_Users_Username UNIQUE,
    PasswordHash NVARCHAR(500) NOT NULL,
    RoleId       INT NOT NULL CONSTRAINT FK_Users_Roles REFERENCES dbo.Roles(RoleId),
    IsActive     BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (1),
    CreatedAt    DATETIME2(0) NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSDATETIME())
);
GO
IF OBJECT_ID(N'dbo.Permissions', N'U') IS NULL
CREATE TABLE dbo.Permissions
(
    PermissionId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Permissions PRIMARY KEY,
    Code         NVARCHAR(100) NOT NULL CONSTRAINT UQ_Permissions_Code UNIQUE,
    Name         NVARCHAR(150) NOT NULL,
    Module       NVARCHAR(100) NOT NULL,
    Description  NVARCHAR(MAX) NULL,
    IsActive     BIT NOT NULL CONSTRAINT DF_Permissions_IsActive DEFAULT (1)
);
GO
IF OBJECT_ID(N'dbo.RolePermissions', N'U') IS NULL
CREATE TABLE dbo.RolePermissions
(
    RoleId       INT NOT NULL CONSTRAINT FK_RolePermissions_Roles REFERENCES dbo.Roles(RoleId),
    PermissionId INT NOT NULL CONSTRAINT FK_RolePermissions_Permissions REFERENCES dbo.Permissions(PermissionId),
    AssignedAt   DATETIME2(0) NOT NULL CONSTRAINT DF_RolePermissions_AssignedAt DEFAULT (SYSDATETIME()),
    CONSTRAINT PK_RolePermissions PRIMARY KEY (RoleId, PermissionId)
);
GO
IF OBJECT_ID(N'dbo.ActivityLogs', N'U') IS NULL
CREATE TABLE dbo.ActivityLogs
(
    ActivityId  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ActivityLogs PRIMARY KEY,
    UserId      INT NULL CONSTRAINT FK_ActivityLogs_Users REFERENCES dbo.Users(UserId),
    ActionName  NVARCHAR(200) NOT NULL,
    Description NVARCHAR(1000) NULL,
    CreatedAt   DATETIME2(0) NOT NULL CONSTRAINT DF_ActivityLogs_CreatedAt DEFAULT (SYSDATETIME())
);
GO

/* ------------------------------ MÉDECINS ------------------------------ */
IF OBJECT_ID(N'dbo.Specialties', N'U') IS NULL
CREATE TABLE dbo.Specialties
(
    SpecialtyId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Specialties PRIMARY KEY,
    Name        NVARCHAR(100) NOT NULL CONSTRAINT UQ_Specialties_Name UNIQUE,
    Description NVARCHAR(500) NULL,
    IsActive    BIT NOT NULL CONSTRAINT DF_Specialties_IsActive DEFAULT (1),
    CreatedAt   DATETIME2(0) NOT NULL CONSTRAINT DF_Specialties_CreatedAt DEFAULT (SYSDATETIME())
);
GO
IF OBJECT_ID(N'dbo.DoctorProfiles', N'U') IS NULL
CREATE TABLE dbo.DoctorProfiles
(
    DoctorId          INT NOT NULL CONSTRAINT PK_DoctorProfiles PRIMARY KEY
                          CONSTRAINT FK_DoctorProfiles_Users REFERENCES dbo.Users(UserId),
    SpecialtyId       INT NULL CONSTRAINT FK_DoctorProfiles_Specialties REFERENCES dbo.Specialties(SpecialtyId),
    ProfessionalPhone NVARCHAR(30) NULL,
    Biography         NVARCHAR(1000) NULL,
    IsAvailable       BIT NOT NULL CONSTRAINT DF_DoctorProfiles_IsAvailable DEFAULT (1),
    CreatedAt         DATETIME2(0) NOT NULL CONSTRAINT DF_DoctorProfiles_CreatedAt DEFAULT (SYSDATETIME())
);
GO

/* ------------------------------ PATIENTS / RDV ------------------------------ */
IF OBJECT_ID(N'dbo.Patients', N'U') IS NULL
CREATE TABLE dbo.Patients
(
    PatientId             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Patients PRIMARY KEY,
    MedicalRecordNumber   NVARCHAR(30)  NOT NULL CONSTRAINT UQ_Patients_MRN UNIQUE,
    FirstName             NVARCHAR(100) NOT NULL,
    LastName              NVARCHAR(100) NOT NULL,
    DateOfBirth           DATE NULL,
    Gender                NVARCHAR(20)  NULL,
    Phone                 NVARCHAR(30)  NULL,
    Email                 NVARCHAR(150) NULL,
    Address               NVARCHAR(300) NULL,
    EmergencyContactName  NVARCHAR(150) NULL,
    EmergencyContactPhone NVARCHAR(30)  NULL,
    CreatedByUserId       INT NOT NULL CONSTRAINT FK_Patients_CreatedBy REFERENCES dbo.Users(UserId),
    CreatedAt             DATETIME2(0) NOT NULL CONSTRAINT DF_Patients_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt             DATETIME2(0) NULL,
    IsActive              BIT NOT NULL CONSTRAINT DF_Patients_IsActive DEFAULT (1)
);
GO
IF OBJECT_ID(N'dbo.Appointments', N'U') IS NULL
CREATE TABLE dbo.Appointments
(
    AppointmentId        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Appointments PRIMARY KEY,
    PatientId            INT NULL CONSTRAINT FK_Appointments_Patients REFERENCES dbo.Patients(PatientId),
    DoctorId             INT NOT NULL CONSTRAINT FK_Appointments_Doctor REFERENCES dbo.Users(UserId),
    PatientNameSnapshot  NVARCHAR(201) NOT NULL,
    PatientPhoneSnapshot NVARCHAR(30)  NULL,
    AppointmentDate      DATETIME2(0)  NOT NULL,
    DurationMinutes      INT NOT NULL CONSTRAINT DF_Appointments_Duration DEFAULT (30),
    Reason               NVARCHAR(500) NULL,
    Status               NVARCHAR(20)  NOT NULL CONSTRAINT DF_Appointments_Status DEFAULT (N'Scheduled')
                         CONSTRAINT CK_Appointments_Status CHECK (Status IN (N'Scheduled', N'Confirmed', N'CheckedIn', N'Completed', N'Cancelled', N'NoShow')),
    CreatedByUserId      INT NOT NULL CONSTRAINT FK_Appointments_CreatedBy REFERENCES dbo.Users(UserId),
    CreatedAt            DATETIME2(0) NOT NULL CONSTRAINT DF_Appointments_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt            DATETIME2(0) NULL,
    Notes                NVARCHAR(500) NULL
);
GO

/* ------------------------------ CONSULTATIONS ------------------------------ */
IF OBJECT_ID(N'dbo.Consultations', N'U') IS NULL
CREATE TABLE dbo.Consultations
(
    ConsultationId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Consultations PRIMARY KEY,
    PatientId        INT NOT NULL CONSTRAINT FK_Consultations_Patients REFERENCES dbo.Patients(PatientId),
    DoctorId         INT NOT NULL CONSTRAINT FK_Consultations_Doctor REFERENCES dbo.Users(UserId),
    SpecialtyId      INT NULL CONSTRAINT FK_Consultations_Specialties REFERENCES dbo.Specialties(SpecialtyId),
    AppointmentId    INT NULL CONSTRAINT FK_Consultations_Appointments REFERENCES dbo.Appointments(AppointmentId),
    ConsultationDate DATETIME2(0) NOT NULL CONSTRAINT DF_Consultations_Date DEFAULT (SYSDATETIME()),
    Reason           NVARCHAR(500) NULL,
    Symptoms         NVARCHAR(MAX) NULL,
    Diagnosis        NVARCHAR(MAX) NULL,
    Conclusion       NVARCHAR(MAX) NULL,
    Status           NVARCHAR(20) NOT NULL CONSTRAINT DF_Consultations_Status DEFAULT (N'Draft'),
    CreatedAt        DATETIME2(0) NOT NULL CONSTRAINT DF_Consultations_CreatedAt DEFAULT (SYSDATETIME()),
    CompletedAt      DATETIME2(0) NULL
);
GO
IF OBJECT_ID(N'dbo.MedicalObservations', N'U') IS NULL
CREATE TABLE dbo.MedicalObservations
(
    ObservationId         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MedicalObservations PRIMARY KEY,
    PatientId             INT NOT NULL CONSTRAINT FK_MedicalObservations_Patients REFERENCES dbo.Patients(PatientId),
    ConsultationId        INT NULL CONSTRAINT FK_MedicalObservations_Consultations REFERENCES dbo.Consultations(ConsultationId),
    RecordedByUserId      INT NOT NULL CONSTRAINT FK_MedicalObservations_Users REFERENCES dbo.Users(UserId),
    ObservationType       NVARCHAR(50) NOT NULL CONSTRAINT DF_MedicalObservations_Type DEFAULT (N'Note'),
    Content               NVARCHAR(MAX) NOT NULL,
    CreatedAt             DATETIME2(0) NOT NULL CONSTRAINT DF_MedicalObservations_CreatedAt DEFAULT (SYSDATETIME()),
    IsCorrection          BIT NOT NULL CONSTRAINT DF_MedicalObservations_IsCorrection DEFAULT (0),
    CorrectsObservationId INT NULL CONSTRAINT FK_MedicalObservations_Corrects REFERENCES dbo.MedicalObservations(ObservationId)
);
GO

/* ------------------------------ MESURES ------------------------------ */
IF OBJECT_ID(N'dbo.MeasurementTypes', N'U') IS NULL
CREATE TABLE dbo.MeasurementTypes
(
    MeasurementTypeId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MeasurementTypes PRIMARY KEY,
    Code              NVARCHAR(50)  NOT NULL CONSTRAINT UQ_MeasurementTypes_Code UNIQUE,
    Name              NVARCHAR(100) NOT NULL,
    Unit              NVARCHAR(30)  NOT NULL,
    Description       NVARCHAR(300) NULL,
    IsActive          BIT NOT NULL CONSTRAINT DF_MeasurementTypes_IsActive DEFAULT (1)
);
GO
IF OBJECT_ID(N'dbo.MedicalMeasurements', N'U') IS NULL
CREATE TABLE dbo.MedicalMeasurements
(
    MeasurementId     BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MedicalMeasurements PRIMARY KEY,
    PatientId         INT NOT NULL CONSTRAINT FK_MedicalMeasurements_Patients REFERENCES dbo.Patients(PatientId),
    ConsultationId    INT NULL CONSTRAINT FK_MedicalMeasurements_Consultations REFERENCES dbo.Consultations(ConsultationId),
    MeasurementTypeId INT NOT NULL CONSTRAINT FK_MedicalMeasurements_Types REFERENCES dbo.MeasurementTypes(MeasurementTypeId),
    RecordedByUserId  INT NOT NULL CONSTRAINT FK_MedicalMeasurements_Users REFERENCES dbo.Users(UserId),
    MeasurementValue  DECIMAL(12,3) NOT NULL,
    UnitSnapshot      NVARCHAR(30) NOT NULL,
    RecordedAt        DATETIME2(0) NOT NULL CONSTRAINT DF_MedicalMeasurements_RecordedAt DEFAULT (SYSDATETIME()),
    Notes             NVARCHAR(500) NULL
);
GO

/* ------------------------------ PRESCRIPTIONS ------------------------------ */
IF OBJECT_ID(N'dbo.Medications', N'U') IS NULL
CREATE TABLE dbo.Medications
(
    MedicationId     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Medications PRIMARY KEY,
    Name             NVARCHAR(200) NOT NULL,
    ActiveIngredient NVARCHAR(200) NULL,
    Form             NVARCHAR(100) NULL,
    Strength         NVARCHAR(100) NULL,
    IsActive         BIT NOT NULL CONSTRAINT DF_Medications_IsActive DEFAULT (1),
    CreatedAt        DATETIME2(0) NOT NULL CONSTRAINT DF_Medications_CreatedAt DEFAULT (SYSDATETIME())
);
GO
IF OBJECT_ID(N'dbo.Prescriptions', N'U') IS NULL
CREATE TABLE dbo.Prescriptions
(
    PrescriptionId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Prescriptions PRIMARY KEY,
    PatientId      INT NOT NULL CONSTRAINT FK_Prescriptions_Patients REFERENCES dbo.Patients(PatientId),
    ConsultationId INT NOT NULL CONSTRAINT FK_Prescriptions_Consultations REFERENCES dbo.Consultations(ConsultationId),
    DoctorId       INT NOT NULL CONSTRAINT FK_Prescriptions_Doctor REFERENCES dbo.Users(UserId),
    CreatedAt      DATETIME2(0) NOT NULL CONSTRAINT DF_Prescriptions_CreatedAt DEFAULT (SYSDATETIME()),
    Status         NVARCHAR(20) NOT NULL CONSTRAINT DF_Prescriptions_Status DEFAULT (N'Active'),
    Instructions   NVARCHAR(1000) NULL
);
GO
IF OBJECT_ID(N'dbo.PrescriptionItems', N'U') IS NULL
CREATE TABLE dbo.PrescriptionItems
(
    PrescriptionItemId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PrescriptionItems PRIMARY KEY,
    PrescriptionId     INT NOT NULL CONSTRAINT FK_PrescriptionItems_Prescriptions REFERENCES dbo.Prescriptions(PrescriptionId),
    MedicationId       INT NOT NULL CONSTRAINT FK_PrescriptionItems_Medications REFERENCES dbo.Medications(MedicationId),
    Dosage             NVARCHAR(100) NOT NULL,
    Frequency          NVARCHAR(200) NOT NULL,
    Duration           NVARCHAR(100) NULL,
    Quantity           NVARCHAR(100) NULL,
    Instructions       NVARCHAR(500) NULL
);
GO

/* ------------------------------ ALERTES ------------------------------ */
IF OBJECT_ID(N'dbo.AlertRules', N'U') IS NULL
CREATE TABLE dbo.AlertRules
(
    AlertRuleId       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AlertRules PRIMARY KEY,
    MeasurementTypeId INT NOT NULL CONSTRAINT FK_AlertRules_Types REFERENCES dbo.MeasurementTypes(MeasurementTypeId),
    RuleName          NVARCHAR(150) NOT NULL,
    MinimumValue      DECIMAL(12,3) NULL,
    MaximumValue      DECIMAL(12,3) NULL,
    Priority          NVARCHAR(20) NOT NULL,
    IsActive          BIT NOT NULL CONSTRAINT DF_AlertRules_IsActive DEFAULT (1),
    CreatedAt         DATETIME2(0) NOT NULL CONSTRAINT DF_AlertRules_CreatedAt DEFAULT (SYSDATETIME())
);
GO
IF OBJECT_ID(N'dbo.MedicalAlertRuleGroups', N'U') IS NULL
CREATE TABLE dbo.MedicalAlertRuleGroups
(
    MedicalAlertRuleGroupId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MedicalAlertRuleGroups PRIMARY KEY,
    RuleName      NVARCHAR(150) NOT NULL,
    Description   NVARCHAR(500) NULL,
    Priority      NVARCHAR(20) NOT NULL,
    LogicOperator NVARCHAR(3) NOT NULL CONSTRAINT CK_MedicalAlertRuleGroups_Logic CHECK (LogicOperator IN (N'AND', N'OR')),
    WindowMinutes INT NOT NULL CONSTRAINT DF_MedicalAlertRuleGroups_Window DEFAULT (60),
    IsActive      BIT NOT NULL CONSTRAINT DF_MedicalAlertRuleGroups_IsActive DEFAULT (1),
    CreatedAt     DATETIME2(0) NOT NULL CONSTRAINT DF_MedicalAlertRuleGroups_CreatedAt DEFAULT (SYSDATETIME())
);
GO
IF OBJECT_ID(N'dbo.MedicalAlertRuleConditions', N'U') IS NULL
CREATE TABLE dbo.MedicalAlertRuleConditions
(
    MedicalAlertRuleConditionId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MedicalAlertRuleConditions PRIMARY KEY,
    MedicalAlertRuleGroupId INT NOT NULL CONSTRAINT FK_RuleConditions_Groups REFERENCES dbo.MedicalAlertRuleGroups(MedicalAlertRuleGroupId),
    MeasurementTypeId       INT NOT NULL CONSTRAINT FK_RuleConditions_Types REFERENCES dbo.MeasurementTypes(MeasurementTypeId),
    ComparisonOperator      NVARCHAR(10) NOT NULL,
    ThresholdValue          DECIMAL(12,3) NOT NULL,
    UpperThresholdValue     DECIMAL(12,3) NULL
);
GO
IF OBJECT_ID(N'dbo.MedicalAlerts', N'U') IS NULL
CREATE TABLE dbo.MedicalAlerts
(
    MedicalAlertId          BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MedicalAlerts PRIMARY KEY,
    PatientId               INT NOT NULL CONSTRAINT FK_MedicalAlerts_Patients REFERENCES dbo.Patients(PatientId),
    MeasurementId           BIGINT NULL CONSTRAINT FK_MedicalAlerts_Measurements REFERENCES dbo.MedicalMeasurements(MeasurementId),
    AlertRuleId             INT NULL CONSTRAINT FK_MedicalAlerts_Rules REFERENCES dbo.AlertRules(AlertRuleId),
    MedicalAlertRuleGroupId INT NULL CONSTRAINT FK_MedicalAlerts_Groups REFERENCES dbo.MedicalAlertRuleGroups(MedicalAlertRuleGroupId),
    Title                   NVARCHAR(200) NOT NULL,
    Description             NVARCHAR(MAX) NULL,
    Priority                NVARCHAR(20) NOT NULL,
    Status                  NVARCHAR(20) NOT NULL CONSTRAINT DF_MedicalAlerts_Status DEFAULT (N'New'),
    CreatedAt               DATETIME2(0) NOT NULL CONSTRAINT DF_MedicalAlerts_CreatedAt DEFAULT (SYSDATETIME()),
    ReviewedByUserId        INT NULL CONSTRAINT FK_MedicalAlerts_Reviewer REFERENCES dbo.Users(UserId),
    ReviewedAt              DATETIME2(0) NULL,
    ClosedByUserId          INT NULL CONSTRAINT FK_MedicalAlerts_Closer REFERENCES dbo.Users(UserId),
    ClosedAt                DATETIME2(0) NULL
);
GO
IF OBJECT_ID(N'dbo.MedicalNotifications', N'U') IS NULL
CREATE TABLE dbo.MedicalNotifications
(
    MedicalNotificationId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MedicalNotifications PRIMARY KEY,
    UserId                INT NOT NULL CONSTRAINT FK_MedicalNotifications_Users REFERENCES dbo.Users(UserId),
    MedicalAlertId        BIGINT NOT NULL CONSTRAINT FK_MedicalNotifications_Alerts REFERENCES dbo.MedicalAlerts(MedicalAlertId),
    Title                 NVARCHAR(200) NOT NULL,
    Message               NVARCHAR(1000) NOT NULL,
    IsRead                BIT NOT NULL CONSTRAINT DF_MedicalNotifications_IsRead DEFAULT (0),
    CreatedAt             DATETIME2(0) NOT NULL CONSTRAINT DF_MedicalNotifications_CreatedAt DEFAULT (SYSDATETIME()),
    ReadAt                DATETIME2(0) NULL
);
GO
IF OBJECT_ID(N'dbo.MedicalAccessLogs', N'U') IS NULL
CREATE TABLE dbo.MedicalAccessLogs
(
    MedicalAccessLogId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MedicalAccessLogs PRIMARY KEY,
    UserId             INT NOT NULL CONSTRAINT FK_MedicalAccessLogs_Users REFERENCES dbo.Users(UserId),
    PatientId          INT NOT NULL CONSTRAINT FK_MedicalAccessLogs_Patients REFERENCES dbo.Patients(PatientId),
    AccessType         NVARCHAR(30) NOT NULL,
    Reason             NVARCHAR(500) NULL,
    IsEmergencyAccess  BIT NOT NULL CONSTRAINT DF_MedicalAccessLogs_Emergency DEFAULT (0),
    AccessedAt         DATETIME2(0) NOT NULL CONSTRAINT DF_MedicalAccessLogs_AccessedAt DEFAULT (SYSDATETIME())
);
GO

/* ------------------------------ DONNÉES DE BASE ------------------------------ */
IF NOT EXISTS (SELECT 1 FROM dbo.Roles)
    INSERT INTO dbo.Roles (RoleName, Description) VALUES
        (N'Administrateur', N'Gestion des utilisateurs et des permissions'),
        (N'Médecin',        N'Consultations, prescriptions, dossiers médicaux'),
        (N'Infirmier',      N'Suivi des patients, prise de constantes, alertes et notes de soins'),
        (N'Secrétaire',     N'Accueil, gestion des patients et des rendez-vous');
GO
IF NOT EXISTS (SELECT 1 FROM dbo.Specialties)
    INSERT INTO dbo.Specialties (Name, Description) VALUES
        (N'Médecine générale', NULL), (N'Cardiologie', NULL), (N'Pédiatrie', NULL), (N'Dermatologie', NULL);
GO

DECLARE @perms TABLE (Code NVARCHAR(100), Name NVARCHAR(150), Module NVARCHAR(100), Role NVARCHAR(20));
INSERT INTO @perms VALUES
 (N'users.view', N'Gestion des utilisateurs', N'users', N'admin'),
 (N'users.create', N'Créer un utilisateur', N'users', N'admin'),
 (N'users.edit', N'Modifier un utilisateur', N'users', N'admin'),
 (N'users.delete', N'Supprimer un utilisateur', N'users', N'admin'),
 (N'users.activate', N'Activer / désactiver un utilisateur', N'users', N'admin'),
 (N'permissions.view', N'Gestion des permissions', N'permissions', N'admin'),
 (N'permissions.assign', N'Attribuer des permissions', N'permissions', N'admin'),
 (N'appointments.view', N'Planning médical', N'appointments', N'doctor'),
 (N'appointments.create', N'Créer un rendez-vous', N'appointments', N'doctor'),
 (N'appointments.edit', N'Modifier un rendez-vous', N'appointments', N'doctor'),
 (N'appointments.cancel', N'Annuler un rendez-vous', N'appointments', N'doctor'),
 (N'consultations.view', N'Consultations', N'consultations', N'doctor'),
 (N'consultations.create', N'Créer une consultation', N'consultations', N'doctor'),
 (N'consultations.edit', N'Modifier une consultation', N'consultations', N'doctor'),
 (N'consultations.complete', N'Terminer une consultation', N'consultations', N'doctor'),
 (N'prescriptions.view', N'Prescriptions', N'Médical', N'doctor'),
 (N'prescriptions.create', N'Créer une prescription', N'Médical', N'doctor'),
 (N'prescriptions.cancel', N'Annuler une prescription', N'Médical', N'doctor'),
 (N'patients.view', N'Consulter les dossiers patients', N'Médical', N'doctor'),
 (N'measurements.view', N'Consulter les mesures', N'Médical', N'doctor'),
 (N'measurements.create', N'Enregistrer des mesures', N'Médical', N'doctor'),
 (N'medical_alerts.view', N'Consulter les alertes', N'Médical', N'doctor'),
 (N'medical_alerts.review', N'Prendre en charge une alerte', N'Médical', N'doctor'),
 (N'medical_alerts.close', N'Clôturer une alerte', N'Médical', N'doctor'),
 (N'notifications.view', N'Notifications', N'Médical', N'doctor');

INSERT INTO dbo.Permissions (Code, Name, Module, IsActive)
SELECT Code, Name, Module, 1 FROM @perms p
WHERE NOT EXISTS (SELECT 1 FROM dbo.Permissions x WHERE x.Code = p.Code);

DECLARE @admin INT = (SELECT TOP 1 RoleId FROM dbo.Roles WHERE RoleName LIKE N'%admin%');
DECLARE @doctor INT = (SELECT TOP 1 RoleId FROM dbo.Roles WHERE RoleName LIKE N'%decin%' OR RoleName LIKE N'%doctor%');

INSERT INTO dbo.RolePermissions (RoleId, PermissionId)
SELECT CASE p.Role WHEN N'admin' THEN @admin ELSE @doctor END, x.PermissionId
FROM @perms p JOIN dbo.Permissions x ON x.Code = p.Code
WHERE NOT EXISTS (SELECT 1 FROM dbo.RolePermissions rp
                  WHERE rp.RoleId = CASE p.Role WHEN N'admin' THEN @admin ELSE @doctor END
                    AND rp.PermissionId = x.PermissionId);

IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Username = N'admin')
    INSERT INTO dbo.Users (FirstName, LastName, Email, Username, PasswordHash, RoleId, IsActive)
    VALUES (N'Admin', N'CabiNet', N'admin@cabinet.tn', N'admin', N'PBKDF2-SHA1$210000$+zhwMgnKrKMvo8clgSp0NA==$ZsyCApbAwpsBOobXjckF7gfgLYqrkq7eFiVf0q1N47I=', @admin, 1);

IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Username = N'medecin')
BEGIN
    INSERT INTO dbo.Users (FirstName, LastName, Email, Username, PasswordHash, RoleId, IsActive)
    VALUES (N'Karim', N'Mansour', N'medecin@cabinet.tn', N'medecin', N'PBKDF2-SHA1$210000$49zzIym+vqDDm/qMWk4LaA==$iB3QE+QMRxXFen1WvrRIis/1HFBSIb2SS1cGBzHziCg=', @doctor, 1);

    INSERT INTO dbo.DoctorProfiles (DoctorId, SpecialtyId, ProfessionalPhone, IsAvailable)
    SELECT u.UserId, (SELECT TOP 1 SpecialtyId FROM dbo.Specialties WHERE Name = N'Médecine générale'), N'71 000 000', 1
    FROM dbo.Users u WHERE u.Username = N'medecin';
END
GO
PRINT N'Base CabiNet_DB prête. Exécutez maintenant 01_Extension_Secretaire_Infirmiere.sql.';
