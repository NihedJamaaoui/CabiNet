/* =====================================================================
   CabiNet — Script 01 : Extension Secrétaire médicale & Infirmière
   ---------------------------------------------------------------------
   • À exécuter dans SSMS sur la base CabiNet_DB EXISTANTE.
   • Idempotent : peut être relancé sans risque (IF NOT EXISTS partout).
   • Ne supprime ni ne modifie aucune donnée existante.

   Contenu :
     1. Rôles Infirmier / Secrétaire (créés seulement s'ils manquent)
     2. Nouvelles tables : DoctorWorkingHours, DoctorAbsences,
        AppointmentHistory, NursingNotes (+ index de performance)
     3. Permissions des nouveaux écrans et actions
     4. Attribution des permissions aux deux rôles
     5. Comptes de démonstration  secretaire / infirmiere
     6. Types de mesures et règles d'alerte (seulement si tables vides)
   ===================================================================== */

USE CabiNet_DB;
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

/* ---------------------------------------------------------------------
   1. RÔLES
   --------------------------------------------------------------------- */
DECLARE @roleIdentity INT = COLUMNPROPERTY(OBJECT_ID(N'dbo.Roles'), 'RoleId', 'IsIdentity');

IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE RoleName LIKE N'%infirm%' OR RoleName LIKE N'%nurse%')
BEGIN
    IF @roleIdentity = 1
        INSERT INTO dbo.Roles (RoleName, Description)
        VALUES (N'Infirmier', N'Suivi des patients, prise de constantes, alertes et notes de soins');
    ELSE
        -- RoleId sans IDENTITY : identifiant explicite (SQL dynamique pour ne pas
        -- bloquer la compilation du lot quand RoleId est une colonne IDENTITY).
        EXEC sp_executesql N'INSERT INTO dbo.Roles (RoleId, RoleName, Description)
            VALUES (CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE RoleId = 3) THEN 3
                         ELSE (SELECT MAX(RoleId) + 1 FROM dbo.Roles) END,
                    N''Infirmier'', N''Suivi des patients, prise de constantes, alertes et notes de soins'');';
    PRINT N'Rôle Infirmier créé.';
END

IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE RoleName LIKE N'%secr%')
BEGIN
    IF @roleIdentity = 1
        INSERT INTO dbo.Roles (RoleName, Description)
        VALUES (N'Secrétaire', N'Accueil, gestion des patients et des rendez-vous');
    ELSE
        -- RoleId sans IDENTITY : identifiant explicite (SQL dynamique pour ne pas
        -- bloquer la compilation du lot quand RoleId est une colonne IDENTITY).
        EXEC sp_executesql N'INSERT INTO dbo.Roles (RoleId, RoleName, Description)
            VALUES (CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE RoleId = 4) THEN 4
                         ELSE (SELECT MAX(RoleId) + 1 FROM dbo.Roles) END,
                    N''Secrétaire'', N''Accueil, gestion des patients et des rendez-vous'');';
    PRINT N'Rôle Secrétaire créé.';
END
GO

/* ---------------------------------------------------------------------
   2. NOUVELLES TABLES
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.DoctorWorkingHours', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DoctorWorkingHours
    (
        DoctorWorkingHoursId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DoctorWorkingHours PRIMARY KEY,
        DoctorId             INT      NOT NULL CONSTRAINT FK_DoctorWorkingHours_Users REFERENCES dbo.Users(UserId),
        DayOfWeek            INT      NOT NULL CONSTRAINT CK_DoctorWorkingHours_Day CHECK (DayOfWeek BETWEEN 1 AND 7),
        StartTime            TIME(0)  NOT NULL,
        EndTime              TIME(0)  NOT NULL,
        SlotMinutes          INT      NOT NULL CONSTRAINT DF_DoctorWorkingHours_Slot DEFAULT (30)
                                      CONSTRAINT CK_DoctorWorkingHours_Slot CHECK (SlotMinutes BETWEEN 10 AND 120),
        IsActive             BIT      NOT NULL CONSTRAINT DF_DoctorWorkingHours_Active DEFAULT (1),
        CONSTRAINT CK_DoctorWorkingHours_Range CHECK (EndTime > StartTime)
    );
    CREATE INDEX IX_DoctorWorkingHours_Doctor ON dbo.DoctorWorkingHours (DoctorId, DayOfWeek);
    PRINT N'Table DoctorWorkingHours créée.';
END
GO

IF OBJECT_ID(N'dbo.DoctorAbsences', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DoctorAbsences
    (
        DoctorAbsenceId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DoctorAbsences PRIMARY KEY,
        DoctorId        INT           NOT NULL CONSTRAINT FK_DoctorAbsences_Doctor REFERENCES dbo.Users(UserId),
        StartDate       DATETIME2(0)  NOT NULL,
        EndDate         DATETIME2(0)  NOT NULL,
        Reason          NVARCHAR(300) NULL,
        CreatedByUserId INT           NOT NULL CONSTRAINT FK_DoctorAbsences_Creator REFERENCES dbo.Users(UserId),
        CreatedAt       DATETIME2(0)  NOT NULL CONSTRAINT DF_DoctorAbsences_CreatedAt DEFAULT (SYSDATETIME()),
        CONSTRAINT CK_DoctorAbsences_Range CHECK (EndDate > StartDate)
    );
    CREATE INDEX IX_DoctorAbsences_Doctor ON dbo.DoctorAbsences (DoctorId, StartDate, EndDate);
    PRINT N'Table DoctorAbsences créée.';
END
GO

IF OBJECT_ID(N'dbo.AppointmentHistory', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AppointmentHistory
    (
        AppointmentHistoryId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AppointmentHistory PRIMARY KEY,
        AppointmentId        INT            NOT NULL CONSTRAINT FK_AppointmentHistory_Appointment REFERENCES dbo.Appointments(AppointmentId),
        Action               NVARCHAR(50)   NOT NULL,
        Details              NVARCHAR(1000) NULL,
        ChangedByUserId      INT            NOT NULL CONSTRAINT FK_AppointmentHistory_User REFERENCES dbo.Users(UserId),
        ChangedAt            DATETIME2(0)   NOT NULL CONSTRAINT DF_AppointmentHistory_ChangedAt DEFAULT (SYSDATETIME())
    );
    CREATE INDEX IX_AppointmentHistory_Appointment ON dbo.AppointmentHistory (AppointmentId, ChangedAt);
    PRINT N'Table AppointmentHistory créée.';
END
GO

IF OBJECT_ID(N'dbo.NursingNotes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NursingNotes
    (
        NursingNoteId    BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_NursingNotes PRIMARY KEY,
        PatientId        INT            NOT NULL CONSTRAINT FK_NursingNotes_Patient REFERENCES dbo.Patients(PatientId),
        RecordedByUserId INT            NOT NULL CONSTRAINT FK_NursingNotes_User REFERENCES dbo.Users(UserId),
        Category         NVARCHAR(50)   NOT NULL,
        Content          NVARCHAR(2000) NOT NULL,
        IsHandover       BIT            NOT NULL CONSTRAINT DF_NursingNotes_IsHandover DEFAULT (0),
        CreatedAt        DATETIME2(0)   NOT NULL CONSTRAINT DF_NursingNotes_CreatedAt DEFAULT (SYSDATETIME())
    );
    CREATE INDEX IX_NursingNotes_Patient ON dbo.NursingNotes (PatientId, CreatedAt DESC);
    PRINT N'Table NursingNotes créée.';
END
GO

/* Index de performance pour le moteur de disponibilités et le suivi infirmier. */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Appointments_Doctor_Date' AND object_id = OBJECT_ID(N'dbo.Appointments'))
    CREATE INDEX IX_Appointments_Doctor_Date ON dbo.Appointments (DoctorId, AppointmentDate) INCLUDE (DurationMinutes, Status);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Appointments_Patient_Date' AND object_id = OBJECT_ID(N'dbo.Appointments'))
    CREATE INDEX IX_Appointments_Patient_Date ON dbo.Appointments (PatientId, AppointmentDate) INCLUDE (DurationMinutes, Status);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MedicalMeasurements_Patient_Date' AND object_id = OBJECT_ID(N'dbo.MedicalMeasurements'))
    CREATE INDEX IX_MedicalMeasurements_Patient_Date ON dbo.MedicalMeasurements (PatientId, RecordedAt DESC);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MedicalAlerts_Status' AND object_id = OBJECT_ID(N'dbo.MedicalAlerts'))
    CREATE INDEX IX_MedicalAlerts_Status ON dbo.MedicalAlerts (Status, Priority) INCLUDE (PatientId, CreatedAt);
GO

/* ---------------------------------------------------------------------
   3. PERMISSIONS
   (Les permissions d'écran sont aussi créées automatiquement au démarrage
    de l'application par ModuleRegistry ; les créer ici permet d'attribuer
    tout de suite les droits.)
   --------------------------------------------------------------------- */
DECLARE @perms TABLE (Code NVARCHAR(100), Name NVARCHAR(150), Module NVARCHAR(100), Description NVARCHAR(500));
INSERT INTO @perms VALUES
 -- Secrétariat : écrans
 (N'reception.dashboard.view',      N'Accueil secrétariat',              N'Secrétariat',      N'Vue d''ensemble de la journée : indicateurs, prochains rendez-vous et salle d''attente.'),
 (N'patients.manage',               N'Gestion des patients',             N'Secrétariat',      N'Création, modification et archivage des dossiers administratifs des patients.'),
 (N'reception_appointments.view',   N'Rendez-vous & disponibilités',     N'Secrétariat',      N'Agenda de tous les médecins : créneaux libres, prise de rendez-vous sans conflit, report, arrivée, annulation.'),
 (N'doctor_schedules.view',         N'Disponibilités des médecins',      N'Secrétariat',      N'Horaires hebdomadaires de consultation et absences.'),
 -- Secrétariat : actions
 (N'patients.create',               N'Créer un patient',                 N'Secrétariat',      N'Créer un dossier patient.'),
 (N'patients.edit',                 N'Modifier un patient',              N'Secrétariat',      N'Modifier les informations administratives d''un patient.'),
 (N'patients.delete',               N'Archiver / réactiver un patient',  N'Secrétariat',      N'Suppression logique (archivage) et réactivation d''un dossier.'),
 (N'reception_appointments.manage', N'Gérer les rendez-vous',            N'Secrétariat',      N'Créer, reporter, confirmer, enregistrer l''arrivée ou l''absence.'),
 (N'reception_appointments.cancel', N'Annuler un rendez-vous',           N'Secrétariat',      N'Annuler un rendez-vous avec motif obligatoire.'),
 (N'doctor_schedules.manage',       N'Gérer les disponibilités',         N'Secrétariat',      N'Modifier les horaires et déclarer les absences des médecins.'),
 -- Soins infirmiers : écrans
 (N'nursing.dashboard.view',        N'Accueil infirmier',                N'Soins infirmiers', N'Alertes urgentes, patients du jour et constantes à prendre.'),
 (N'nursing.followup.view',         N'Suivi des patients',               N'Soins infirmiers', N'Constantes, niveau de risque, historique, notes de soins et transmissions.'),
 (N'nursing.alerts.view',           N'Alertes patients',                 N'Soins infirmiers', N'Liste des alertes : prise en charge et clôture tracée.'),
 -- Soins infirmiers : actions
 (N'nursing_notes.create',          N'Rédiger des notes de soins',       N'Soins infirmiers', N'Notes de soins et transmissions d''équipe.'),
 -- Permissions existantes nécessaires (créées seulement si absentes)
 (N'patients.view',                 N'Consulter les dossiers patients',  N'Médical',          N'Lecture des dossiers patients.'),
 (N'measurements.view',             N'Consulter les mesures',            N'Médical',          N'Lecture des mesures médicales.'),
 (N'measurements.create',           N'Enregistrer des mesures',          N'Médical',          N'Saisie des mesures médicales.'),
 (N'medical_alerts.view',           N'Consulter les alertes',            N'Médical',          N'Lecture des alertes médicales.'),
 (N'medical_alerts.review',         N'Prendre en charge une alerte',     N'Médical',          N'Prise en charge d''une alerte.'),
 (N'medical_alerts.close',          N'Clôturer une alerte',              N'Médical',          N'Clôture d''une alerte prise en charge.'),
 (N'notifications.view',            N'Notifications',                    N'Médical',          N'Centre de notifications médicales.');

INSERT INTO dbo.Permissions (Code, Name, Module, Description, IsActive)
SELECT p.Code, p.Name, p.Module, p.Description, 1
FROM @perms p
WHERE NOT EXISTS (SELECT 1 FROM dbo.Permissions x WHERE x.Code = p.Code);
PRINT CAST(@@ROWCOUNT AS NVARCHAR(10)) + N' permission(s) ajoutée(s).';
GO

/* ---------------------------------------------------------------------
   4. ATTRIBUTION DES PERMISSIONS AUX RÔLES
   --------------------------------------------------------------------- */
DECLARE @nurseRole INT = (SELECT TOP 1 RoleId FROM dbo.Roles WHERE RoleName LIKE N'%infirm%' OR RoleName LIKE N'%nurse%' ORDER BY RoleId);
DECLARE @secretaryRole INT = (SELECT TOP 1 RoleId FROM dbo.Roles WHERE RoleName LIKE N'%secr%' ORDER BY RoleId);

DECLARE @assign TABLE (RoleId INT, Code NVARCHAR(100));
INSERT INTO @assign (RoleId, Code)
SELECT @secretaryRole, v.Code FROM (VALUES
    (N'reception.dashboard.view'), (N'patients.manage'), (N'patients.create'), (N'patients.edit'),
    (N'patients.delete'), (N'reception_appointments.view'), (N'reception_appointments.manage'),
    (N'reception_appointments.cancel'), (N'doctor_schedules.view'), (N'doctor_schedules.manage')
) v(Code)
UNION ALL
SELECT @nurseRole, v.Code FROM (VALUES
    (N'nursing.dashboard.view'), (N'nursing.followup.view'), (N'nursing.alerts.view'),
    (N'nursing_notes.create'), (N'patients.view'), (N'measurements.view'), (N'measurements.create'),
    (N'medical_alerts.view'), (N'medical_alerts.review'), (N'medical_alerts.close'), (N'notifications.view')
) v(Code);

INSERT INTO dbo.RolePermissions (RoleId, PermissionId)
SELECT a.RoleId, p.PermissionId
FROM @assign a
JOIN dbo.Permissions p ON p.Code = a.Code
WHERE a.RoleId IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.RolePermissions rp WHERE rp.RoleId = a.RoleId AND rp.PermissionId = p.PermissionId);
PRINT CAST(@@ROWCOUNT AS NVARCHAR(10)) + N' attribution(s) de permission ajoutée(s).';
GO

/* ---------------------------------------------------------------------
   5. COMPTES DE DÉMONSTRATION (à changer après la soutenance)
        secretaire / Secretaire@2026
        infirmiere / Infirmiere@2026
   --------------------------------------------------------------------- */
DECLARE @nurseRole INT = (SELECT TOP 1 RoleId FROM dbo.Roles WHERE RoleName LIKE N'%infirm%' OR RoleName LIKE N'%nurse%' ORDER BY RoleId);
DECLARE @secretaryRole INT = (SELECT TOP 1 RoleId FROM dbo.Roles WHERE RoleName LIKE N'%secr%' ORDER BY RoleId);

IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Username = N'secretaire')
BEGIN
    INSERT INTO dbo.Users (FirstName, LastName, Email, Username, PasswordHash, RoleId, IsActive)
    VALUES (N'Amira', N'Ben Ali', N'secretaire@cabinet.tn', N'secretaire',
            N'PBKDF2-SHA1$210000$MG/p8814o1z24UejDpR5Xg==$5ALnwEBJDonbe3GH2Onldc/Q0k9VYTFU6nrdv9UQErQ=', @secretaryRole, 1);
    PRINT N'Compte secretaire créé.';
END

IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Username = N'infirmiere')
BEGIN
    INSERT INTO dbo.Users (FirstName, LastName, Email, Username, PasswordHash, RoleId, IsActive)
    VALUES (N'Salma', N'Trabelsi', N'infirmiere@cabinet.tn', N'infirmiere',
            N'PBKDF2-SHA1$210000$icRy0i/nAG8VgJwF3McuGg==$NSPFiNXupSW5v6SDNqkEVpVMLixIFsiE7Nj0WHjitRE=', @nurseRole, 1);
    PRINT N'Compte infirmiere créé.';
END
GO

/* ---------------------------------------------------------------------
   6. TYPES DE MESURES ET RÈGLES D'ALERTE
      Insérés UNIQUEMENT si les tables sont vides (on ne touche pas aux
      paramétrages existants). Seuils indicatifs de démonstration, à faire
      valider par un médecin ; ils restent modifiables en base.
   --------------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.MeasurementTypes)
BEGIN
    INSERT INTO dbo.MeasurementTypes (Code, Name, Unit, Description, IsActive) VALUES
     (N'BP_SYS', N'Tension systolique',     N'mmHg',   N'Pression artérielle systolique', 1),
     (N'BP_DIA', N'Tension diastolique',    N'mmHg',   N'Pression artérielle diastolique', 1),
     (N'HR',     N'Fréquence cardiaque',    N'bpm',    N'Pouls', 1),
     (N'TEMP',   N'Température',            N'°C',     N'Température corporelle', 1),
     (N'SPO2',   N'Saturation en oxygène',  N'%',      N'SpO2', 1),
     (N'RR',     N'Fréquence respiratoire', N'/min',   N'Cycles respiratoires par minute', 1),
     (N'GLY',    N'Glycémie capillaire',    N'g/L',    N'Glycémie', 1),
     (N'WEIGHT', N'Poids',                  N'kg',     N'Poids corporel', 1);
    PRINT N'Types de mesures insérés.';
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.AlertRules)
BEGIN
    INSERT INTO dbo.AlertRules (MeasurementTypeId, RuleName, MinimumValue, MaximumValue, Priority, IsActive)
    SELECT t.MeasurementTypeId, r.RuleName, r.MinV, r.MaxV, r.Priority, 1
    FROM (VALUES
        (N'BP_SYS', N'Tension systolique hors normes',   90.0,  140.0, N'High'),
        (N'BP_SYS', N'Tension systolique critique',      80.0,  180.0, N'Critical'),
        (N'BP_DIA', N'Tension diastolique hors normes',  60.0,   90.0, N'High'),
        (N'BP_DIA', N'Tension diastolique critique',     50.0,  110.0, N'Critical'),
        (N'HR',     N'Fréquence cardiaque anormale',     50.0,  110.0, N'High'),
        (N'HR',     N'Fréquence cardiaque critique',     40.0,  130.0, N'Critical'),
        (N'TEMP',   N'Fièvre / hypothermie',             36.0,   38.0, N'High'),
        (N'TEMP',   N'Température critique',             35.0,   40.0, N'Critical'),
        (N'SPO2',   N'Désaturation',                     94.0,   NULL, N'High'),
        (N'SPO2',   N'Désaturation sévère',              90.0,   NULL, N'Critical'),
        (N'RR',     N'Fréquence respiratoire anormale',  12.0,   20.0, N'High'),
        (N'RR',     N'Fréquence respiratoire critique',   8.0,   25.0, N'Critical'),
        (N'GLY',    N'Glycémie anormale',                 0.7,    1.8, N'High'),
        (N'GLY',    N'Glycémie critique',                 0.5,    3.0, N'Critical')
    ) r(Code, RuleName, MinV, MaxV, Priority)
    JOIN dbo.MeasurementTypes t ON t.Code = r.Code;
    PRINT N'Règles d''alerte simples insérées.';
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.MedicalAlertRuleGroups)
   AND EXISTS (SELECT 1 FROM dbo.MeasurementTypes WHERE Code IN (N'HR', N'BP_SYS', N'SPO2', N'RR'))
BEGIN
    INSERT INTO dbo.MedicalAlertRuleGroups (RuleName, Description, Priority, LogicOperator, WindowMinutes, IsActive)
    VALUES (N'Suspicion d''état de choc', N'FC > 110 bpm ET tension systolique < 90 mmHg', N'Critical', N'AND', 30, 1),
           (N'Suspicion de détresse respiratoire', N'SpO2 < 92 % ET fréquence respiratoire > 24/min', N'Critical', N'AND', 30, 1);

    INSERT INTO dbo.MedicalAlertRuleConditions (MedicalAlertRuleGroupId, MeasurementTypeId, ComparisonOperator, ThresholdValue, UpperThresholdValue)
    SELECT g.MedicalAlertRuleGroupId, t.MeasurementTypeId, c.Op, c.Threshold, NULL
    FROM (VALUES
        (N'Suspicion d''état de choc',          N'HR',     N'GT', 110.0),
        (N'Suspicion d''état de choc',          N'BP_SYS', N'LT',  90.0),
        (N'Suspicion de détresse respiratoire', N'SPO2',   N'LT',  92.0),
        (N'Suspicion de détresse respiratoire', N'RR',     N'GT',  24.0)
    ) c(GroupName, Code, Op, Threshold)
    JOIN dbo.MedicalAlertRuleGroups g ON g.RuleName = c.GroupName
    JOIN dbo.MeasurementTypes t ON t.Code = c.Code;
    PRINT N'Règles d''alerte combinées insérées.';
END
GO

/* ---------------------------------------------------------------------
   VÉRIFICATION
   --------------------------------------------------------------------- */
SELECT r.RoleId, r.RoleName, COUNT(rp.PermissionId) AS NbPermissions
FROM dbo.Roles r
LEFT JOIN dbo.RolePermissions rp ON rp.RoleId = r.RoleId
GROUP BY r.RoleId, r.RoleName
ORDER BY r.RoleId;

SELECT u.Username, r.RoleName, u.IsActive
FROM dbo.Users u JOIN dbo.Roles r ON r.RoleId = u.RoleId
ORDER BY r.RoleId, u.Username;
GO
PRINT N'Extension Secrétaire / Infirmière installée.';
