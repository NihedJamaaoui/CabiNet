/* =====================================================================
   CabiNet — Script 03 : renommer une base existante SmartCare_DB en CabiNet_DB
   ---------------------------------------------------------------------
   À exécuter UNE fois (dans SSMS, connecté au serveur, ex. (localdb)\MSSQLLocalDB)
   si votre base porte encore l'ancien nom SmartCare_DB.
   Les données sont conservées. Fermez d'abord l'application CabiNet.
   Si vous partez de zéro, inutile : le script 00 crée directement CabiNet_DB.
   ===================================================================== */
USE master;
GO
IF DB_ID(N'SmartCare_DB') IS NOT NULL AND DB_ID(N'CabiNet_DB') IS NULL
BEGIN
    ALTER DATABASE SmartCare_DB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    ALTER DATABASE SmartCare_DB MODIFY NAME = CabiNet_DB;
    ALTER DATABASE CabiNet_DB SET MULTI_USER;
    PRINT N'Base renommée : SmartCare_DB -> CabiNet_DB';
END
ELSE IF DB_ID(N'CabiNet_DB') IS NOT NULL
    PRINT N'La base CabiNet_DB existe déjà : rien à faire.';
ELSE
    PRINT N'Aucune base SmartCare_DB trouvée : exécutez les scripts 00 puis 01.';
GO
