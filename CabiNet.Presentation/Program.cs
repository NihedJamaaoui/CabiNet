
using System;
using System.Windows.Forms;

using CabiNet.Data.Context;
using CabiNet.Presentation.Forms;
using CabiNet.Presentation.Navigation;
using CabiNet.Models;

namespace CabiNet.Presentation
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // 0. Préparer la base de données : trouve le serveur SQL du poste,
            //    accepte l'ancien nom SmartCare_DB et ajoute automatiquement
            //    les tables Secrétaire / Infirmière si elles manquent.
            try
            {
                string upgradeMessage = DatabaseBootstrapper.EnsureReady();

                if (upgradeMessage != null)
                {
                    MessageBox.Show(
                        upgradeMessage,
                        "CabiNet",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Connexion à la base de données impossible :\n\n" +
                    ex.Message,
                    "CabiNet",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                return;
            }

            // 1. Synchroniser les permissions avant la connexion
            try
            {
                int inserted = ModuleRegistry.SynchronizePermissions();

                if (inserted > 0)
                {
                    MessageBox.Show(
                        inserted + " nouvelle(s) permission(s) enregistrée(s).",
                        "Synchronisation CabiNet",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "La synchronisation des permissions a échoué :\n\n" +
                    ex.Message,
                    "CabiNet",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                return;
            }

            // 2. Afficher le formulaire de connexion
            using (LoginForm login = new LoginForm())
            {
                DialogResult result = login.ShowDialog();

                // L'utilisateur a fermé la fenêtre ou la connexion a échoué
                if (result != DialogResult.OK ||
                    login.AuthenticatedUser == null)
                {
                    return;
                }

                // 3. Récupérer la session authentifiée
                UserSession session = login.AuthenticatedUser;

                // 4. Créer le dashboard correspondant au rôle
                Form dashboard;

                try
                {
                    dashboard = DashboardRouter.Create(session);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        "Impossible d'ouvrir votre espace de travail :\n\n" +
                        ex.Message,
                        "CabiNet",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);

                    return;
                }

                // 5. Le dashboard devient le formulaire principal
                Application.Run(dashboard);
            }
        }
    }
}
