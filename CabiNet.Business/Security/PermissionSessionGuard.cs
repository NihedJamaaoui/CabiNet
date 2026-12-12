using System;
using CabiNet.Models;

namespace CabiNet.Business.Security
{
    /// <summary>
    /// Garde de permission basée sur la session authentifiée.
    /// À utiliser pour les contrôles d'interface.
    /// Les services métier doivent également vérifier l'autorisation côté serveur.
    /// </summary>
    public static class PermissionSessionGuard
    {
        public static void Ensure(UserSession session, string permissionCode)
        {
            if (session == null)
                throw new UnauthorizedAccessException("Session absente.");

            if (string.IsNullOrWhiteSpace(permissionCode))
                throw new ArgumentException("Code de permission invalide.");

            if (!session.HasPermission(permissionCode))
                throw new UnauthorizedAccessException(
                    "Permission refusée : " + permissionCode);
        }
    }
}
