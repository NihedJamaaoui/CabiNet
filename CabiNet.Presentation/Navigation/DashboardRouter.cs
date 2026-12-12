using CabiNet.Models;
using CabiNet.Presentation.Forms;
using System;
using System.Globalization;
using System.Text;
using System.Windows.Forms;

namespace CabiNet.Presentation.Navigation
{
    /// <summary>
    /// Choisit l'espace de travail selon le rôle de l'utilisateur.
    /// Le routage se fait d'abord par NOM de rôle (robuste si les identifiants
    /// diffèrent d'une base à l'autre), puis par identifiant en secours.
    /// </summary>
    public static class DashboardRouter
    {
        public static Form Create(UserSession session)
        {
            if (session == null)
                throw new ArgumentNullException("session");

            string role = Normalize(session.RoleName);

            if (role.Contains("admin"))
                return new AdminDashboardForm(session);

            if (role.Contains("medecin") || role.Contains("doctor"))
                return new DoctorDashboardForm(session);

            if (role.Contains("infirm") || role.Contains("nurse"))
                return new NurseDashboardForm(session);

            if (role.Contains("secr") || role.Contains("accueil") || role.Contains("reception"))
                return new SecretaryDashboardForm(session);

            // Secours : identifiants historiques des rôles.
            switch (session.RoleId)
            {
                case 1:
                    return new AdminDashboardForm(session);

                case 2:
                    return new DoctorDashboardForm(session);

                case 3:
                    return new NurseDashboardForm(session);

                case 4:
                    return new SecretaryDashboardForm(session);

                default:
                    throw new InvalidOperationException(
                        "Aucun espace de travail n'est associé à ce rôle."
                    );
            }
        }

        /// <summary>Minuscules sans accents : « Médecin » → « medecin ».</summary>
        private static string Normalize(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return "";

            string decomposed = value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder();

            foreach (char c in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    builder.Append(c);
            }

            return builder.ToString();
        }
    }
}
