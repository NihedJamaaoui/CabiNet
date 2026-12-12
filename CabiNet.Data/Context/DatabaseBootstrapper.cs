using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace CabiNet.Data.Context
{
    /// <summary>
    /// Préparation automatique de la base au démarrage de l'application.
    ///
    /// 1. Trouve le serveur SQL de la machine : celui du App.config d'abord,
    ///    puis localhost, (localdb)\MSSQLLocalDB et .\SQLEXPRESS.
    /// 2. Utilise la base CabiNet_DB, ou l'ancienne SmartCare_DB si elle
    ///    n'a pas encore été renommée.
    /// 3. Si les tables Secrétaire / Infirmière manquent, exécute le script
    ///    01_Extension_Secretaire_Infirmiere.sql (embarqué dans la DLL).
    ///
    /// Ainsi, un membre de l'équipe peut récupérer le projet et le lancer
    /// sans modifier sa configuration ni exécuter de script à la main.
    /// </summary>
    public static class DatabaseBootstrapper
    {
        public const string ConnectionName = "CabiNetConnection";
        private const string ExtensionScriptResource = "CabiNet.Data.Scripts.Extension01.sql";

        private static readonly string[] FallbackServers =
        {
            "localhost", ".", @"(localdb)\MSSQLLocalDB", @".\SQLEXPRESS"
        };

        private static readonly string[] DatabaseNames = { "CabiNet_DB", "SmartCare_DB" };

        /// <summary>
        /// Prépare la base. Renvoie un message à afficher si une mise à jour
        /// a été faite, sinon null. Lève une exception claire si aucune base
        /// n'est trouvée.
        /// </summary>
        public static string EnsureReady()
        {
            ConnectionStringSettings settings = ConfigurationManager.ConnectionStrings[ConnectionName];
            if (settings == null)
                throw new InvalidOperationException(
                    "La chaîne de connexion « " + ConnectionName + " » est absente du fichier App.config.");

            var configured = new SqlConnectionStringBuilder(settings.ConnectionString);
            string found = FindDatabase(configured);

            if (found == null)
                throw new InvalidOperationException(
                    "Aucune base CabiNet_DB (ou SmartCare_DB) n'a été trouvée sur ce poste." +
                    Environment.NewLine + Environment.NewLine +
                    "Serveurs essayés : " + string.Join(", ", Candidates(configured.DataSource)) + "." +
                    Environment.NewLine +
                    "Créez la base avec les scripts du dossier Database (00 puis 01), " +
                    "ou corrigez « Data Source » dans App.config.");

            if (!string.Equals(found, settings.ConnectionString, StringComparison.OrdinalIgnoreCase))
                OverrideConnectionString(settings, found);

            return UpgradeIfNeeded(found);
        }

        // ------------------------------------------------------------------
        // RECHERCHE DU SERVEUR ET DE LA BASE
        // ------------------------------------------------------------------

        private static IEnumerable<string> Candidates(string configuredServer)
        {
            var list = new List<string>();
            if (!string.IsNullOrWhiteSpace(configuredServer))
                list.Add(configuredServer);
            foreach (string s in FallbackServers)
                if (!list.Any(x => string.Equals(x, s, StringComparison.OrdinalIgnoreCase)))
                    list.Add(s);
            return list;
        }

        private static string FindDatabase(SqlConnectionStringBuilder configured)
        {
            foreach (string server in Candidates(configured.DataSource))
            {
                var probe = new SqlConnectionStringBuilder(configured.ConnectionString)
                {
                    DataSource = server,
                    InitialCatalog = "master",
                    ConnectTimeout = 4
                };

                try
                {
                    using (var connection = new SqlConnection(probe.ConnectionString))
                    using (var command = new SqlCommand("SELECT name FROM sys.databases", connection))
                    {
                        connection.Open();
                        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        using (var reader = command.ExecuteReader())
                            while (reader.Read())
                                existing.Add(reader.GetString(0));

                        // Préférence : le nom configuré, puis CabiNet_DB, puis l'ancien nom.
                        var names = new List<string>();
                        if (!string.IsNullOrWhiteSpace(configured.InitialCatalog))
                            names.Add(configured.InitialCatalog);
                        names.AddRange(DatabaseNames);

                        string db = names.FirstOrDefault(existing.Contains);
                        if (db != null)
                        {
                            probe.InitialCatalog = db;
                            probe.ConnectTimeout = configured.ConnectTimeout;
                            return probe.ConnectionString;
                        }
                    }
                }
                catch (SqlException)
                {
                    // Serveur absent sur ce poste : on essaie le suivant.
                }
                catch (InvalidOperationException)
                {
                }
            }

            return null;
        }

        /// <summary>
        /// Remplace la chaîne de connexion en mémoire (le fichier App.config
        /// n'est pas modifié). Entity Framework et DatabaseConnection lisent
        /// ensuite cette valeur.
        /// </summary>
        private static void OverrideConnectionString(ConnectionStringSettings settings, string connectionString)
        {
            FieldInfo readOnly = typeof(ConfigurationElement).GetField(
                "_bReadOnly", BindingFlags.Instance | BindingFlags.NonPublic);
            if (readOnly != null)
                readOnly.SetValue(settings, false);
            settings.ConnectionString = connectionString;
        }

        // ------------------------------------------------------------------
        // MISE À NIVEAU AUTOMATIQUE (SCRIPT 01)
        // ------------------------------------------------------------------

        private static string UpgradeIfNeeded(string connectionString)
        {
            const string check = @"
                SELECT CASE WHEN OBJECT_ID(N'dbo.NursingNotes', N'U') IS NOT NULL
                             AND OBJECT_ID(N'dbo.DoctorWorkingHours', N'U') IS NOT NULL
                             AND OBJECT_ID(N'dbo.AppointmentHistory', N'U') IS NOT NULL
                             AND EXISTS (SELECT 1 FROM dbo.Roles WHERE RoleName LIKE N'%secr%')
                             AND EXISTS (SELECT 1 FROM dbo.Roles WHERE RoleName LIKE N'%infirm%' OR RoleName LIKE N'%nurse%')
                        THEN 1 ELSE 0 END;";

            using (var connection = new SqlConnection(connectionString))
            {
                connection.Open();

                using (var command = new SqlCommand(check, connection))
                    if (Convert.ToInt32(command.ExecuteScalar()) == 1)
                        return null;

                string script = ReadEmbeddedScript();
                foreach (string batch in SplitBatches(script))
                {
                    using (var command = new SqlCommand(batch, connection) { CommandTimeout = 120 })
                        command.ExecuteNonQuery();
                }
            }

            return "La base de données a été mise à jour automatiquement :" + Environment.NewLine +
                   "rôles Secrétaire et Infirmier, nouvelles tables, permissions" + Environment.NewLine +
                   "et comptes de démonstration (secretaire / infirmiere).";
        }

        private static string ReadEmbeddedScript()
        {
            Assembly assembly = typeof(DatabaseBootstrapper).Assembly;
            using (Stream stream = assembly.GetManifestResourceStream(ExtensionScriptResource))
            {
                if (stream == null)
                    throw new InvalidOperationException(
                        "Le script de mise à jour de la base est introuvable dans l'application.");
                using (var reader = new StreamReader(stream, Encoding.UTF8, true))
                    return reader.ReadToEnd();
            }
        }

        /// <summary>
        /// Découpe le script sur les lignes « GO » et retire les « USE ... »
        /// (on est déjà connecté à la bonne base, quel que soit son nom).
        /// </summary>
        private static IEnumerable<string> SplitBatches(string script)
        {
            var current = new StringBuilder();
            foreach (string raw in script.Replace("\r\n", "\n").Split('\n'))
            {
                string line = raw.TrimEnd();
                if (Regex.IsMatch(line, @"^\s*GO\s*;?\s*$", RegexOptions.IgnoreCase))
                {
                    if (current.ToString().Trim().Length > 0)
                        yield return current.ToString();
                    current.Clear();
                    continue;
                }
                if (Regex.IsMatch(line, @"^\s*USE\s+\S+\s*;?\s*$", RegexOptions.IgnoreCase))
                    continue;
                current.AppendLine(line);
            }
            if (current.ToString().Trim().Length > 0)
                yield return current.ToString();
        }
    }
}
