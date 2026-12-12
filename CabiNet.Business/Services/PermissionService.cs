
using System;
using System.Collections.Generic;
using CabiNet.Data.Repositories;
using CabiNet.Models.Entities;

namespace CabiNet.Business.Services
{
    public class PermissionService
    {
        private readonly PermissionRepository _repository;
        private readonly PermissionAuthorizationService _authorization;

        public PermissionService()
        {
            _repository = new PermissionRepository();
            _authorization = new PermissionAuthorizationService();
        }

        public List<Permission> GetAllPermissions(int currentUserId)
        {
            _authorization.EnsurePermission(
                currentUserId, "permissions.view");

            return _repository.GetAll();
        }

        public List<string> GetModules(int currentUserId)
        {
            _authorization.EnsurePermission(
                currentUserId, "permissions.view");

            return _repository.GetModules();
        }

        public int GetTotalActivePermissions(int currentUserId)
        {
            _authorization.EnsurePermission(
                currentUserId, "permissions.view");

            return _repository.CountActive();
        }
        public List<Permission> GetMenuPermissionsByUserId(int userId)
        {
            if (userId <= 0)
                throw new ArgumentException("Utilisateur invalide.");

            return _repository.GetMenuPermissionsByUserId(userId);
        }

    }
}
