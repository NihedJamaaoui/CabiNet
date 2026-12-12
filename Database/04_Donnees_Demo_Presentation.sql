/* =====================================================================
   CabiNet — Script 04 : données de démonstration pour la présentation
   ---------------------------------------------------------------------
   Remplit la base avec des données réalistes pour les espaces
   SECRÉTAIRE et INFIRMIÈRE :
     • 25 patients (dont 1 archivé, plusieurs mineurs, nouveaux ce mois)
     • 3 médecins (créés si besoin) avec horaires et une absence
     • ~361 rendez-vous sur 3 semaines, dans tous les statuts
       (aujourd'hui : salle d'attente remplie autour de l'heure d'exécution)
     • historique de constantes (courbes) et 10 alertes
       (critiques / élevées, nouvelles / prises en charge / clôturées)
     • notifications, notes de soins et transmissions, historique des RDV

   ➜ À exécuter dans SSMS (F5), de préférence LE JOUR DE LA PRÉSENTATION,
     30 min à 1 h avant. La « journée de démo » est calée ainsi :
       • lancé entre 08h30 et 17h00 → autour de l'heure actuelle ;
       • lancé avant 08h30          → aujourd'hui à 10h00 ;
       • lancé après 17h00          → le prochain jour ouvré à 10h00.
     (Pour choisir une heure précise, renseignez @Presentation plus bas.)
     Le script peut être relancé autant de fois que nécessaire : il efface d'abord
     ses propres données (patients SC-DEMO-1xx) puis les recrée.

   Prérequis : la base contient déjà les rôles Secrétaire / Infirmier
   (script 01, ou lancer une fois l'application qui le fait toute seule).
   ===================================================================== */

USE master;
GO
-- Ancien nom de base : renommage automatique en CabiNet_DB
IF DB_ID(N'SmartCare_DB') IS NOT NULL AND DB_ID(N'CabiNet_DB') IS NULL
BEGIN
    ALTER DATABASE SmartCare_DB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    ALTER DATABASE SmartCare_DB MODIFY NAME = CabiNet_DB;
    ALTER DATABASE CabiNet_DB SET MULTI_USER;
END
GO
USE CabiNet_DB;
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'dbo.NursingNotes', N'U') IS NULL
   OR NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Username = N'infirmiere')
   OR NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Username = N'secretaire')
BEGIN
    RAISERROR(N'Prérequis manquants : exécutez d''abord 01_Extension_Secretaire_Infirmiere.sql (ou lancez une fois l''application).', 16, 1);
    SET NOEXEC ON;
END
GO

BEGIN TRANSACTION;

/* >>> Heure de la présentation (facultatif), ex. '2026-12-11T14:00:00' ; NULL = automatique <<< */
DECLARE @Presentation DATETIME2(0) = NULL;

DECLARE @real DATETIME2(0) = SYSDATETIME();
DECLARE @now DATETIME2(0) = @Presentation;
IF @now IS NULL
BEGIN
    IF CAST(@real AS TIME) BETWEEN '08:30' AND '17:00'
        SET @now = @real;
    ELSE IF CAST(@real AS TIME) < '08:30'
        SET @now = DATEADD(HOUR, 10, CAST(CAST(@real AS DATE) AS DATETIME2(0)));
    ELSE
    BEGIN
        SET @now = DATEADD(HOUR, 10, CAST(DATEADD(DAY, 1, CAST(@real AS DATE)) AS DATETIME2(0)));
        IF DATEDIFF(DAY, '19000107', CAST(@now AS DATE)) % 7 = 0 SET @now = DATEADD(DAY, 1, @now); -- pas le dimanche
    END
END
PRINT N'Journée de démonstration calée sur : ' + CONVERT(NVARCHAR(20), @now, 120);
DECLARE @today DATE = CAST(@now AS DATE);
DECLARE @base DATETIME2(0) = DATEADD(MINUTE, (DATEDIFF(MINUTE, CAST(@today AS DATETIME2(0)), @now) / 30) * 30,
                                     CAST(@today AS DATETIME2(0)));
DECLARE @sec INT = (SELECT UserId FROM dbo.Users WHERE Username = N'secretaire');
DECLARE @nurse INT = (SELECT UserId FROM dbo.Users WHERE Username = N'infirmiere');

/* ---------------------------------------------------------------------
   0. NETTOYAGE DES DONNÉES DE DÉMO PRÉCÉDENTES (script relançable)
   --------------------------------------------------------------------- */
DECLARE @demo TABLE (PatientId INT PRIMARY KEY);
INSERT INTO @demo SELECT PatientId FROM dbo.Patients WHERE MedicalRecordNumber LIKE N'SC-DEMO-1__';

DECLARE @demoAppts TABLE (AppointmentId INT PRIMARY KEY);
INSERT INTO @demoAppts
SELECT AppointmentId FROM dbo.Appointments
WHERE PatientId IN (SELECT PatientId FROM @demo) OR PatientPhoneSnapshot LIKE N'+216 99 000 1__';

DELETE FROM dbo.PrescriptionItems WHERE PrescriptionId IN
    (SELECT PrescriptionId FROM dbo.Prescriptions WHERE PatientId IN (SELECT PatientId FROM @demo));
DELETE FROM dbo.Prescriptions WHERE PatientId IN (SELECT PatientId FROM @demo);
DELETE FROM dbo.MedicalNotifications WHERE MedicalAlertId IN
    (SELECT MedicalAlertId FROM dbo.MedicalAlerts WHERE PatientId IN (SELECT PatientId FROM @demo));
DELETE FROM dbo.MedicalAlerts WHERE PatientId IN (SELECT PatientId FROM @demo);
DELETE FROM dbo.MedicalMeasurements WHERE PatientId IN (SELECT PatientId FROM @demo);
DELETE FROM dbo.MedicalObservations WHERE PatientId IN (SELECT PatientId FROM @demo);
DELETE FROM dbo.MedicalAccessLogs WHERE PatientId IN (SELECT PatientId FROM @demo);
DELETE FROM dbo.NursingNotes WHERE PatientId IN (SELECT PatientId FROM @demo);
DELETE FROM dbo.Consultations WHERE PatientId IN (SELECT PatientId FROM @demo)
                                 OR AppointmentId IN (SELECT AppointmentId FROM @demoAppts);
DELETE FROM dbo.AppointmentHistory WHERE AppointmentId IN (SELECT AppointmentId FROM @demoAppts);
DELETE FROM dbo.Appointments WHERE AppointmentId IN (SELECT AppointmentId FROM @demoAppts);
DELETE FROM dbo.Patients WHERE PatientId IN (SELECT PatientId FROM @demo);

/* ---------------------------------------------------------------------
   1. MÉDECINS : au moins 3 (créés si besoin, mot de passe Medecin@2026)
   --------------------------------------------------------------------- */
DECLARE @doctorRole INT = (SELECT TOP 1 RoleId FROM dbo.Roles
                           WHERE RoleName LIKE N'%decin%' OR RoleName LIKE N'%doctor%' ORDER BY RoleId);

IF NOT EXISTS (SELECT 1 FROM dbo.Specialties WHERE Name = N'Médecine générale')
    INSERT INTO dbo.Specialties (Name, Description, IsActive) VALUES (N'Médecine générale', NULL, 1);
IF NOT EXISTS (SELECT 1 FROM dbo.Specialties WHERE Name = N'Cardiologie')
    INSERT INTO dbo.Specialties (Name, Description, IsActive) VALUES (N'Cardiologie', NULL, 1);
IF NOT EXISTS (SELECT 1 FROM dbo.Specialties WHERE Name = N'Pédiatrie')
    INSERT INTO dbo.Specialties (Name, Description, IsActive) VALUES (N'Pédiatrie', NULL, 1);

DECLARE @doctorCount INT = (SELECT COUNT(*) FROM dbo.Users u JOIN dbo.Roles r ON r.RoleId = u.RoleId
                            WHERE u.IsActive = 1 AND (r.RoleName LIKE N'%decin%' OR r.RoleName LIKE N'%doctor%'));

IF @doctorCount < 3 AND NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Username = N'dr.gharbi')
BEGIN
    INSERT INTO dbo.Users (FirstName, LastName, Email, Username, PasswordHash, RoleId, IsActive)
    VALUES (N'Leila', N'Gharbi', N'dr.gharbi@cabinet.tn', N'dr.gharbi', N'PBKDF2-SHA1$210000$49zzIym+vqDDm/qMWk4LaA==$iB3QE+QMRxXFen1WvrRIis/1HFBSIb2SS1cGBzHziCg=', @doctorRole, 1);
    INSERT INTO dbo.DoctorProfiles (DoctorId, SpecialtyId, ProfessionalPhone, IsAvailable)
    SELECT UserId, (SELECT SpecialtyId FROM dbo.Specialties WHERE Name = N'Cardiologie'), N'71 100 200', 1
    FROM dbo.Users WHERE Username = N'dr.gharbi';
    SET @doctorCount = @doctorCount + 1;
END
IF @doctorCount < 3 AND NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Username = N'dr.haddad')
BEGIN
    INSERT INTO dbo.Users (FirstName, LastName, Email, Username, PasswordHash, RoleId, IsActive)
    VALUES (N'Sami', N'Haddad', N'dr.haddad@cabinet.tn', N'dr.haddad', N'PBKDF2-SHA1$210000$49zzIym+vqDDm/qMWk4LaA==$iB3QE+QMRxXFen1WvrRIis/1HFBSIb2SS1cGBzHziCg=', @doctorRole, 1);
    INSERT INTO dbo.DoctorProfiles (DoctorId, SpecialtyId, ProfessionalPhone, IsAvailable)
    SELECT UserId, (SELECT SpecialtyId FROM dbo.Specialties WHERE Name = N'Pédiatrie'), N'71 100 300', 1
    FROM dbo.Users WHERE Username = N'dr.haddad';
    SET @doctorCount = @doctorCount + 1;
END
IF @doctorCount < 3 AND NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Username = N'dr.mansour')
BEGIN
    INSERT INTO dbo.Users (FirstName, LastName, Email, Username, PasswordHash, RoleId, IsActive)
    VALUES (N'Karim', N'Mansour', N'dr.mansour@cabinet.tn', N'dr.mansour', N'PBKDF2-SHA1$210000$49zzIym+vqDDm/qMWk4LaA==$iB3QE+QMRxXFen1WvrRIis/1HFBSIb2SS1cGBzHziCg=', @doctorRole, 1);
    INSERT INTO dbo.DoctorProfiles (DoctorId, SpecialtyId, ProfessionalPhone, IsAvailable)
    SELECT UserId, (SELECT SpecialtyId FROM dbo.Specialties WHERE Name = N'Médecine générale'), N'71 100 100', 1
    FROM dbo.Users WHERE Username = N'dr.mansour';
END

CREATE TABLE #Docs (Idx INT PRIMARY KEY, UserId INT);
INSERT INTO #Docs
SELECT TOP 3 ROW_NUMBER() OVER (ORDER BY u.UserId), u.UserId
FROM dbo.Users u JOIN dbo.Roles r ON r.RoleId = u.RoleId
WHERE u.IsActive = 1 AND (r.RoleName LIKE N'%decin%' OR r.RoleName LIKE N'%doctor%')
ORDER BY u.UserId;

UPDATE dp SET IsAvailable = 1 FROM dbo.DoctorProfiles dp JOIN #Docs d ON d.UserId = dp.DoctorId;

/* Horaires types pour les médecins qui n'en ont pas. */
INSERT INTO dbo.DoctorWorkingHours (DoctorId, DayOfWeek, StartTime, EndTime, SlotMinutes, IsActive)
SELECT d.UserId, h.DayOfWeek, h.StartTime, h.EndTime, 30, 1
FROM #Docs d
CROSS JOIN (VALUES (1,'08:00','12:00'),(1,'14:00','18:00'),(2,'08:00','12:00'),(2,'14:00','18:00'),
                   (3,'08:00','12:00'),(3,'14:00','18:00'),(4,'08:00','12:00'),(4,'14:00','18:00'),
                   (5,'08:00','12:00'),(5,'14:00','18:00'),(6,'08:00','13:00')) h(DayOfWeek, StartTime, EndTime)
WHERE NOT EXISTS (SELECT 1 FROM dbo.DoctorWorkingHours w WHERE w.DoctorId = d.UserId);

/* ---------------------------------------------------------------------
   2. CALENDRIER (jours ouvrés, dimanches exclus ; 0 = aujourd'hui)
   --------------------------------------------------------------------- */
CREATE TABLE #Days (Idx INT PRIMARY KEY, D DATE);
INSERT INTO #Days VALUES (0, @today);
DECLARE @i INT = 1, @d DATE = @today;
WHILE @i <= 14
BEGIN
    SET @d = DATEADD(DAY, 1, @d);
    IF DATEDIFF(DAY, '19000107', @d) % 7 <> 0 BEGIN INSERT INTO #Days VALUES (@i, @d); SET @i = @i + 1; END
END
SELECT @i = -1, @d = @today;
WHILE @i >= -14
BEGIN
    SET @d = DATEADD(DAY, -1, @d);
    IF DATEDIFF(DAY, '19000107', @d) % 7 <> 0 BEGIN INSERT INTO #Days VALUES (@i, @d); SET @i = @i - 1; END
END

/* Absence de démonstration : 3e médecin, jours ouvrés +3 et +4 (formation). */
DECLARE @absDoc INT = (SELECT UserId FROM #Docs WHERE Idx = 3);
DECLARE @absStart DATETIME2(0) = DATEADD(HOUR, 8, CAST((SELECT D FROM #Days WHERE Idx = 3) AS DATETIME2(0)));
DECLARE @absEnd DATETIME2(0) = DATEADD(HOUR, 18, CAST((SELECT D FROM #Days WHERE Idx = 4) AS DATETIME2(0)));
IF @absDoc IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.DoctorAbsences
                                       WHERE DoctorId = @absDoc AND StartDate < @absEnd AND EndDate > @absStart)
    INSERT INTO dbo.DoctorAbsences (DoctorId, StartDate, EndDate, Reason, CreatedByUserId, CreatedAt)
    VALUES (@absDoc, @absStart, @absEnd, N'Formation (congrès médical)', @sec, @now);

/* ---------------------------------------------------------------------
   3. PATIENTS
   --------------------------------------------------------------------- */
INSERT INTO dbo.Patients (MedicalRecordNumber, FirstName, LastName, DateOfBirth, Gender, Phone, Email, Address,
                          EmergencyContactName, EmergencyContactPhone, CreatedByUserId, CreatedAt, UpdatedAt, IsActive)
SELECT v.Mrn, v.FirstName, v.LastName, v.Dob, v.Gender, v.Phone, v.Email, v.Address, v.EcName, v.EcPhone,
       @sec, DATEADD(DAY, -v.CreatedDaysAgo, @now), NULL, v.IsActive
FROM (VALUES
    (N'SC-DEMO-101', N'Hédi', N'BEN AMOR', '1956-04-12', N'Homme', N'+216 20 300 100', N'hedi.amor@mail.tn', N'10 rue de la République, Tunis', N'Sonia Ben Amor', N'+216 50 400 200', 120, 1),
    (N'SC-DEMO-102', N'Leila', N'CHAABANE', '1968-09-03', N'Femme', N'+216 21 301 107', N'leila.chaabane@mail.tn', N'11 rue de la République, Ariana', N'Karim Chaabane', N'+216 51 401 201', 95, 1),
    (N'SC-DEMO-103', N'Adam', N'MZOUGHI', '2018-02-20', N'Homme', N'+216 22 302 114', NULL, N'12 rue de la République, La Marsa', N'Ines Mzoughi (mère)', N'+216 52 402 202', 60, 1),
    (N'SC-DEMO-104', N'Habib', N'KHEMIRI', '1949-11-30', N'Homme', N'+216 23 303 121', N'habib.khemiri@mail.tn', N'13 rue de la République, Ben Arous', N'Nadia Khemiri', N'+216 53 403 203', 200, 1),
    (N'SC-DEMO-105', N'Rim', N'SAIDI', '1992-06-15', N'Femme', N'+216 24 304 128', N'rim.saidi@mail.tn', N'14 rue de la République, Tunis', NULL, NULL, 40, 1),
    (N'SC-DEMO-106', N'Amel', N'DRIDI', '1975-01-08', N'Femme', N'+216 25 305 135', NULL, N'15 rue de la République, Manouba', N'Walid Dridi', N'+216 55 405 205', 15, 1),
    (N'SC-DEMO-107', N'Mounir', N'JEBALI', '1961-07-22', N'Homme', N'+216 26 306 142', N'mounir.jebali@mail.tn', N'16 rue de la République, Bardo', N'Hela Jebali', N'+216 56 406 206', 180, 1),
    (N'SC-DEMO-108', N'Yasmine', N'FERCHICHI', '2001-03-11', N'Femme', N'+216 27 307 149', N'yasmine.ferchichi@mail.tn', N'17 rue de la République, Ariana', NULL, NULL, 8, 1),
    (N'SC-DEMO-109', N'Slim', N'HAMDI', '1983-12-02', N'Homme', N'+216 28 308 156', NULL, N'18 rue de la République, Tunis', NULL, NULL, 70, 1),
    (N'SC-DEMO-110', N'Najet', N'ZOUARI', '1958-05-27', N'Femme', N'+216 29 309 163', N'najet.zouari@mail.tn', N'19 rue de la République, Sfax', N'Ali Zouari', N'+216 59 409 209', 150, 1),
    (N'SC-DEMO-111', N'Omar', N'TLILI', '2012-10-05', N'Homme', N'+216 20 310 170', N'omar.tlili@mail.tn', N'20 rue de la République, Ezzahra', N'Samia Tlili (mère)', N'+216 50 410 210', 12, 1),
    (N'SC-DEMO-112', N'Faten', N'BOUAZIZ', '1990-08-19', N'Femme', N'+216 21 311 177', NULL, N'21 rue de la République, Tunis', NULL, NULL, 33, 1),
    (N'SC-DEMO-113', N'Ridha', N'GUESMI', '1972-02-14', N'Homme', N'+216 22 312 184', N'ridha.guesmi@mail.tn', N'22 rue de la République, Mégrine', N'Olfa Guesmi', N'+216 52 412 212', 90, 1),
    (N'SC-DEMO-114', N'Sana', N'MEJRI', '1987-04-01', N'Femme', N'+216 23 313 191', N'sana.mejri@mail.tn', N'23 rue de la République, Ariana', NULL, NULL, 5, 1),
    (N'SC-DEMO-115', N'Kamel', N'OUESLATI', '1953-09-09', N'Homme', N'+216 24 314 198', NULL, N'24 rue de la République, Tunis', N'Mehdi Oueslati', N'+216 54 414 214', 250, 1),
    (N'SC-DEMO-116', N'Ines', N'BACCAR', '1995-12-24', N'Femme', N'+216 25 315 205', N'ines.baccar@mail.tn', N'25 rue de la République, La Soukra', NULL, NULL, 20, 1),
    (N'SC-DEMO-117', N'Lotfi', N'ARFAOUI', '1966-06-30', N'Homme', N'+216 26 316 212', N'lotfi.arfaoui@mail.tn', N'26 rue de la République, Radès', N'Dalila Arfaoui', N'+216 56 416 216', 110, 1),
    (N'SC-DEMO-118', N'Mariem', N'HADDAD', '2016-01-17', N'Femme', N'+216 27 317 219', NULL, N'27 rue de la République, Tunis', N'Anis Haddad (père)', N'+216 57 417 217', 3, 1),
    (N'SC-DEMO-119', N'Tarek', N'NASRI', '1979-03-25', N'Homme', N'+216 28 318 226', N'tarek.nasri@mail.tn', N'28 rue de la République, Manouba', NULL, NULL, 75, 1),
    (N'SC-DEMO-120', N'Wafa', N'KSOURI', '1984-10-10', N'Femme', N'+216 29 319 233', N'wafa.ksouri@mail.tn', N'29 rue de la République, Bizerte', N'Hatem Ksouri', N'+216 59 419 219', 45, 1),
    (N'SC-DEMO-121', N'Fethi', N'LABIDI', '1945-08-08', N'Homme', N'+216 20 320 240', NULL, N'30 rue de la République, Tunis', N'Rania Labidi', N'+216 50 420 220', 300, 1),
    (N'SC-DEMO-122', N'Olfa', N'CHERNI', '1998-11-11', N'Femme', N'+216 21 321 247', N'olfa.cherni@mail.tn', N'31 rue de la République, Ariana', NULL, NULL, 2, 1),
    (N'SC-DEMO-123', N'Bilel', N'REZGUI', '1991-05-05', N'Homme', N'+216 22 322 254', N'bilel.rezgui@mail.tn', N'32 rue de la République, Tunis', NULL, NULL, 55, 1),
    (N'SC-DEMO-124', N'Hayet', N'SOUISSI', '1963-02-28', N'Femme', N'+216 23 323 261', NULL, N'33 rue de la République, Nabeul', N'Moez Souissi', N'+216 53 423 223', 130, 1),
    (N'SC-DEMO-125', N'Aziz', N'MANSOURI', '1970-07-07', N'Homme', N'+216 24 324 268', N'aziz.mansouri@mail.tn', N'34 rue de la République, Tunis', NULL, NULL, 400, 0)
) v(Mrn, FirstName, LastName, Dob, Gender, Phone, Email, Address, EcName, EcPhone, CreatedDaysAgo, IsActive);

/* ---------------------------------------------------------------------
   4. RENDEZ-VOUS
   --------------------------------------------------------------------- */
INSERT INTO dbo.Appointments (PatientId, DoctorId, PatientNameSnapshot, PatientPhoneSnapshot, AppointmentDate,
                              DurationMinutes, Reason, Status, CreatedByUserId, CreatedAt, UpdatedAt, Notes)
SELECT p.PatientId, doc.UserId,
       COALESCE(p.LastName + N' ' + p.FirstName, v.WalkName),
       COALESCE(p.Phone, v.WalkPhone),
       x.Start, v.Duration, v.Reason, v.Status, @sec,
       CASE WHEN DATEADD(DAY, -4, x.Start) < @now THEN DATEADD(DAY, -4, x.Start) ELSE @now END,
       CASE v.Status
            WHEN N'CheckedIn' THEN DATEADD(MINUTE, -ISNULL(v.WaitMin, 5), @now)
            WHEN N'Completed' THEN DATEADD(MINUTE, v.Duration, x.Start)
            WHEN N'NoShow' THEN DATEADD(MINUTE, 20, x.Start)
            WHEN N'Cancelled' THEN DATEADD(DAY, -1, x.Start)
            WHEN N'Confirmed' THEN DATEADD(DAY, -1, x.Start)
            ELSE NULL END,
       CASE WHEN v.Note IS NULL THEN NULL ELSE N'Annulé : ' + v.Note END
FROM (VALUES
    (N'SC-DEMO-108', NULL, NULL, 1, 'D', -12, 510, 30, N'Vaccination', N'NoShow', NULL, NULL),
    (N'SC-DEMO-119', NULL, NULL, 1, 'D', -12, 840, 30, N'Vaccination', N'Completed', NULL, NULL),
    (N'SC-DEMO-120', NULL, NULL, 1, 'D', -12, 900, 30, N'Toux persistante', N'NoShow', NULL, NULL),
    (N'SC-DEMO-117', NULL, NULL, 1, 'D', -12, 1020, 30, N'Vaccination', N'Completed', NULL, NULL),
    (N'SC-DEMO-116', NULL, NULL, 1, 'D', -12, 1050, 30, N'Vaccination', N'Completed', NULL, NULL),
    (N'SC-DEMO-101', NULL, NULL, 2, 'D', -12, 510, 30, N'Première consultation', N'NoShow', NULL, NULL),
    (N'SC-DEMO-122', NULL, NULL, 2, 'D', -12, 570, 30, N'Suivi diabète', N'Completed', NULL, NULL),
    (N'SC-DEMO-115', NULL, NULL, 2, 'D', -12, 600, 30, N'Renouvellement d''ordonnance', N'Completed', NULL, NULL),
    (N'SC-DEMO-118', NULL, NULL, 2, 'D', -12, 690, 30, N'Douleurs abdominales', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-113', NULL, NULL, 2, 'D', -12, 990, 30, N'Renouvellement d''ordonnance', N'Completed', NULL, NULL),
    (N'SC-DEMO-121', NULL, NULL, 3, 'D', -12, 540, 30, N'Résultats d''analyses', N'Completed', NULL, NULL),
    (N'SC-DEMO-102', NULL, NULL, 3, 'D', -12, 600, 30, N'Renouvellement d''ordonnance', N'NoShow', NULL, NULL),
    (N'SC-DEMO-109', NULL, NULL, 3, 'D', -12, 690, 30, N'Consultation de contrôle', N'Completed', NULL, NULL),
    (N'SC-DEMO-111', NULL, NULL, 3, 'D', -12, 870, 30, N'Douleurs abdominales', N'NoShow', NULL, NULL),
    (N'SC-DEMO-114', NULL, NULL, 3, 'D', -12, 900, 30, N'Certificat médical', N'NoShow', NULL, NULL),
    (N'SC-DEMO-117', NULL, NULL, 1, 'D', -11, 600, 30, N'Vaccination', N'NoShow', NULL, NULL),
    (N'SC-DEMO-108', NULL, NULL, 1, 'D', -11, 660, 30, N'Consultation', N'Completed', NULL, NULL),
    (N'SC-DEMO-119', NULL, NULL, 1, 'D', -11, 690, 30, N'Consultation de contrôle', N'NoShow', NULL, NULL),
    (N'SC-DEMO-123', NULL, NULL, 1, 'D', -11, 840, 30, N'Suivi hypertension', N'Completed', NULL, NULL),
    (N'SC-DEMO-118', NULL, NULL, 1, 'D', -11, 870, 30, N'Consultation de contrôle', N'NoShow', NULL, NULL),
    (N'SC-DEMO-116', NULL, NULL, 1, 'D', -11, 960, 30, N'Bilan annuel', N'Completed', NULL, NULL),
    (N'SC-DEMO-124', NULL, NULL, 1, 'D', -11, 990, 30, N'Certificat médical', N'Completed', NULL, NULL),
    (N'SC-DEMO-111', NULL, NULL, 1, 'D', -11, 1020, 30, N'Première consultation', N'Completed', NULL, NULL),
    (N'SC-DEMO-121', NULL, NULL, 2, 'D', -11, 480, 30, N'Fièvre', N'NoShow', NULL, NULL),
    (N'SC-DEMO-106', NULL, NULL, 2, 'D', -11, 540, 30, N'Résultats d''analyses', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-115', NULL, NULL, 2, 'D', -11, 570, 30, N'Douleurs abdominales', N'Completed', NULL, NULL),
    (N'SC-DEMO-122', NULL, NULL, 2, 'D', -11, 600, 30, N'Toux persistante', N'NoShow', NULL, NULL),
    (N'SC-DEMO-109', NULL, NULL, 2, 'D', -11, 660, 30, N'Consultation', N'Completed', NULL, NULL),
    (N'SC-DEMO-105', NULL, NULL, 2, 'D', -11, 900, 30, N'Toux persistante', N'Completed', NULL, NULL),
    (N'SC-DEMO-102', NULL, NULL, 2, 'D', -11, 960, 30, N'Bilan annuel', N'Completed', NULL, NULL),
    (N'SC-DEMO-120', NULL, NULL, 2, 'D', -11, 1050, 30, N'Suivi hypertension', N'Completed', NULL, NULL),
    (N'SC-DEMO-113', NULL, NULL, 3, 'D', -11, 510, 30, N'Consultation', N'Completed', NULL, NULL),
    (N'SC-DEMO-101', NULL, NULL, 3, 'D', -11, 570, 30, N'Vaccination', N'Completed', NULL, NULL),
    (N'SC-DEMO-112', NULL, NULL, 3, 'D', -11, 600, 30, N'Consultation de contrôle', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-114', NULL, NULL, 3, 'D', -11, 630, 30, N'Suivi diabète', N'Completed', NULL, NULL),
    (N'SC-DEMO-103', NULL, NULL, 3, 'D', -11, 690, 30, N'Toux persistante', N'Completed', NULL, NULL),
    (N'SC-DEMO-110', NULL, NULL, 3, 'D', -11, 900, 30, N'Première consultation', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-107', NULL, NULL, 3, 'D', -11, 1020, 30, N'Renouvellement d''ordonnance', N'Completed', NULL, NULL),
    (N'SC-DEMO-104', NULL, NULL, 3, 'D', -11, 1050, 30, N'Suivi hypertension', N'Completed', NULL, NULL),
    (N'SC-DEMO-110', NULL, NULL, 1, 'D', -10, 540, 30, N'Première consultation', N'Completed', NULL, NULL),
    (N'SC-DEMO-106', NULL, NULL, 1, 'D', -10, 840, 30, N'Toux persistante', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-121', NULL, NULL, 1, 'D', -10, 870, 30, N'Certificat médical', N'Completed', NULL, NULL),
    (N'SC-DEMO-115', NULL, NULL, 1, 'D', -10, 930, 30, N'Douleurs abdominales', N'NoShow', NULL, NULL),
    (N'SC-DEMO-108', NULL, NULL, 1, 'D', -10, 1020, 30, N'Consultation de contrôle', N'Completed', NULL, NULL),
    (N'SC-DEMO-117', NULL, NULL, 1, 'D', -10, 1050, 30, N'Consultation', N'NoShow', NULL, NULL),
    (N'SC-DEMO-114', NULL, NULL, 2, 'D', -10, 480, 30, N'Fièvre', N'Completed', NULL, NULL),
    (N'SC-DEMO-116', NULL, NULL, 2, 'D', -10, 690, 30, N'Fièvre', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-123', NULL, NULL, 2, 'D', -10, 840, 30, N'Toux persistante', N'Completed', NULL, NULL),
    (N'SC-DEMO-103', NULL, NULL, 2, 'D', -10, 930, 30, N'Douleurs abdominales', N'Completed', NULL, NULL),
    (N'SC-DEMO-105', NULL, NULL, 2, 'D', -10, 960, 30, N'Renouvellement d''ordonnance', N'Completed', NULL, NULL),
    (N'SC-DEMO-113', NULL, NULL, 2, 'D', -10, 990, 30, N'Première consultation', N'Completed', NULL, NULL),
    (N'SC-DEMO-124', NULL, NULL, 2, 'D', -10, 1020, 30, N'Certificat médical', N'Completed', NULL, NULL),
    (N'SC-DEMO-119', NULL, NULL, 3, 'D', -10, 480, 30, N'Consultation', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-118', NULL, NULL, 3, 'D', -10, 540, 30, N'Première consultation', N'NoShow', NULL, NULL),
    (N'SC-DEMO-107', NULL, NULL, 3, 'D', -10, 660, 30, N'Première consultation', N'Completed', NULL, NULL),
    (N'SC-DEMO-101', NULL, NULL, 3, 'D', -10, 900, 30, N'Douleurs abdominales', N'Completed', NULL, NULL),
    (N'SC-DEMO-104', NULL, NULL, 3, 'D', -10, 1020, 30, N'Douleurs abdominales', N'Completed', NULL, NULL),
    (N'SC-DEMO-114', NULL, NULL, 1, 'D', -9, 540, 30, N'Consultation de contrôle', N'Completed', NULL, NULL),
    (N'SC-DEMO-113', NULL, NULL, 1, 'D', -9, 600, 30, N'Renouvellement d''ordonnance', N'Completed', NULL, NULL),
    (N'SC-DEMO-106', NULL, NULL, 1, 'D', -9, 630, 30, N'Fièvre', N'Completed', NULL, NULL),
    (N'SC-DEMO-117', NULL, NULL, 1, 'D', -9, 660, 30, N'Suivi hypertension', N'Completed', NULL, NULL),
    (N'SC-DEMO-112', NULL, NULL, 1, 'D', -9, 900, 30, N'Fièvre', N'Completed', NULL, NULL),
    (N'SC-DEMO-104', NULL, NULL, 1, 'D', -9, 990, 30, N'Douleurs abdominales', N'Completed', NULL, NULL),
    (N'SC-DEMO-116', NULL, NULL, 2, 'D', -9, 480, 30, N'Toux persistante', N'Completed', NULL, NULL),
    (N'SC-DEMO-108', NULL, NULL, 2, 'D', -9, 510, 30, N'Renouvellement d''ordonnance', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-109', NULL, NULL, 2, 'D', -9, 570, 30, N'Première consultation', N'Completed', NULL, NULL),
    (N'SC-DEMO-119', NULL, NULL, 2, 'D', -9, 690, 30, N'Suivi diabète', N'Completed', NULL, NULL),
    (N'SC-DEMO-102', NULL, NULL, 2, 'D', -9, 990, 30, N'Résultats d''analyses', N'Completed', NULL, NULL),
    (N'SC-DEMO-120', NULL, NULL, 2, 'D', -9, 1020, 30, N'Bilan annuel', N'Completed', NULL, NULL),
    (N'SC-DEMO-107', NULL, NULL, 2, 'D', -9, 1050, 30, N'Vaccination', N'Completed', NULL, NULL),
    (N'SC-DEMO-103', NULL, NULL, 3, 'D', -9, 510, 30, N'Toux persistante', N'Completed', NULL, NULL),
    (N'SC-DEMO-118', NULL, NULL, 3, 'D', -9, 540, 30, N'Suivi hypertension', N'Completed', NULL, NULL),
    (N'SC-DEMO-105', NULL, NULL, 3, 'D', -9, 600, 30, N'Résultats d''analyses', N'Completed', NULL, NULL),
    (N'SC-DEMO-110', NULL, NULL, 3, 'D', -9, 660, 30, N'Renouvellement d''ordonnance', N'Completed', NULL, NULL),
    (N'SC-DEMO-111', NULL, NULL, 3, 'D', -9, 960, 30, N'Consultation de contrôle', N'Completed', NULL, NULL),
    (N'SC-DEMO-101', NULL, NULL, 3, 'D', -9, 1020, 30, N'Toux persistante', N'Completed', NULL, NULL),
    (N'SC-DEMO-122', NULL, NULL, 3, 'D', -9, 1050, 30, N'Consultation', N'Completed', NULL, NULL),
    (N'SC-DEMO-104', NULL, NULL, 1, 'D', -8, 480, 30, N'Vaccination', N'Completed', NULL, NULL),
    (N'SC-DEMO-113', NULL, NULL, 1, 'D', -8, 510, 30, N'Fièvre', N'Completed', NULL, NULL),
    (N'SC-DEMO-122', NULL, NULL, 1, 'D', -8, 570, 30, N'Bilan annuel', N'Completed', NULL, NULL),
    (N'SC-DEMO-123', NULL, NULL, 1, 'D', -8, 600, 30, N'Certificat médical', N'Completed', NULL, NULL),
    (N'SC-DEMO-112', NULL, NULL, 1, 'D', -8, 1050, 30, N'Vaccination', N'Completed', NULL, NULL),
    (N'SC-DEMO-111', NULL, NULL, 2, 'D', -8, 510, 30, N'Renouvellement d''ordonnance', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-102', NULL, NULL, 2, 'D', -8, 600, 30, N'Certificat médical', N'Completed', NULL, NULL),
    (N'SC-DEMO-101', NULL, NULL, 2, 'D', -8, 630, 30, N'Renouvellement d''ordonnance', N'Completed', NULL, NULL),
    (N'SC-DEMO-116', NULL, NULL, 2, 'D', -8, 660, 30, N'Toux persistante', N'Completed', NULL, NULL),
    (N'SC-DEMO-120', NULL, NULL, 2, 'D', -8, 840, 30, N'Résultats d''analyses', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-121', NULL, NULL, 2, 'D', -8, 900, 30, N'Vaccination', N'Completed', NULL, NULL),
    (N'SC-DEMO-103', NULL, NULL, 2, 'D', -8, 990, 30, N'Renouvellement d''ordonnance', N'Completed', NULL, NULL),
    (N'SC-DEMO-108', NULL, NULL, 2, 'D', -8, 1020, 30, N'Bilan annuel', N'Completed', NULL, NULL),
    (N'SC-DEMO-107', NULL, NULL, 3, 'D', -8, 480, 30, N'Vaccination', N'Completed', NULL, NULL),
    (N'SC-DEMO-114', NULL, NULL, 3, 'D', -8, 510, 30, N'Vaccination', N'Completed', NULL, NULL),
    (N'SC-DEMO-109', NULL, NULL, 3, 'D', -8, 630, 30, N'Certificat médical', N'Completed', NULL, NULL),
    (N'SC-DEMO-119', NULL, NULL, 3, 'D', -8, 870, 30, N'Certificat médical', N'Completed', NULL, NULL),
    (N'SC-DEMO-118', NULL, NULL, 3, 'D', -8, 990, 30, N'Suivi hypertension', N'Completed', NULL, NULL),
    (N'SC-DEMO-113', NULL, NULL, 1, 'D', -7, 480, 30, N'Toux persistante', N'NoShow', NULL, NULL),
    (N'SC-DEMO-105', NULL, NULL, 1, 'D', -7, 840, 30, N'Consultation', N'Completed', NULL, NULL),
    (N'SC-DEMO-110', NULL, NULL, 1, 'D', -7, 900, 30, N'Certificat médical', N'Completed', NULL, NULL),
    (N'SC-DEMO-111', NULL, NULL, 1, 'D', -7, 930, 30, N'Suivi hypertension', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-123', NULL, NULL, 1, 'D', -7, 960, 30, N'Suivi hypertension', N'Completed', NULL, NULL),
    (N'SC-DEMO-122', NULL, NULL, 1, 'D', -7, 1020, 30, N'Douleurs abdominales', N'Completed', NULL, NULL),
    (N'SC-DEMO-101', NULL, NULL, 2, 'D', -7, 480, 30, N'Suivi diabète', N'Completed', NULL, NULL),
    (N'SC-DEMO-121', NULL, NULL, 2, 'D', -7, 630, 30, N'Suivi diabète', N'Completed', NULL, NULL),
    (N'SC-DEMO-107', NULL, NULL, 2, 'D', -7, 840, 30, N'Certificat médical', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-118', NULL, NULL, 2, 'D', -7, 900, 30, N'Toux persistante', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-106', NULL, NULL, 2, 'D', -7, 930, 30, N'Résultats d''analyses', N'Completed', NULL, NULL),
    (N'SC-DEMO-112', NULL, NULL, 2, 'D', -7, 960, 30, N'Renouvellement d''ordonnance', N'NoShow', NULL, NULL),
    (N'SC-DEMO-114', NULL, NULL, 2, 'D', -7, 1050, 30, N'Fièvre', N'Completed', NULL, NULL),
    (N'SC-DEMO-115', NULL, NULL, 3, 'D', -7, 480, 30, N'Douleurs abdominales', N'NoShow', NULL, NULL),
    (N'SC-DEMO-117', NULL, NULL, 3, 'D', -7, 540, 30, N'Première consultation', N'Completed', NULL, NULL),
    (N'SC-DEMO-104', NULL, NULL, 3, 'D', -7, 570, 30, N'Renouvellement d''ordonnance', N'Completed', NULL, NULL),
    (N'SC-DEMO-116', NULL, NULL, 3, 'D', -7, 660, 30, N'Bilan annuel', N'Completed', NULL, NULL),
    (N'SC-DEMO-102', NULL, NULL, 3, 'D', -7, 690, 30, N'Consultation', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-120', NULL, NULL, 3, 'D', -7, 870, 30, N'Bilan annuel', N'Completed', NULL, NULL),
    (N'SC-DEMO-124', NULL, NULL, 3, 'D', -7, 900, 30, N'Consultation', N'Completed', NULL, NULL),
    (N'SC-DEMO-119', NULL, NULL, 3, 'D', -7, 990, 30, N'Douleurs abdominales', N'Completed', NULL, NULL),
    (N'SC-DEMO-118', NULL, NULL, 1, 'D', -6, 510, 30, N'Consultation', N'Completed', NULL, NULL),
    (N'SC-DEMO-120', NULL, NULL, 1, 'D', -6, 540, 30, N'Suivi diabète', N'Completed', NULL, NULL),
    (N'SC-DEMO-106', NULL, NULL, 1, 'D', -6, 570, 30, N'Résultats d''analyses', N'NoShow', NULL, NULL),
    (N'SC-DEMO-121', NULL, NULL, 1, 'D', -6, 630, 30, N'Suivi hypertension', N'Completed', NULL, NULL),
    (N'SC-DEMO-114', NULL, NULL, 1, 'D', -6, 660, 30, N'Bilan annuel', N'Completed', NULL, NULL),
    (N'SC-DEMO-101', NULL, NULL, 1, 'D', -6, 930, 30, N'Première consultation', N'NoShow', NULL, NULL),
    (N'SC-DEMO-108', NULL, NULL, 2, 'D', -6, 480, 30, N'Suivi hypertension', N'Completed', NULL, NULL),
    (N'SC-DEMO-109', NULL, NULL, 2, 'D', -6, 540, 30, N'Consultation de contrôle', N'Completed', NULL, NULL),
    (N'SC-DEMO-102', NULL, NULL, 2, 'D', -6, 630, 30, N'Consultation de contrôle', N'NoShow', NULL, NULL),
    (N'SC-DEMO-111', NULL, NULL, 2, 'D', -6, 840, 30, N'Douleurs abdominales', N'Completed', NULL, NULL),
    (N'SC-DEMO-105', NULL, NULL, 2, 'D', -6, 930, 30, N'Suivi diabète', N'Completed', NULL, NULL),
    (N'SC-DEMO-107', NULL, NULL, 2, 'D', -6, 960, 30, N'Renouvellement d''ordonnance', N'Completed', NULL, NULL),
    (N'SC-DEMO-117', NULL, NULL, 2, 'D', -6, 990, 30, N'Bilan annuel', N'Completed', NULL, NULL),
    (N'SC-DEMO-104', NULL, NULL, 2, 'D', -6, 1050, 30, N'Vaccination', N'Completed', NULL, NULL),
    (N'SC-DEMO-113', NULL, NULL, 3, 'D', -6, 510, 30, N'Première consultation', N'NoShow', NULL, NULL),
    (N'SC-DEMO-123', NULL, NULL, 3, 'D', -6, 570, 30, N'Renouvellement d''ordonnance', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-110', NULL, NULL, 3, 'D', -6, 630, 30, N'Consultation de contrôle', N'Completed', NULL, NULL),
    (N'SC-DEMO-124', NULL, NULL, 3, 'D', -6, 690, 30, N'Résultats d''analyses', N'Completed', NULL, NULL),
    (N'SC-DEMO-115', NULL, NULL, 3, 'D', -6, 840, 30, N'Suivi diabète', N'Completed', NULL, NULL),
    (N'SC-DEMO-112', NULL, NULL, 3, 'D', -6, 900, 30, N'Douleurs abdominales', N'Completed', NULL, NULL),
    (N'SC-DEMO-119', NULL, NULL, 3, 'D', -6, 990, 30, N'Bilan annuel', N'Completed', NULL, NULL),
    (N'SC-DEMO-114', NULL, NULL, 1, 'D', -5, 540, 30, N'Vaccination', N'NoShow', NULL, NULL),
    (N'SC-DEMO-113', NULL, NULL, 1, 'D', -5, 570, 30, N'Fièvre', N'Completed', NULL, NULL),
    (N'SC-DEMO-121', NULL, NULL, 1, 'D', -5, 630, 30, N'Suivi hypertension', N'Completed', NULL, NULL),
    (N'SC-DEMO-116', NULL, NULL, 1, 'D', -5, 690, 30, N'Consultation de contrôle', N'Completed', NULL, NULL),
    (N'SC-DEMO-111', NULL, NULL, 1, 'D', -5, 870, 30, N'Fièvre', N'Completed', NULL, NULL),
    (N'SC-DEMO-109', NULL, NULL, 1, 'D', -5, 960, 30, N'Première consultation', N'Completed', NULL, NULL),
    (N'SC-DEMO-110', NULL, NULL, 1, 'D', -5, 1020, 30, N'Suivi hypertension', N'Completed', NULL, NULL),
    (N'SC-DEMO-104', NULL, NULL, 1, 'D', -5, 1050, 30, N'Vaccination', N'Completed', NULL, NULL),
    (N'SC-DEMO-105', NULL, NULL, 2, 'D', -5, 480, 30, N'Fièvre', N'Completed', NULL, NULL),
    (N'SC-DEMO-124', NULL, NULL, 2, 'D', -5, 630, 30, N'Première consultation', N'Completed', NULL, NULL),
    (N'SC-DEMO-123', NULL, NULL, 2, 'D', -5, 660, 30, N'Douleurs abdominales', N'Completed', NULL, NULL),
    (N'SC-DEMO-117', NULL, NULL, 2, 'D', -5, 840, 30, N'Renouvellement d''ordonnance', N'Completed', NULL, NULL),
    (N'SC-DEMO-120', NULL, NULL, 2, 'D', -5, 900, 30, N'Certificat médical', N'Completed', NULL, NULL),
    (N'SC-DEMO-103', NULL, NULL, 2, 'D', -5, 930, 30, N'Douleurs abdominales', N'Completed', NULL, NULL),
    (N'SC-DEMO-108', NULL, NULL, 2, 'D', -5, 960, 30, N'Vaccination', N'Completed', NULL, NULL),
    (N'SC-DEMO-118', NULL, NULL, 2, 'D', -5, 1020, 30, N'Toux persistante', N'NoShow', NULL, NULL),
    (N'SC-DEMO-115', NULL, NULL, 3, 'D', -5, 480, 30, N'Suivi diabète', N'Completed', NULL, NULL),
    (N'SC-DEMO-122', NULL, NULL, 3, 'D', -5, 510, 30, N'Résultats d''analyses', N'Completed', NULL, NULL),
    (N'SC-DEMO-112', NULL, NULL, 3, 'D', -5, 570, 30, N'Consultation de contrôle', N'Completed', NULL, NULL),
    (N'SC-DEMO-119', NULL, NULL, 3, 'D', -5, 600, 30, N'Douleurs abdominales', N'Completed', NULL, NULL),
    (N'SC-DEMO-101', NULL, NULL, 3, 'D', -5, 630, 30, N'Suivi hypertension', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-106', NULL, NULL, 3, 'D', -5, 900, 30, N'Fièvre', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-102', NULL, NULL, 3, 'D', -5, 990, 30, N'Suivi hypertension', N'Completed', NULL, NULL),
    (N'SC-DEMO-107', NULL, NULL, 3, 'D', -5, 1050, 30, N'Certificat médical', N'Completed', NULL, NULL),
    (N'SC-DEMO-118', NULL, NULL, 1, 'D', -4, 480, 30, N'Suivi diabète', N'Completed', NULL, NULL),
    (N'SC-DEMO-116', NULL, NULL, 1, 'D', -4, 540, 30, N'Renouvellement d''ordonnance', N'Completed', NULL, NULL),
    (N'SC-DEMO-111', NULL, NULL, 1, 'D', -4, 570, 30, N'Vaccination', N'Completed', NULL, NULL),
    (N'SC-DEMO-119', NULL, NULL, 1, 'D', -4, 600, 30, N'Renouvellement d''ordonnance', N'Completed', NULL, NULL),
    (N'SC-DEMO-109', NULL, NULL, 1, 'D', -4, 660, 30, N'Fièvre', N'Completed', NULL, NULL),
    (N'SC-DEMO-105', NULL, NULL, 1, 'D', -4, 1020, 30, N'Toux persistante', N'Completed', NULL, NULL),
    (N'SC-DEMO-123', NULL, NULL, 2, 'D', -4, 570, 30, N'Certificat médical', N'NoShow', NULL, NULL),
    (N'SC-DEMO-113', NULL, NULL, 2, 'D', -4, 600, 30, N'Consultation', N'Completed', NULL, NULL),
    (N'SC-DEMO-121', NULL, NULL, 2, 'D', -4, 630, 30, N'Bilan annuel', N'NoShow', NULL, NULL),
    (N'SC-DEMO-117', NULL, NULL, 2, 'D', -4, 690, 30, N'Douleurs abdominales', N'Completed', NULL, NULL),
    (N'SC-DEMO-115', NULL, NULL, 2, 'D', -4, 840, 30, N'Résultats d''analyses', N'Completed', NULL, NULL),
    (N'SC-DEMO-110', NULL, NULL, 2, 'D', -4, 960, 30, N'Douleurs abdominales', N'Completed', NULL, NULL),
    (N'SC-DEMO-114', NULL, NULL, 2, 'D', -4, 990, 30, N'Fièvre', N'Completed', NULL, NULL),
    (N'SC-DEMO-120', NULL, NULL, 3, 'D', -4, 510, 30, N'Certificat médical', N'Completed', NULL, NULL),
    (N'SC-DEMO-102', NULL, NULL, 3, 'D', -4, 540, 30, N'Suivi diabète', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-101', NULL, NULL, 3, 'D', -4, 600, 30, N'Suivi diabète', N'Completed', NULL, NULL),
    (N'SC-DEMO-122', NULL, NULL, 3, 'D', -4, 630, 30, N'Douleurs abdominales', N'Completed', NULL, NULL),
    (N'SC-DEMO-104', NULL, NULL, 3, 'D', -4, 840, 30, N'Toux persistante', N'Completed', NULL, NULL),
    (N'SC-DEMO-107', NULL, NULL, 3, 'D', -4, 900, 30, N'Bilan annuel', N'Completed', NULL, NULL),
    (N'SC-DEMO-112', NULL, NULL, 3, 'D', -4, 990, 30, N'Première consultation', N'Completed', NULL, NULL),
    (N'SC-DEMO-105', NULL, NULL, 1, 'D', -3, 570, 30, N'Bilan annuel', N'Completed', NULL, NULL),
    (N'SC-DEMO-106', NULL, NULL, 1, 'D', -3, 660, 30, N'Suivi hypertension', N'Completed', NULL, NULL),
    (N'SC-DEMO-124', NULL, NULL, 1, 'D', -3, 840, 30, N'Toux persistante', N'Completed', NULL, NULL),
    (N'SC-DEMO-102', NULL, NULL, 1, 'D', -3, 870, 30, N'Résultats d''analyses', N'Completed', NULL, NULL),
    (N'SC-DEMO-109', NULL, NULL, 1, 'D', -3, 900, 30, N'Douleurs abdominales', N'Completed', NULL, NULL),
    (N'SC-DEMO-116', NULL, NULL, 1, 'D', -3, 930, 30, N'Suivi hypertension', N'Completed', NULL, NULL),
    (N'SC-DEMO-110', NULL, NULL, 1, 'D', -3, 960, 30, N'Toux persistante', N'Completed', NULL, NULL),
    (N'SC-DEMO-101', NULL, NULL, 2, 'D', -3, 600, 30, N'Douleurs abdominales', N'Completed', NULL, NULL),
    (N'SC-DEMO-119', NULL, NULL, 2, 'D', -3, 660, 30, N'Consultation de contrôle', N'NoShow', NULL, NULL),
    (N'SC-DEMO-114', NULL, NULL, 2, 'D', -3, 690, 30, N'Certificat médical', N'Completed', NULL, NULL),
    (N'SC-DEMO-107', NULL, NULL, 2, 'D', -3, 840, 30, N'Suivi hypertension', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-122', NULL, NULL, 2, 'D', -3, 870, 30, N'Fièvre', N'Completed', NULL, NULL),
    (N'SC-DEMO-103', NULL, NULL, 2, 'D', -3, 900, 30, N'Renouvellement d''ordonnance', N'Completed', NULL, NULL),
    (N'SC-DEMO-117', NULL, NULL, 3, 'D', -3, 480, 30, N'Suivi diabète', N'Completed', NULL, NULL),
    (N'SC-DEMO-111', NULL, NULL, 3, 'D', -3, 510, 30, N'Première consultation', N'Completed', NULL, NULL),
    (N'SC-DEMO-121', NULL, NULL, 3, 'D', -3, 540, 30, N'Suivi hypertension', N'Completed', NULL, NULL),
    (N'SC-DEMO-120', NULL, NULL, 3, 'D', -3, 570, 30, N'Fièvre', N'Completed', NULL, NULL),
    (N'SC-DEMO-123', NULL, NULL, 3, 'D', -3, 840, 30, N'Suivi diabète', N'Completed', NULL, NULL),
    (N'SC-DEMO-112', NULL, NULL, 3, 'D', -3, 900, 30, N'Fièvre', N'Completed', NULL, NULL),
    (N'SC-DEMO-118', NULL, NULL, 3, 'D', -3, 960, 30, N'Consultation de contrôle', N'Completed', NULL, NULL),
    (N'SC-DEMO-120', NULL, NULL, 1, 'D', -2, 510, 30, N'Consultation de contrôle', N'Completed', NULL, NULL),
    (N'SC-DEMO-106', NULL, NULL, 1, 'D', -2, 630, 30, N'Certificat médical', N'Completed', NULL, NULL),
    (N'SC-DEMO-108', NULL, NULL, 1, 'D', -2, 660, 30, N'Certificat médical', N'NoShow', NULL, NULL),
    (N'SC-DEMO-101', NULL, NULL, 1, 'D', -2, 900, 30, N'Suivi hypertension', N'Completed', NULL, NULL),
    (N'SC-DEMO-112', NULL, NULL, 1, 'D', -2, 960, 30, N'Renouvellement d''ordonnance', N'Completed', NULL, NULL),
    (N'SC-DEMO-117', NULL, NULL, 1, 'D', -2, 1020, 30, N'Douleurs abdominales', N'Completed', NULL, NULL),
    (N'SC-DEMO-111', NULL, NULL, 2, 'D', -2, 510, 30, N'Fièvre', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-119', NULL, NULL, 2, 'D', -2, 540, 30, N'Vaccination', N'Completed', NULL, NULL),
    (N'SC-DEMO-103', NULL, NULL, 2, 'D', -2, 630, 30, N'Première consultation', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-115', NULL, NULL, 2, 'D', -2, 690, 30, N'Résultats d''analyses', N'Completed', NULL, NULL),
    (N'SC-DEMO-121', NULL, NULL, 2, 'D', -2, 840, 30, N'Fièvre', N'Completed', NULL, NULL),
    (N'SC-DEMO-110', NULL, NULL, 2, 'D', -2, 930, 30, N'Toux persistante', N'Completed', NULL, NULL),
    (N'SC-DEMO-118', NULL, NULL, 2, 'D', -2, 990, 30, N'Consultation de contrôle', N'NoShow', NULL, NULL),
    (N'SC-DEMO-109', NULL, NULL, 2, 'D', -2, 1050, 30, N'Consultation de contrôle', N'Completed', NULL, NULL),
    (N'SC-DEMO-116', NULL, NULL, 3, 'D', -2, 510, 30, N'Toux persistante', N'Completed', NULL, NULL),
    (N'SC-DEMO-123', NULL, NULL, 3, 'D', -2, 540, 30, N'Douleurs abdominales', N'Completed', NULL, NULL),
    (N'SC-DEMO-102', NULL, NULL, 3, 'D', -2, 690, 30, N'Renouvellement d''ordonnance', N'Completed', NULL, NULL),
    (N'SC-DEMO-105', NULL, NULL, 3, 'D', -2, 840, 30, N'Certificat médical', N'Completed', NULL, NULL),
    (N'SC-DEMO-104', NULL, NULL, 3, 'D', -2, 870, 30, N'Résultats d''analyses', N'Completed', NULL, NULL),
    (N'SC-DEMO-117', NULL, NULL, 1, 'D', -1, 510, 30, N'Renouvellement d''ordonnance', N'Completed', NULL, NULL),
    (N'SC-DEMO-124', NULL, NULL, 1, 'D', -1, 870, 30, N'Fièvre', N'Completed', NULL, NULL),
    (N'SC-DEMO-108', NULL, NULL, 1, 'D', -1, 930, 30, N'Fièvre', N'Completed', NULL, NULL),
    (N'SC-DEMO-109', NULL, NULL, 1, 'D', -1, 960, 30, N'Douleurs abdominales', N'Completed', NULL, NULL),
    (N'SC-DEMO-113', NULL, NULL, 1, 'D', -1, 1050, 30, N'Fièvre', N'Completed', NULL, NULL),
    (N'SC-DEMO-120', NULL, NULL, 2, 'D', -1, 510, 30, N'Fièvre', N'Completed', NULL, NULL),
    (N'SC-DEMO-122', NULL, NULL, 2, 'D', -1, 570, 30, N'Suivi diabète', N'Completed', NULL, NULL),
    (N'SC-DEMO-116', NULL, NULL, 2, 'D', -1, 630, 30, N'Douleurs abdominales', N'Completed', NULL, NULL),
    (N'SC-DEMO-121', NULL, NULL, 2, 'D', -1, 690, 30, N'Résultats d''analyses', N'Completed', NULL, NULL),
    (N'SC-DEMO-104', NULL, NULL, 2, 'D', -1, 870, 30, N'Renouvellement d''ordonnance', N'NoShow', NULL, NULL),
    (N'SC-DEMO-106', NULL, NULL, 2, 'D', -1, 960, 30, N'Bilan annuel', N'Completed', NULL, NULL),
    (N'SC-DEMO-114', NULL, NULL, 3, 'D', -1, 540, 30, N'Renouvellement d''ordonnance', N'Completed', NULL, NULL),
    (N'SC-DEMO-105', NULL, NULL, 3, 'D', -1, 840, 30, N'Douleurs abdominales', N'Completed', NULL, NULL),
    (N'SC-DEMO-103', NULL, NULL, 3, 'D', -1, 870, 30, N'Toux persistante', N'Completed', NULL, NULL),
    (N'SC-DEMO-102', NULL, NULL, 3, 'D', -1, 930, 30, N'Toux persistante', N'NoShow', NULL, NULL),
    (N'SC-DEMO-118', NULL, NULL, 3, 'D', -1, 990, 30, N'Consultation', N'Completed', NULL, NULL),
    (N'SC-DEMO-103', NULL, NULL, 1, 'D', 1, 480, 30, N'Consultation', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-108', NULL, NULL, 1, 'D', 1, 540, 30, N'Première consultation', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-120', NULL, NULL, 1, 'D', 1, 570, 30, N'Fièvre', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-121', NULL, NULL, 1, 'D', 1, 600, 30, N'Renouvellement d''ordonnance', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-117', NULL, NULL, 1, 'D', 1, 630, 30, N'Douleurs abdominales', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-102', NULL, NULL, 1, 'D', 1, 840, 30, N'Suivi diabète', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-122', NULL, NULL, 1, 'D', 1, 960, 30, N'Consultation de contrôle', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-123', NULL, NULL, 2, 'D', 1, 480, 30, N'Consultation de contrôle', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-109', NULL, NULL, 2, 'D', 1, 540, 30, N'Douleurs abdominales', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-114', NULL, NULL, 2, 'D', 1, 570, 30, N'Fièvre', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-124', NULL, NULL, 2, 'D', 1, 600, 30, N'Renouvellement d''ordonnance', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-106', NULL, NULL, 2, 'D', 1, 870, 30, N'Fièvre', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-104', NULL, NULL, 2, 'D', 1, 960, 30, N'Consultation', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-113', NULL, NULL, 2, 'D', 1, 1020, 30, N'Consultation de contrôle', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-118', NULL, NULL, 3, 'D', 1, 540, 30, N'Certificat médical', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-111', NULL, NULL, 3, 'D', 1, 570, 30, N'Première consultation', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-107', NULL, NULL, 3, 'D', 1, 630, 30, N'Consultation', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-110', NULL, NULL, 3, 'D', 1, 840, 30, N'Toux persistante', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-105', NULL, NULL, 3, 'D', 1, 990, 30, N'Vaccination', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-119', NULL, NULL, 3, 'D', 1, 1020, 30, N'Fièvre', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-106', NULL, NULL, 1, 'D', 2, 600, 30, N'Consultation de contrôle', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-105', NULL, NULL, 1, 'D', 2, 630, 30, N'Certificat médical', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-103', NULL, NULL, 1, 'D', 2, 900, 30, N'Fièvre', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-124', NULL, NULL, 1, 'D', 2, 960, 30, N'Vaccination', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-101', NULL, NULL, 2, 'D', 2, 510, 30, N'Suivi diabète', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-108', NULL, NULL, 2, 'D', 2, 690, 30, N'Suivi diabète', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-115', NULL, NULL, 2, 'D', 2, 900, 30, N'Vaccination', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-111', NULL, NULL, 2, 'D', 2, 930, 30, N'Douleurs abdominales', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-102', NULL, NULL, 2, 'D', 2, 960, 30, N'Renouvellement d''ordonnance', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-107', NULL, NULL, 3, 'D', 2, 630, 30, N'Fièvre', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-122', NULL, NULL, 3, 'D', 2, 690, 30, N'Vaccination', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-118', NULL, NULL, 3, 'D', 2, 870, 30, N'Fièvre', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-109', NULL, NULL, 3, 'D', 2, 930, 30, N'Consultation', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-101', NULL, NULL, 1, 'D', 3, 540, 30, N'Résultats d''analyses', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-106', NULL, NULL, 1, 'D', 3, 600, 30, N'Première consultation', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-102', NULL, NULL, 1, 'D', 3, 660, 30, N'Consultation de contrôle', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-107', NULL, NULL, 1, 'D', 3, 870, 30, N'Renouvellement d''ordonnance', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-119', NULL, NULL, 2, 'D', 3, 540, 30, N'Résultats d''analyses', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-113', NULL, NULL, 2, 'D', 3, 600, 30, N'Vaccination', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-120', NULL, NULL, 2, 'D', 3, 660, 30, N'Renouvellement d''ordonnance', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-110', NULL, NULL, 2, 'D', 3, 690, 30, N'Douleurs abdominales', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-103', NULL, NULL, 2, 'D', 3, 990, 30, N'Bilan annuel', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-122', NULL, NULL, 1, 'D', 4, 570, 30, N'Toux persistante', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-104', NULL, NULL, 1, 'D', 4, 930, 30, N'Suivi hypertension', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-121', NULL, NULL, 1, 'D', 4, 960, 30, N'Douleurs abdominales', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-114', NULL, NULL, 1, 'D', 4, 990, 30, N'Douleurs abdominales', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-117', NULL, NULL, 2, 'D', 4, 600, 30, N'Douleurs abdominales', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-111', NULL, NULL, 2, 'D', 4, 630, 30, N'Vaccination', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-108', NULL, NULL, 2, 'D', 4, 930, 30, N'Certificat médical', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-106', NULL, NULL, 2, 'D', 4, 960, 30, N'Certificat médical', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-120', NULL, NULL, 1, 'D', 5, 480, 30, N'Consultation', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-121', NULL, NULL, 1, 'D', 5, 900, 30, N'Douleurs abdominales', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-110', NULL, NULL, 1, 'D', 5, 1050, 30, N'Suivi diabète', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-123', NULL, NULL, 2, 'D', 5, 870, 30, N'Renouvellement d''ordonnance', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-114', NULL, NULL, 2, 'D', 5, 900, 30, N'Consultation', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-116', NULL, NULL, 2, 'D', 5, 960, 30, N'Certificat médical', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-108', NULL, NULL, 3, 'D', 5, 930, 30, N'Certificat médical', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-115', NULL, NULL, 3, 'D', 5, 960, 30, N'Consultation', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-104', NULL, NULL, 3, 'D', 5, 990, 30, N'Suivi hypertension', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-106', NULL, NULL, 1, 'D', 6, 690, 30, N'Suivi diabète', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-113', NULL, NULL, 1, 'D', 6, 960, 30, N'Consultation de contrôle', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-104', NULL, NULL, 1, 'D', 6, 990, 30, N'Certificat médical', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-120', NULL, NULL, 2, 'D', 6, 630, 30, N'Première consultation', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-105', NULL, NULL, 2, 'D', 6, 870, 30, N'Renouvellement d''ordonnance', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-114', NULL, NULL, 2, 'D', 6, 900, 30, N'Consultation de contrôle', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-103', NULL, NULL, 2, 'D', 6, 1020, 30, N'Première consultation', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-108', NULL, NULL, 3, 'D', 6, 510, 30, N'Suivi diabète', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-124', NULL, NULL, 3, 'D', 6, 660, 30, N'Suivi hypertension', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-102', NULL, NULL, 3, 'D', 6, 900, 30, N'Suivi diabète', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-109', NULL, NULL, 3, 'D', 6, 1020, 30, N'Consultation de contrôle', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-105', NULL, NULL, 1, 'D', 7, 960, 30, N'Première consultation', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-116', NULL, NULL, 1, 'D', 7, 990, 30, N'Consultation de contrôle', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-118', NULL, NULL, 2, 'D', 7, 480, 30, N'Consultation de contrôle', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-102', NULL, NULL, 2, 'D', 7, 690, 30, N'Certificat médical', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-104', NULL, NULL, 2, 'D', 7, 1050, 30, N'Douleurs abdominales', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-107', NULL, NULL, 3, 'D', 7, 660, 30, N'Suivi hypertension', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-101', NULL, NULL, 3, 'D', 7, 690, 30, N'Vaccination', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-109', NULL, NULL, 1, 'D', 8, 870, 30, N'Certificat médical', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-103', NULL, NULL, 2, 'D', 8, 630, 30, N'Première consultation', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-104', NULL, NULL, 2, 'D', 8, 690, 30, N'Vaccination', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-112', NULL, NULL, 2, 'D', 8, 960, 30, N'Vaccination', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-111', NULL, NULL, 3, 'D', 8, 870, 30, N'Vaccination', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-117', NULL, NULL, 1, 'D', 9, 630, 30, N'Consultation', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-118', NULL, NULL, 2, 'D', 9, 840, 30, N'Certificat médical', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-107', NULL, NULL, 3, 'D', 9, 840, 30, N'Toux persistante', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-106', NULL, NULL, 1, 'D', 10, 1020, 30, N'Douleurs abdominales', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-111', NULL, NULL, 2, 'D', 10, 840, 30, N'Vaccination', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-108', NULL, NULL, 3, 'D', 10, 480, 30, N'Renouvellement d''ordonnance', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-114', NULL, NULL, 3, 'D', 10, 1020, 30, N'Première consultation', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-121', NULL, NULL, 1, 'D', 11, 660, 30, N'Fièvre', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-120', NULL, NULL, 1, 'D', 11, 900, 30, N'Consultation de contrôle', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-124', NULL, NULL, 2, 'D', 11, 990, 30, N'Renouvellement d''ordonnance', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-112', NULL, NULL, 3, 'D', 11, 960, 30, N'Renouvellement d''ordonnance', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-109', NULL, NULL, 1, 'D', 12, 930, 30, N'Consultation', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-116', NULL, NULL, 2, 'D', 12, 990, 30, N'Consultation', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-120', NULL, NULL, 3, 'D', 12, 870, 30, N'Toux persistante', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-107', NULL, NULL, 1, 'T', 0, -6, 30, N'Consultation de contrôle', N'Completed', NULL, NULL),
    (N'SC-DEMO-119', NULL, NULL, 1, 'T', 0, -5, 30, N'Certificat médical', N'Completed', NULL, NULL),
    (N'SC-DEMO-112', NULL, NULL, 1, 'T', 0, -4, 30, N'Certificat médical', N'NoShow', NULL, NULL),
    (N'SC-DEMO-114', NULL, NULL, 1, 'T', 0, -3, 30, N'Bilan annuel', N'Completed', NULL, NULL),
    (N'SC-DEMO-101', NULL, NULL, 1, 'T', 0, -2, 30, N'Résultats d''analyses', N'CheckedIn', 42, NULL),
    (N'SC-DEMO-103', NULL, NULL, 1, 'T', 0, -1, 30, N'Consultation', N'CheckedIn', 18, NULL),
    (N'SC-DEMO-111', NULL, NULL, 1, 'T', 0, 1, 30, N'Suivi diabète', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-105', NULL, NULL, 1, 'T', 0, 2, 30, N'Consultation de contrôle', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-116', NULL, NULL, 1, 'T', 0, 3, 30, N'Suivi hypertension', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-108', NULL, NULL, 1, 'T', 0, 5, 30, N'Bilan annuel', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-121', NULL, NULL, 2, 'T', 0, -5, 30, N'Vaccination', N'Completed', NULL, NULL),
    (N'SC-DEMO-124', NULL, NULL, 2, 'T', 0, -4, 30, N'Consultation de contrôle', N'Completed', NULL, NULL),
    (N'SC-DEMO-122', NULL, NULL, 2, 'T', 0, -2, 30, N'Vaccination', N'Completed', NULL, NULL),
    (N'SC-DEMO-106', NULL, NULL, 2, 'T', 0, -1, 30, N'Douleurs abdominales', N'CheckedIn', 25, NULL),
    (N'SC-DEMO-104', NULL, NULL, 2, 'T', 0, 0, 30, N'Douleurs abdominales', N'CheckedIn', 6, NULL),
    (N'SC-DEMO-123', NULL, NULL, 2, 'T', 0, 1, 30, N'Vaccination', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-110', NULL, NULL, 2, 'T', 0, 2, 30, N'Résultats d''analyses', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-117', NULL, NULL, 2, 'T', 0, 4, 30, N'Consultation de contrôle', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-118', NULL, NULL, 2, 'T', 0, 6, 30, N'Suivi diabète', N'Cancelled', NULL, N'Empêchement du patient'),
    (N'SC-DEMO-115', NULL, NULL, 3, 'T', 0, -4, 30, N'Bilan annuel', N'Completed', NULL, NULL),
    (N'SC-DEMO-120', NULL, NULL, 3, 'T', 0, -3, 30, N'Consultation de contrôle', N'Completed', NULL, NULL),
    (N'SC-DEMO-108', NULL, NULL, 3, 'T', 0, -2, 30, N'Vaccination', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-109', NULL, NULL, 3, 'T', 0, -1, 30, N'Bilan annuel', N'CheckedIn', 12, NULL),
    (N'SC-DEMO-120', NULL, NULL, 3, 'T', 0, 1, 30, N'Consultation', N'Scheduled', NULL, NULL),
    (N'SC-DEMO-111', NULL, NULL, 3, 'T', 0, 2, 30, N'Fièvre', N'Confirmed', NULL, NULL),
    (N'SC-DEMO-105', NULL, NULL, 3, 'T', 0, 3, 30, N'Toux persistante', N'Scheduled', NULL, NULL),
    (NULL, N'TOUNSI Rania', N'+216 99 000 101', 3, 'T', 0, 4, 30, N'Première consultation', N'Scheduled', NULL, NULL),
    (NULL, N'BELHAJ Sami', N'+216 99 000 102', 1, 'D', 1, 1020, 30, N'Première consultation', N'Scheduled', NULL, NULL),
    (NULL, N'JAZIRI Mouna', N'+216 99 000 103', 2, 'D', 2, 585, 15, N'Certificat médical', N'Confirmed', NULL, NULL)
) v(Mrn, WalkName, WalkPhone, DocIdx, Kind, DayIdx, MinuteOrSlot, Duration, Reason, Status, WaitMin, Note)
JOIN #Docs doc ON doc.Idx = v.DocIdx
LEFT JOIN dbo.Patients p ON p.MedicalRecordNumber = v.Mrn
LEFT JOIN #Days dd ON dd.Idx = v.DayIdx
CROSS APPLY (SELECT CASE WHEN v.Kind = 'T' THEN DATEADD(MINUTE, v.MinuteOrSlot * 30, @base)
                         ELSE DATEADD(MINUTE, v.MinuteOrSlot, CAST(dd.D AS DATETIME2(0))) END AS Start) x
WHERE v.Kind = 'T' OR dd.D IS NOT NULL;

/* Historique des rendez-vous : création + changement de statut. */
INSERT INTO dbo.AppointmentHistory (AppointmentId, Action, Details, ChangedByUserId, ChangedAt)
SELECT a.AppointmentId, N'Création',
       N'Rendez-vous du ' + FORMAT(a.AppointmentDate, 'dd/MM/yyyy HH:mm') + N' (' + CAST(a.DurationMinutes AS NVARCHAR(5)) + N' min).',
       @sec, a.CreatedAt
FROM dbo.Appointments a
WHERE a.PatientId IN (SELECT PatientId FROM dbo.Patients WHERE MedicalRecordNumber LIKE N'SC-DEMO-1__')
   OR a.PatientPhoneSnapshot LIKE N'+216 99 000 1__';

INSERT INTO dbo.AppointmentHistory (AppointmentId, Action, Details, ChangedByUserId, ChangedAt)
SELECT a.AppointmentId,
       CASE a.Status WHEN N'Confirmed' THEN N'Confirmé' WHEN N'CheckedIn' THEN N'En salle d''attente'
                     WHEN N'Completed' THEN N'Terminé' WHEN N'Cancelled' THEN N'Annulé' ELSE N'Absent' END,
       CASE a.Status WHEN N'Confirmed' THEN N'Confirmé auprès du patient par téléphone.'
                     WHEN N'CheckedIn' THEN N'Patient arrivé à l''accueil.'
                     WHEN N'Completed' THEN N'Consultation terminée.'
                     WHEN N'Cancelled' THEN N'Motif : empêchement du patient.'
                     ELSE N'Patient non présenté.' END,
       CASE WHEN a.Status = N'Completed' THEN a.DoctorId ELSE @sec END,
       COALESCE(a.UpdatedAt, @now)
FROM dbo.Appointments a
WHERE a.Status <> N'Scheduled'
  AND (a.PatientId IN (SELECT PatientId FROM dbo.Patients WHERE MedicalRecordNumber LIKE N'SC-DEMO-1__')
       OR a.PatientPhoneSnapshot LIKE N'+216 99 000 1__');

/* ---------------------------------------------------------------------
   5. TYPES DE MESURES ET RÈGLES (ajoutés seulement s'ils manquent)
   --------------------------------------------------------------------- */
INSERT INTO dbo.MeasurementTypes (Code, Name, Unit, Description, IsActive)
SELECT v.Code, v.Name, v.Unit, v.Descr, 1
FROM (VALUES (N'BP_SYS', N'Tension systolique', N'mmHg', N'Pression artérielle systolique'),
             (N'BP_DIA', N'Tension diastolique', N'mmHg', N'Pression artérielle diastolique'),
             (N'HR', N'Fréquence cardiaque', N'bpm', N'Pouls'),
             (N'TEMP', N'Température', N'°C', N'Température corporelle'),
             (N'SPO2', N'Saturation en oxygène', N'%', N'SpO2'),
             (N'RR', N'Fréquence respiratoire', N'/min', N'Cycles respiratoires par minute'),
             (N'GLY', N'Glycémie capillaire', N'g/L', N'Glycémie'),
             (N'WEIGHT', N'Poids', N'kg', N'Poids corporel')) v(Code, Name, Unit, Descr)
WHERE NOT EXISTS (SELECT 1 FROM dbo.MeasurementTypes t WHERE t.Code = v.Code);

INSERT INTO dbo.AlertRules (MeasurementTypeId, RuleName, MinimumValue, MaximumValue, Priority, IsActive)
SELECT t.MeasurementTypeId, r.RuleName, r.MinV, r.MaxV, r.Priority, 1
FROM (VALUES
    (N'BP_SYS', N'Tension systolique hors normes', 90.0, 140.0, N'High'),
    (N'BP_SYS', N'Tension systolique critique', 80.0, 180.0, N'Critical'),
    (N'BP_DIA', N'Tension diastolique hors normes', 60.0, 90.0, N'High'),
    (N'BP_DIA', N'Tension diastolique critique', 50.0, 110.0, N'Critical'),
    (N'HR', N'Fréquence cardiaque anormale', 50.0, 110.0, N'High'),
    (N'HR', N'Fréquence cardiaque critique', 40.0, 130.0, N'Critical'),
    (N'TEMP', N'Fièvre / hypothermie', 36.0, 38.0, N'High'),
    (N'TEMP', N'Température critique', 35.0, 40.0, N'Critical'),
    (N'SPO2', N'Désaturation', 94.0, NULL, N'High'),
    (N'SPO2', N'Désaturation sévère', 90.0, NULL, N'Critical'),
    (N'RR', N'Fréquence respiratoire anormale', 12.0, 20.0, N'High'),
    (N'RR', N'Fréquence respiratoire critique', 8.0, 25.0, N'Critical'),
    (N'GLY', N'Glycémie anormale', 0.7, 1.8, N'High'),
    (N'GLY', N'Glycémie critique', 0.5, 3.0, N'Critical')
) r(Code, RuleName, MinV, MaxV, Priority)
JOIN dbo.MeasurementTypes t ON t.Code = r.Code
WHERE NOT EXISTS (SELECT 1 FROM dbo.AlertRules a WHERE a.MeasurementTypeId = t.MeasurementTypeId);

/* ---------------------------------------------------------------------
   6. CONSTANTES (historique + valeurs du jour)
   --------------------------------------------------------------------- */
INSERT INTO dbo.MedicalMeasurements (PatientId, ConsultationId, MeasurementTypeId, RecordedByUserId,
                                     MeasurementValue, UnitSnapshot, RecordedAt, Notes)
SELECT p.PatientId, NULL, t.MeasurementTypeId, @nurse, v.Value, t.Unit, DATEADD(MINUTE, -v.MinutesAgo, @now), NULL
FROM (VALUES
    (N'SC-DEMO-101', N'BP_SYS', 17256, 144.0),
    (N'SC-DEMO-101', N'BP_SYS', 14387, 145.0),
    (N'SC-DEMO-101', N'BP_SYS', 11566, 149.0),
    (N'SC-DEMO-101', N'BP_SYS', 8604, 154.0),
    (N'SC-DEMO-101', N'BP_SYS', 5753, 158.0),
    (N'SC-DEMO-101', N'BP_SYS', 2854, 158.0),
    (N'SC-DEMO-101', N'BP_SYS', 1448, 163.0),
    (N'SC-DEMO-101', N'BP_DIA', 17270, 87.0),
    (N'SC-DEMO-101', N'BP_DIA', 14348, 91.0),
    (N'SC-DEMO-101', N'BP_DIA', 11533, 91.0),
    (N'SC-DEMO-101', N'BP_DIA', 8641, 93.0),
    (N'SC-DEMO-101', N'BP_DIA', 5781, 94.0),
    (N'SC-DEMO-101', N'BP_DIA', 2820, 95.0),
    (N'SC-DEMO-101', N'BP_DIA', 1479, 97.0),
    (N'SC-DEMO-101', N'HR', 17236, 76.0),
    (N'SC-DEMO-101', N'HR', 14374, 79.0),
    (N'SC-DEMO-101', N'HR', 11519, 83.0),
    (N'SC-DEMO-101', N'HR', 8599, 82.0),
    (N'SC-DEMO-101', N'HR', 5720, 82.0),
    (N'SC-DEMO-101', N'HR', 2908, 86.0),
    (N'SC-DEMO-101', N'HR', 1493, 85.0),
    (N'SC-DEMO-101', N'WEIGHT', 17279, 85.7),
    (N'SC-DEMO-101', N'WEIGHT', 8626, 86.4),
    (N'SC-DEMO-101', N'WEIGHT', 1389, 86.9),
    (N'SC-DEMO-101', N'BP_SYS', 25, 182),
    (N'SC-DEMO-101', N'BP_DIA', 25, 108),
    (N'SC-DEMO-101', N'HR', 25, 94),
    (N'SC-DEMO-102', N'GLY', 17221, 1.81),
    (N'SC-DEMO-102', N'GLY', 14425, 1.78),
    (N'SC-DEMO-102', N'GLY', 11530, 1.81),
    (N'SC-DEMO-102', N'GLY', 8623, 1.97),
    (N'SC-DEMO-102', N'GLY', 5738, 2.09),
    (N'SC-DEMO-102', N'GLY', 2834, 2.3),
    (N'SC-DEMO-102', N'GLY', 1389, 2.5),
    (N'SC-DEMO-102', N'GLY', 130, 3.25),
    (N'SC-DEMO-102', N'BP_SYS', 130, 128),
    (N'SC-DEMO-102', N'HR', 130, 82),
    (N'SC-DEMO-103', N'TEMP', 4319, 37.7),
    (N'SC-DEMO-103', N'TEMP', 2920, 38.3),
    (N'SC-DEMO-103', N'TEMP', 1397, 39.0),
    (N'SC-DEMO-103', N'TEMP', 10, 40.3),
    (N'SC-DEMO-103', N'HR', 10, 128),
    (N'SC-DEMO-103', N'SPO2', 10, 97),
    (N'SC-DEMO-104', N'SPO2', 17244, 95.0),
    (N'SC-DEMO-104', N'SPO2', 14427, 95.0),
    (N'SC-DEMO-104', N'SPO2', 11492, 94.0),
    (N'SC-DEMO-104', N'SPO2', 8640, 94.0),
    (N'SC-DEMO-104', N'SPO2', 5724, 94.0),
    (N'SC-DEMO-104', N'SPO2', 2940, 94.0),
    (N'SC-DEMO-104', N'SPO2', 1388, 93.0),
    (N'SC-DEMO-104', N'RR', 17296, 19.0),
    (N'SC-DEMO-104', N'RR', 14376, 18.0),
    (N'SC-DEMO-104', N'RR', 11562, 20.0),
    (N'SC-DEMO-104', N'RR', 8651, 20.0),
    (N'SC-DEMO-104', N'RR', 5819, 20.0),
    (N'SC-DEMO-104', N'RR', 2855, 21.0),
    (N'SC-DEMO-104', N'RR', 1497, 22.0),
    (N'SC-DEMO-104', N'SPO2', 40, 89),
    (N'SC-DEMO-104', N'RR', 40, 27),
    (N'SC-DEMO-104', N'HR', 40, 104),
    (N'SC-DEMO-104', N'TEMP', 40, 37.4),
    (N'SC-DEMO-105', N'HR', 1500, 118),
    (N'SC-DEMO-105', N'HR', 300, 92),
    (N'SC-DEMO-105', N'BP_SYS', 1500, 124),
    (N'SC-DEMO-106', N'TEMP', 60, 38.4),
    (N'SC-DEMO-106', N'HR', 60, 96),
    (N'SC-DEMO-106', N'BP_SYS', 60, 118),
    (N'SC-DEMO-106', N'SPO2', 60, 97),
    (N'SC-DEMO-107', N'BP_SYS', 17259, 109.0),
    (N'SC-DEMO-107', N'BP_SYS', 14398, 108.0),
    (N'SC-DEMO-107', N'BP_SYS', 11561, 107.0),
    (N'SC-DEMO-107', N'BP_SYS', 8671, 109.0),
    (N'SC-DEMO-107', N'BP_SYS', 5739, 102.0),
    (N'SC-DEMO-107', N'BP_SYS', 2906, 100.0),
    (N'SC-DEMO-107', N'BP_SYS', 1389, 102.0),
    (N'SC-DEMO-107', N'BP_SYS', 180, 86),
    (N'SC-DEMO-107', N'BP_DIA', 180, 55),
    (N'SC-DEMO-107', N'HR', 180, 88),
    (N'SC-DEMO-109', N'BP_SYS', 11476, 128.0),
    (N'SC-DEMO-109', N'BP_SYS', 8669, 133.0),
    (N'SC-DEMO-109', N'BP_SYS', 5706, 131.0),
    (N'SC-DEMO-109', N'BP_SYS', 2857, 130.0),
    (N'SC-DEMO-109', N'BP_SYS', 1391, 127.0),
    (N'SC-DEMO-109', N'BP_DIA', 11529, 71.0),
    (N'SC-DEMO-109', N'BP_DIA', 8620, 72.0),
    (N'SC-DEMO-109', N'BP_DIA', 5780, 75.0),
    (N'SC-DEMO-109', N'BP_DIA', 2832, 80.0),
    (N'SC-DEMO-109', N'BP_DIA', 1446, 79.0),
    (N'SC-DEMO-109', N'HR', 11538, 77.0),
    (N'SC-DEMO-109', N'HR', 8625, 74.0),
    (N'SC-DEMO-109', N'HR', 5773, 78.0),
    (N'SC-DEMO-109', N'HR', 2939, 76.0),
    (N'SC-DEMO-109', N'HR', 1468, 75.0),
    (N'SC-DEMO-109', N'TEMP', 8660, 36.7),
    (N'SC-DEMO-109', N'TEMP', 5811, 36.8),
    (N'SC-DEMO-109', N'TEMP', 2889, 36.8),
    (N'SC-DEMO-109', N'TEMP', 1451, 37.1),
    (N'SC-DEMO-109', N'SPO2', 8624, 97.0),
    (N'SC-DEMO-109', N'SPO2', 5768, 98.0),
    (N'SC-DEMO-109', N'SPO2', 2830, 98.0),
    (N'SC-DEMO-109', N'SPO2', 1493, 98.0),
    (N'SC-DEMO-110', N'BP_SYS', 11547, 115.0),
    (N'SC-DEMO-110', N'BP_SYS', 8656, 115.0),
    (N'SC-DEMO-110', N'BP_SYS', 5718, 118.0),
    (N'SC-DEMO-110', N'BP_SYS', 2880, 128.0),
    (N'SC-DEMO-110', N'BP_SYS', 1471, 127.0),
    (N'SC-DEMO-110', N'BP_DIA', 11475, 79.0),
    (N'SC-DEMO-110', N'BP_DIA', 8611, 79.0),
    (N'SC-DEMO-110', N'BP_DIA', 5782, 81.0),
    (N'SC-DEMO-110', N'BP_DIA', 2847, 80.0),
    (N'SC-DEMO-110', N'BP_DIA', 1467, 83.0),
    (N'SC-DEMO-110', N'HR', 11527, 60.0),
    (N'SC-DEMO-110', N'HR', 8602, 65.0),
    (N'SC-DEMO-110', N'HR', 5802, 65.0),
    (N'SC-DEMO-110', N'HR', 2836, 70.0),
    (N'SC-DEMO-110', N'HR', 1469, 70.0),
    (N'SC-DEMO-110', N'TEMP', 8602, 36.7),
    (N'SC-DEMO-110', N'TEMP', 5755, 36.7),
    (N'SC-DEMO-110', N'TEMP', 2925, 36.7),
    (N'SC-DEMO-110', N'TEMP', 1435, 36.9),
    (N'SC-DEMO-110', N'SPO2', 8630, 97.0),
    (N'SC-DEMO-110', N'SPO2', 5747, 97.0),
    (N'SC-DEMO-110', N'SPO2', 2897, 98.0),
    (N'SC-DEMO-110', N'SPO2', 1456, 98.0),
    (N'SC-DEMO-113', N'BP_SYS', 11551, 132.0),
    (N'SC-DEMO-113', N'BP_SYS', 8693, 126.0),
    (N'SC-DEMO-113', N'BP_SYS', 5809, 129.0),
    (N'SC-DEMO-113', N'BP_SYS', 2890, 127.0),
    (N'SC-DEMO-113', N'BP_SYS', 1404, 120.0),
    (N'SC-DEMO-113', N'BP_DIA', 11518, 79.0),
    (N'SC-DEMO-113', N'BP_DIA', 8672, 77.0),
    (N'SC-DEMO-113', N'BP_DIA', 5819, 79.0),
    (N'SC-DEMO-113', N'BP_DIA', 2872, 75.0),
    (N'SC-DEMO-113', N'BP_DIA', 1438, 74.0),
    (N'SC-DEMO-113', N'HR', 11552, 68.0),
    (N'SC-DEMO-113', N'HR', 8617, 70.0),
    (N'SC-DEMO-113', N'HR', 5780, 70.0),
    (N'SC-DEMO-113', N'HR', 2926, 67.0),
    (N'SC-DEMO-113', N'HR', 1439, 75.0),
    (N'SC-DEMO-113', N'TEMP', 8683, 36.6),
    (N'SC-DEMO-113', N'TEMP', 5749, 36.6),
    (N'SC-DEMO-113', N'TEMP', 2885, 37.0),
    (N'SC-DEMO-113', N'TEMP', 1420, 36.9),
    (N'SC-DEMO-113', N'SPO2', 8595, 97.0),
    (N'SC-DEMO-113', N'SPO2', 5735, 98.0),
    (N'SC-DEMO-113', N'SPO2', 2827, 97.0),
    (N'SC-DEMO-113', N'SPO2', 1396, 98.0),
    (N'SC-DEMO-115', N'BP_SYS', 11576, 124.0),
    (N'SC-DEMO-115', N'BP_SYS', 8608, 121.0),
    (N'SC-DEMO-115', N'BP_SYS', 5786, 122.0),
    (N'SC-DEMO-115', N'BP_SYS', 2906, 122.0),
    (N'SC-DEMO-115', N'BP_SYS', 1401, 123.0),
    (N'SC-DEMO-115', N'BP_DIA', 11521, 78.0),
    (N'SC-DEMO-115', N'BP_DIA', 8646, 79.0),
    (N'SC-DEMO-115', N'BP_DIA', 5794, 83.0),
    (N'SC-DEMO-115', N'BP_DIA', 2890, 80.0),
    (N'SC-DEMO-115', N'BP_DIA', 1482, 82.0),
    (N'SC-DEMO-115', N'HR', 11510, 68.0),
    (N'SC-DEMO-115', N'HR', 8659, 77.0),
    (N'SC-DEMO-115', N'HR', 5796, 73.0),
    (N'SC-DEMO-115', N'HR', 2820, 75.0),
    (N'SC-DEMO-115', N'HR', 1380, 78.0),
    (N'SC-DEMO-115', N'TEMP', 8693, 36.5),
    (N'SC-DEMO-115', N'TEMP', 5791, 36.6),
    (N'SC-DEMO-115', N'TEMP', 2860, 36.7),
    (N'SC-DEMO-115', N'TEMP', 1382, 37.0),
    (N'SC-DEMO-115', N'SPO2', 8586, 96.0),
    (N'SC-DEMO-115', N'SPO2', 5775, 98.0),
    (N'SC-DEMO-115', N'SPO2', 2876, 98.0),
    (N'SC-DEMO-115', N'SPO2', 1405, 98.0),
    (N'SC-DEMO-117', N'BP_SYS', 11488, 117.0),
    (N'SC-DEMO-117', N'BP_SYS', 8637, 118.0),
    (N'SC-DEMO-117', N'BP_SYS', 5704, 121.0),
    (N'SC-DEMO-117', N'BP_SYS', 2884, 126.0),
    (N'SC-DEMO-117', N'BP_SYS', 1468, 130.0),
    (N'SC-DEMO-117', N'BP_DIA', 11574, 80.0),
    (N'SC-DEMO-117', N'BP_DIA', 8670, 78.0),
    (N'SC-DEMO-117', N'BP_DIA', 5709, 79.0),
    (N'SC-DEMO-117', N'BP_DIA', 2859, 83.0),
    (N'SC-DEMO-117', N'BP_DIA', 1425, 80.0),
    (N'SC-DEMO-117', N'HR', 11463, 62.0),
    (N'SC-DEMO-117', N'HR', 8610, 64.0),
    (N'SC-DEMO-117', N'HR', 5706, 70.0),
    (N'SC-DEMO-117', N'HR', 2820, 69.0),
    (N'SC-DEMO-117', N'HR', 1380, 67.0),
    (N'SC-DEMO-117', N'TEMP', 8619, 36.9),
    (N'SC-DEMO-117', N'TEMP', 5725, 36.6),
    (N'SC-DEMO-117', N'TEMP', 2831, 36.9),
    (N'SC-DEMO-117', N'TEMP', 1443, 37.1),
    (N'SC-DEMO-117', N'SPO2', 8696, 96.0),
    (N'SC-DEMO-117', N'SPO2', 5804, 97.0),
    (N'SC-DEMO-117', N'SPO2', 2937, 98.0),
    (N'SC-DEMO-117', N'SPO2', 1493, 97.0),
    (N'SC-DEMO-121', N'BP_SYS', 11525, 119.0),
    (N'SC-DEMO-121', N'BP_SYS', 8680, 123.0),
    (N'SC-DEMO-121', N'BP_SYS', 5777, 121.0),
    (N'SC-DEMO-121', N'BP_SYS', 2877, 129.0),
    (N'SC-DEMO-121', N'BP_SYS', 1490, 128.0),
    (N'SC-DEMO-121', N'BP_DIA', 11552, 75.0),
    (N'SC-DEMO-121', N'BP_DIA', 8670, 75.0),
    (N'SC-DEMO-121', N'BP_DIA', 5726, 79.0),
    (N'SC-DEMO-121', N'BP_DIA', 2885, 81.0),
    (N'SC-DEMO-121', N'BP_DIA', 1492, 79.0),
    (N'SC-DEMO-121', N'HR', 11567, 70.0),
    (N'SC-DEMO-121', N'HR', 8642, 67.0),
    (N'SC-DEMO-121', N'HR', 5712, 71.0),
    (N'SC-DEMO-121', N'HR', 2835, 70.0),
    (N'SC-DEMO-121', N'HR', 1491, 69.0),
    (N'SC-DEMO-121', N'TEMP', 8684, 36.5),
    (N'SC-DEMO-121', N'TEMP', 5812, 36.8),
    (N'SC-DEMO-121', N'TEMP', 2833, 36.9),
    (N'SC-DEMO-121', N'TEMP', 1442, 37.1),
    (N'SC-DEMO-121', N'SPO2', 8665, 98.0),
    (N'SC-DEMO-121', N'SPO2', 5805, 97.0),
    (N'SC-DEMO-121', N'SPO2', 2853, 97.0),
    (N'SC-DEMO-121', N'SPO2', 1420, 98.0),
    (N'SC-DEMO-110', N'GLY', 17270, 1.01),
    (N'SC-DEMO-110', N'GLY', 14369, 1.23),
    (N'SC-DEMO-110', N'GLY', 11472, 1.23),
    (N'SC-DEMO-110', N'GLY', 8633, 1.18),
    (N'SC-DEMO-110', N'GLY', 5766, 1.29),
    (N'SC-DEMO-110', N'GLY', 2935, 1.2),
    (N'SC-DEMO-110', N'GLY', 1454, 1.36),
    (N'SC-DEMO-121', N'WEIGHT', 17252, 72.0),
    (N'SC-DEMO-121', N'WEIGHT', 14351, 71.8),
    (N'SC-DEMO-121', N'WEIGHT', 11475, 71.3),
    (N'SC-DEMO-121', N'WEIGHT', 8694, 71.2),
    (N'SC-DEMO-121', N'WEIGHT', 5787, 71.1),
    (N'SC-DEMO-121', N'WEIGHT', 2868, 70.9),
    (N'SC-DEMO-121', N'WEIGHT', 1484, 70.4),
    (N'SC-DEMO-113', N'BP_SYS', 4320, 158),
    (N'SC-DEMO-117', N'TEMP', 4400, 38.6)
) v(Mrn, Code, MinutesAgo, Value)
JOIN dbo.Patients p ON p.MedicalRecordNumber = v.Mrn
JOIN dbo.MeasurementTypes t ON t.Code = v.Code;

/* ---------------------------------------------------------------------
   7. ALERTES ET NOTIFICATIONS
   --------------------------------------------------------------------- */
DECLARE @firstDoctor INT = (SELECT UserId FROM #Docs WHERE Idx = 1);

INSERT INTO dbo.MedicalAlerts (PatientId, MeasurementId, AlertRuleId, MedicalAlertRuleGroupId, Title, Description,
                               Priority, Status, CreatedAt, ReviewedByUserId, ReviewedAt, ClosedByUserId, ClosedAt)
SELECT p.PatientId, m.MeasurementId,
       CASE WHEN v.RuleKind = N'single' THEN
            (SELECT TOP 1 AlertRuleId FROM dbo.AlertRules ar
             WHERE ar.MeasurementTypeId = t.MeasurementTypeId AND ar.Priority = v.Priority ORDER BY ar.AlertRuleId) END,
       CASE WHEN v.RuleKind = N'group' THEN
            (SELECT TOP 1 MedicalAlertRuleGroupId FROM dbo.MedicalAlertRuleGroups WHERE RuleName LIKE N'%respiratoire%') END,
       v.Title,
       CASE WHEN v.RuleKind = N'group'
            THEN N'Règle combinée ET déclenchée dans une fenêtre de 30 minute(s). Conditions : Saturation en oxygène = 89 % ; Fréquence respiratoire = 27 /min. Vérification clinique requise ; ceci n''est pas un diagnostic.'
            ELSE N'Mesure « ' + t.Name + N' » : ' + FORMAT(m.MeasurementValue, '0.##') + N' ' + t.Unit +
                 N', valeur hors du seuil configuré. Vérification clinique requise ; ceci n''est pas un diagnostic.' END,
       v.Priority, v.Status, m.RecordedAt,
       CASE v.ReviewedBy WHEN N'N' THEN @nurse WHEN N'D' THEN @firstDoctor END,
       CASE WHEN v.ReviewedBy IS NOT NULL THEN DATEADD(MINUTE, -v.ReviewedMinutesAgo, @now) END,
       CASE WHEN v.Status = N'Closed' THEN @nurse END,
       CASE WHEN v.Status = N'Closed' THEN DATEADD(MINUTE, -v.ReviewedMinutesAgo + 20, @now) END
FROM (VALUES
    (N'SC-DEMO-101', N'BP_SYS', 25, N'Critical', N'New', NULL, NULL, N'Tension systolique critique', N'single'),
    (N'SC-DEMO-103', N'TEMP', 10, N'Critical', N'New', NULL, NULL, N'Température critique', N'single'),
    (N'SC-DEMO-104', N'SPO2', 40, N'Critical', N'New', NULL, NULL, N'Désaturation sévère', N'single'),
    (N'SC-DEMO-104', N'RR', 40, N'Critical', N'New', NULL, NULL, N'Suspicion de détresse respiratoire', N'group'),
    (N'SC-DEMO-102', N'GLY', 130, N'Critical', N'Reviewed', N'N', 100, N'Glycémie critique', N'single'),
    (N'SC-DEMO-106', N'TEMP', 60, N'High', N'New', NULL, NULL, N'Fièvre / hypothermie', N'single'),
    (N'SC-DEMO-107', N'BP_SYS', 180, N'High', N'Reviewed', N'D', 150, N'Tension systolique hors normes', N'single'),
    (N'SC-DEMO-105', N'HR', 1500, N'High', N'Closed', N'N', 1440, N'Fréquence cardiaque anormale', N'single'),
    (N'SC-DEMO-113', N'BP_SYS', 4320, N'High', N'Closed', N'N', 4200, N'Tension systolique hors normes', N'single'),
    (N'SC-DEMO-117', N'TEMP', 4400, N'High', N'Closed', N'N', 4300, N'Fièvre / hypothermie', N'single')
) v(Mrn, Code, MinutesAgo, Priority, Status, ReviewedBy, ReviewedMinutesAgo, Title, RuleKind)
JOIN dbo.Patients p ON p.MedicalRecordNumber = v.Mrn
JOIN dbo.MeasurementTypes t ON t.Code = v.Code
CROSS APPLY (SELECT TOP 1 mm.MeasurementId, mm.MeasurementValue, mm.RecordedAt
             FROM dbo.MedicalMeasurements mm
             WHERE mm.PatientId = p.PatientId AND mm.MeasurementTypeId = t.MeasurementTypeId
               AND mm.RecordedAt = DATEADD(MINUTE, -v.MinutesAgo, @now)
             ORDER BY mm.MeasurementId DESC) m;

/* Une notification par alerte pour chaque médecin et infirmier(ère) actif. */
INSERT INTO dbo.MedicalNotifications (UserId, MedicalAlertId, Title, Message, IsRead, CreatedAt, ReadAt)
SELECT u.UserId, a.MedicalAlertId,
       LEFT(N'Alerte médicale — ' + p.FirstName + N' ' + p.LastName + N' — Dossier ' + p.MedicalRecordNumber, 200),
       LEFT(a.Title + N' | ' + a.Description + N' | Priorité : ' + a.Priority, 1000),
       CASE WHEN a.Status = N'New' THEN 0 ELSE 1 END,
       a.CreatedAt,
       CASE WHEN a.Status = N'New' THEN NULL ELSE DATEADD(MINUTE, 5, a.CreatedAt) END
FROM dbo.MedicalAlerts a
JOIN dbo.Patients p ON p.PatientId = a.PatientId
CROSS JOIN (SELECT u.UserId FROM dbo.Users u JOIN dbo.Roles r ON r.RoleId = u.RoleId
            WHERE u.IsActive = 1 AND (r.RoleName LIKE N'%infirm%' OR r.RoleName LIKE N'%nurse%'
                                      OR r.RoleName LIKE N'%decin%' OR r.RoleName LIKE N'%doctor%')) u
WHERE p.MedicalRecordNumber LIKE N'SC-DEMO-1__';

/* ---------------------------------------------------------------------
   8. NOTES DE SOINS ET TRANSMISSIONS
   --------------------------------------------------------------------- */
INSERT INTO dbo.NursingNotes (PatientId, RecordedByUserId, Category, Content, IsHandover, CreatedAt)
SELECT p.PatientId, @nurse, v.Category, v.Content, v.IsHandover, DATEADD(MINUTE, -v.MinutesAgo, @now)
FROM (VALUES
    (N'SC-DEMO-101', N'Observation', N'Patient hypertendu connu. Céphalées depuis ce matin. Tension recontrôlée après 10 min de repos : toujours élevée. Médecin prévenu.', 0, 20),
    (N'SC-DEMO-101', N'Transmission', N'Surveillance tensionnelle toutes les 30 min. Patient installé au calme en salle de soins.', 1, 15),
    (N'SC-DEMO-102', N'Soin réalisé', N'Glycémie capillaire contrôlée à 3,25 g/L. Hydratation, patiente consciente et orientée. Prise en charge de l''alerte.', 0, 100),
    (N'SC-DEMO-102', N'Éducation du patient', N'Rappel des règles hygiéno-diététiques et de l''auto-surveillance glycémique.', 0, 90),
    (N'SC-DEMO-103', N'Soin réalisé', N'Enfant fébrile à 40,3 °C. Découvert, linge humide, paracétamol selon prescription. Mère présente.', 0, 8),
    (N'SC-DEMO-104', N'Observation', N'Dyspnée au moindre effort, SpO2 à 89 % en air ambiant. Patient mis en position demi-assise.', 0, 35),
    (N'SC-DEMO-105', N'Soin réalisé', N'Clôture de l''alerte « Fréquence cardiaque anormale » : repos 20 min, FC contrôlée à 92 bpm, patient asymptomatique.', 0, 1440),
    (N'SC-DEMO-106', N'Observation', N'Fièvre à 38,4 °C depuis 2 jours, frissons. Bonne hydratation conseillée.', 0, 55),
    (N'SC-DEMO-107', N'Transmission', N'Hypotension à 86 mmHg, prise en charge par le médecin. Surveillance au prochain passage.', 1, 140),
    (N'SC-DEMO-109', N'Soin réalisé', N'Pansement simple réalisé au niveau de l''avant-bras droit, plaie propre.', 0, 2880),
    (N'SC-DEMO-110', N'Administration de traitement', N'Injection d''insuline selon protocole, glycémie de contrôle correcte.', 0, 4320),
    (N'SC-DEMO-113', N'Soin réalisé', N'Clôture de l''alerte « Tension systolique hors normes » : contrôle après repos à 138 mmHg, médecin informé.', 0, 4200),
    (N'SC-DEMO-115', N'Observation', N'Patient stable, constantes dans les normes. Pas de plainte particulière.', 0, 5760),
    (N'SC-DEMO-117', N'Soin réalisé', N'Clôture de l''alerte « Fièvre / hypothermie » : antipyrétique administré, température à 37,6 °C une heure après.', 0, 4300),
    (N'SC-DEMO-121', N'Transmission', N'Patient âgé, risque de chute : accompagner lors des déplacements.', 1, 7200),
    (N'SC-DEMO-111', N'Éducation du patient', N'Explication à la mère de la technique d''inhalation (chambre d''inhalation).', 0, 10080),
    (N'SC-DEMO-118', N'Soin réalisé', N'Vaccination réalisée selon le calendrier, aucune réaction immédiate.', 0, 2000)
) v(Mrn, Category, Content, IsHandover, MinutesAgo)
JOIN dbo.Patients p ON p.MedicalRecordNumber = v.Mrn;

COMMIT TRANSACTION;

/* ---------------------------------------------------------------------
   RÉSUMÉ
   --------------------------------------------------------------------- */
SELECT
    (SELECT COUNT(*) FROM dbo.Patients WHERE MedicalRecordNumber LIKE N'SC-DEMO-1__') AS Patients,
    (SELECT COUNT(*) FROM dbo.Appointments a JOIN dbo.Patients p ON p.PatientId = a.PatientId
      WHERE p.MedicalRecordNumber LIKE N'SC-DEMO-1__') AS RendezVous,
    (SELECT COUNT(*) FROM dbo.Appointments WHERE Status = N'CheckedIn'
      AND CAST(AppointmentDate AS DATE) = @today) AS EnSalleDAttente,
    (SELECT COUNT(*) FROM dbo.MedicalAlerts a JOIN dbo.Patients p ON p.PatientId = a.PatientId
      WHERE p.MedicalRecordNumber LIKE N'SC-DEMO-1__') AS Alertes,
    (SELECT COUNT(*) FROM dbo.NursingNotes n JOIN dbo.Patients p ON p.PatientId = n.PatientId
      WHERE p.MedicalRecordNumber LIKE N'SC-DEMO-1__') AS NotesDeSoins;

SELECT d.Idx AS Medecin, u.Username, u.FirstName + N' ' + u.LastName AS Nom
FROM #Docs d JOIN dbo.Users u ON u.UserId = d.UserId ORDER BY d.Idx;

DROP TABLE #Docs;
DROP TABLE #Days;
GO
SET NOEXEC OFF;
GO
PRINT N'Données de démonstration CabiNet installées.';
