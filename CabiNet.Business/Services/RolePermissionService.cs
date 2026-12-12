
using System;
using System.Collections.Generic;

using CabiNet.Data.Repositories;
using CabiNet.Models.Entities;
using System.Linq;

namespace CabiNet.Business.Services
{
    public class RolePermissionService
    {
        private readonly RolePermissionRepository _repository;
        private readonly PermissionAuthorizationService _authorization;

        public RolePermissionService()
        {
            _repository = new RolePermissionRepository();
            _authorization = new PermissionAuthorizationService();
        }

        // Consulter les permissions d'un rôle
        public List<RolePermission> GetByRoleId(
            int roleId,
            int currentUserId)
        {
            _authorization.EnsurePermission(
                currentUserId, "permissions.view");

            if (roleId <= 0)
                throw new ArgumentException("Rôle invalide.");

            return _repository.GetByRoleId(roleId);
        }

        // Attribuer ou retirer les permissions d'un rôle
        public void SavePermissions(
            int roleId,
            List<int> permissionIds,
            int currentUserId)
        {
            // Vérifier l'autorisation de l'administrateur connecté
            _authorization.EnsurePermission(
                currentUserId, "permissions.assign");

            if (roleId <= 0)
                throw new ArgumentException("Rôle invalide.");

            if (permissionIds == null)
                throw new ArgumentNullException(nameof(permissionIds));

            // Protection du rôle Administrateur
            RoleRepository roleRepository = new RoleRepository();

            Role role = roleRepository.GetAll()
                .FirstOrDefault(r => r.RoleId == roleId);

            if (role == null)
                throw new InvalidOperationException("Rôle introuvable.");

            if (string.Equals(
                role.RoleName,
                "Administrateur",
                StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Les permissions du rôle Administrateur sont protégées.");
            }

            // Enregistrer les modifications
            _repository.SaveRolePermissions(
                roleId,
                permissionIds,
                currentUserId);
        }
    }
}
