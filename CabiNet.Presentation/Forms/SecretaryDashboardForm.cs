using CabiNet.Models;

namespace CabiNet.Presentation.Forms
{
    /// <summary>
    /// Espace Secrétariat médical. Les modules affichés dans le menu sont ceux
    /// dont l'attribut [ModulePage] correspond aux permissions du rôle
    /// (Accueil, Gestion des patients, Rendez-vous, Disponibilités des médecins).
    /// </summary>
    public class SecretaryDashboardForm : RoleDashboardForm
    {
        public SecretaryDashboardForm(UserSession session)
            : base(session, "Espace Secrétariat")
        {
        }
    }
}
