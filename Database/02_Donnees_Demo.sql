/* =====================================================================
   CabiNet — Script 02 : Données de démonstration (FACULTATIF)
   ---------------------------------------------------------------------
   Pour préparer la soutenance : patients fictifs, rendez-vous du jour
   dans différents états, historique de constantes (courbes) et horaires
   types des médecins. Exécuté une seule fois (contrôle sur les dossiers
   SC-DEMO-xxx). Relancez-le le jour de la démo après avoir supprimé
   les rendez-vous de démonstration si vous voulez des horaires « du jour ».
   Prérequis : scripts 00 (si besoin) puis 01.
   ===================================================================== */
USE CabiNet_DB;
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @creator INT = (SELECT TOP 1 UserId FROM dbo.Users WHERE Username = N'secretaire');
IF @creator IS NULL SET @creator = (SELECT TOP 1 UserId FROM dbo.Users ORDER BY UserId);

DECLARE @nurse INT = (SELECT TOP 1 UserId FROM dbo.Users WHERE Username = N'infirmiere');
IF @nurse IS NULL SET @nurse = @creator;

/* Médecin de démonstration : le premier médecin actif. */
DECLARE @doctor INT =
(
    SELECT TOP 1 u.UserId
    FROM dbo.Users u JOIN dbo.Roles r ON r.RoleId = u.RoleId
    WHERE u.IsActive = 1 AND (r.RoleName LIKE N'%decin%' OR r.RoleName LIKE N'%doctor%')
    ORDER BY u.UserId
);

IF @doctor IS NULL
BEGIN
    RAISERROR(N'Aucun médecin actif : créez d''abord un compte médecin.', 16, 1);
    RETURN;
END

BEGIN TRANSACTION;

/* 1. Horaires types pour les médecins qui n'en ont pas encore. */
INSERT INTO dbo.DoctorWorkingHours (DoctorId, DayOfWeek, StartTime, EndTime, SlotMinutes, IsActive)
SELECT u.UserId, d.DayOfWeek, d.StartTime, d.EndTime, 30, 1
FROM dbo.Users u
JOIN dbo.Roles r ON r.RoleId = u.RoleId
CROSS JOIN (VALUES
    (1, '08:00', '12:00'), (1, '14:00', '18:00'),
    (2, '08:00', '12:00'), (2, '14:00', '18:00'),
    (3, '08:00', '12:00'), (3, '14:00', '18:00'),
    (4, '08:00', '12:00'), (4, '14:00', '18:00'),
    (5, '08:00', '12:00'), (5, '14:00', '17:00'),
    (6, '08:00', '12:00')
) d(DayOfWeek, StartTime, EndTime)
WHERE u.IsActive = 1
  AND (r.RoleName LIKE N'%decin%' OR r.RoleName LIKE N'%doctor%')
  AND NOT EXISTS (SELECT 1 FROM dbo.DoctorWorkingHours w WHERE w.DoctorId = u.UserId);

/* 2. Patients fictifs. */
IF NOT EXISTS (SELECT 1 FROM dbo.Patients WHERE MedicalRecordNumber LIKE N'SC-DEMO-%')
BEGIN
    INSERT INTO dbo.Patients (MedicalRecordNumber, FirstName, LastName, DateOfBirth, Gender, Phone, Email, Address,
                              EmergencyContactName, EmergencyContactPhone, CreatedByUserId, IsActive)
    VALUES
     (N'SC-DEMO-001', N'Mohamed', N'BEN SALAH', '1958-03-14', N'Homme', N'+216 22 111 001', N'm.bensalah@mail.tn', N'Rue de Marseille, Tunis', N'Leila Ben Salah', N'+216 22 111 901', @creator, 1),
     (N'SC-DEMO-002', N'Fatma',   N'GHARBI',    '1985-07-22', N'Femme', N'+216 22 111 002', N'f.gharbi@mail.tn',   N'Avenue Bourguiba, Sousse', NULL, NULL, @creator, 1),
     (N'SC-DEMO-003', N'Youssef', N'JLASSI',    '2015-11-02', N'Homme', N'+216 22 111 003', NULL,                   N'Cité El Khadra, Tunis', N'Sonia Jlassi (mère)', N'+216 22 111 903', @creator, 1),
     (N'SC-DEMO-004', N'Nadia',   N'HAMMAMI',   '1972-01-30', N'Femme', N'+216 22 111 004', N'n.hammami@mail.tn', N'La Marsa', N'Ali Hammami', N'+216 22 111 904', @creator, 1),
     (N'SC-DEMO-005', N'Hichem',  N'BOUAZIZI',  '1990-09-09', N'Homme', N'+216 22 111 005', NULL,                   N'Ariana', NULL, NULL, @creator, 1);

    DECLARE @p1 INT = (SELECT PatientId FROM dbo.Patients WHERE MedicalRecordNumber = N'SC-DEMO-001');
    DECLARE @p2 INT = (SELECT PatientId FROM dbo.Patients WHERE MedicalRecordNumber = N'SC-DEMO-002');
    DECLARE @p3 INT = (SELECT PatientId FROM dbo.Patients WHERE MedicalRecordNumber = N'SC-DEMO-003');
    DECLARE @p4 INT = (SELECT PatientId FROM dbo.Patients WHERE MedicalRecordNumber = N'SC-DEMO-004');
    DECLARE @today DATETIME2(0) = CAST(CAST(SYSDATETIME() AS DATE) AS DATETIME2(0));

    /* 3. Rendez-vous du jour dans tous les états du cycle de vie. */
    INSERT INTO dbo.Appointments (PatientId, DoctorId, PatientNameSnapshot, PatientPhoneSnapshot, AppointmentDate,
                                  DurationMinutes, Reason, Status, CreatedByUserId, UpdatedAt, Notes)
    VALUES
     (@p2, @doctor, N'GHARBI Fatma',     N'+216 22 111 002', DATEADD(MINUTE,  8*60, @today), 30, N'Consultation de contrôle',   N'Completed', @creator, NULL, NULL),
     (@p1, @doctor, N'BEN SALAH Mohamed',N'+216 22 111 001', DATEADD(MINUTE,  9*60, @today), 30, N'Suivi hypertension',         N'CheckedIn', @creator, DATEADD(MINUTE, -35, SYSDATETIME()), NULL),
     (@p3, @doctor, N'JLASSI Youssef',   N'+216 22 111 003', DATEADD(MINUTE, 10*60, @today), 30, N'Fièvre',                     N'CheckedIn', @creator, DATEADD(MINUTE, -10, SYSDATETIME()), NULL),
     (@p4, @doctor, N'HAMMAMI Nadia',    N'+216 22 111 004', DATEADD(MINUTE, 14*60, @today), 30, N'Résultats d''analyses',      N'Confirmed', @creator, NULL, NULL),
     (NULL,@doctor, N'TOUNSI Rania',     N'+216 22 111 099', DATEADD(MINUTE, 15*60, @today), 30, N'Première consultation',      N'Scheduled', @creator, NULL, NULL),
     (@p2, @doctor, N'GHARBI Fatma',     N'+216 22 111 002', DATEADD(MINUTE, 9*60+30, DATEADD(DAY, 7, @today)), 30, N'Renouvellement d''ordonnance', N'Scheduled', @creator, NULL, NULL);

    /* 4. Historique de constantes (5 derniers jours) pour les courbes de tendance. */
    INSERT INTO dbo.MedicalMeasurements (PatientId, MeasurementTypeId, RecordedByUserId, MeasurementValue, UnitSnapshot, RecordedAt, Notes)
    SELECT @p1, t.MeasurementTypeId, @nurse, v.Value, t.Unit, DATEADD(DAY, -v.DaysAgo, DATEADD(HOUR, 9, @today)), NULL
    FROM (VALUES
        (N'BP_SYS', 5, 132.0), (N'BP_SYS', 4, 138.0), (N'BP_SYS', 3, 141.0), (N'BP_SYS', 2, 136.0), (N'BP_SYS', 1, 139.0),
        (N'BP_DIA', 5,  82.0), (N'BP_DIA', 4,  85.0), (N'BP_DIA', 3,  88.0), (N'BP_DIA', 2,  84.0), (N'BP_DIA', 1,  86.0),
        (N'HR',     5,  76.0), (N'HR',     4,  80.0), (N'HR',     3,  78.0), (N'HR',     2,  82.0), (N'HR',     1,  79.0),
        (N'TEMP',   3,  36.8), (N'TEMP',   1,  37.0),
        (N'SPO2',   3,  97.0), (N'SPO2',   1,  96.0)
    ) v(Code, DaysAgo, Value)
    JOIN dbo.MeasurementTypes t ON t.Code = v.Code;

    /* 5. Une note de transmission. */
    INSERT INTO dbo.NursingNotes (PatientId, RecordedByUserId, Category, Content, IsHandover)
    VALUES (@p1, @nurse, N'Transmission', N'Patient hypertendu suivi. Tension à recontrôler à chaque passage. Traitement pris ce matin.', 1);

    PRINT N'Données de démonstration insérées.';
END
ELSE
    PRINT N'Données de démonstration déjà présentes : rien à faire.';

COMMIT TRANSACTION;
GO

/* ---------------------------------------------------------------------
   SCÉNARIO DE DÉMONSTRATION CONSEILLÉ
   1. secretaire : Accueil → indicateurs du jour, salle d'attente (attente > 30 min en rouge).
   2. secretaire : Rendez-vous → choisir le médecin → double-clic sur un créneau libre ;
      tenter un créneau occupé ou hors horaires → refus expliqué ; « Prochains créneaux libres ».
   3. secretaire : Disponibilités → déclarer une absence demain → liste des RDV à reporter.
   4. infirmiere : Suivi des patients → BEN SALAH → cartes colorées + courbe (clic sur une carte).
   5. infirmiere : Prise de constantes → Tension systolique 85 + Fréquence cardiaque 125
      → indicateurs « Critique » en direct → enregistrement → alertes simples + règle combinée
      « Suspicion d'état de choc » → fenêtre d'alerte (en moins de 20 s) sur les postes infirmiers.
   6. infirmiere : Alertes patients → Prendre en charge → Clôturer (commentaire tracé en note de soins).
   --------------------------------------------------------------------- */
