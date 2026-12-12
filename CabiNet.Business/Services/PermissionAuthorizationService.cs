
using System;
using System.Collections.Generic;
using CabiNet.Data.Repositories;

namespace CabiNet.Business.Services
{
    public class PermissionAuthorizationService
    {
        private readonly RolePermissionRepository _repository;

        public PermissionAuthorizationService()
        {
            _repository = new RolePermissionRepository();
        }

        public List<string> GetUserPermissions(int userId)
        {
            if (userId <= 0)
                throw new ArgumentException("Utilisateur invalide.");

            return _repository.GetPermissionCodesByUserId(userId);
        }

        public bool HasPermission(int userId, string permissionCode)
        {
            if (userId <= 0 || string.IsNullOrWhiteSpace(permissionCode))
                return false;

            List<string> permissions =
                _repository.GetPermissionCodesByUserId(userId);

            return permissions.Exists(p =>
                string.Equals(
                    p,
                    permissionCode,
                    StringComparison.OrdinalIgnoreCase));
        }

        public void EnsurePermission(int userId, string permissionCode)
        {
            if (!HasPermission(userId, permissionCode))
            {
                throw new UnauthorizedAccessException(
                    "Vous ne disposez pas de l'autorisation nécessaire : "
                    + permissionCode);
            }
        }
    }
}
