using System;
using CabiNet.Business.Security;
using CabiNet.Data.Repositories;
using CabiNet.Models;
using CabiNet.Models.Entities;

namespace CabiNet.Business.Services
{
    public class AuthenticationService
    {
        private readonly AuthenticationRepository _repository;
        private readonly RolePermissionRepository _rolePermissionRepository;

        public AuthenticationService()
        {
            _repository = new AuthenticationRepository();
            _rolePermissionRepository = new RolePermissionRepository();
        }

        public UserSession Authenticate(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
                return null;

            User user = _repository.GetByUsername(username.Trim());

            if (user == null || !user.IsActive)
                return null;

            if (string.IsNullOrWhiteSpace(user.PasswordHash) ||
                !PasswordHasher.Verify(password, user.PasswordHash))
                return null;

            return new UserSession
            {
                UserId = user.UserId,
                RoleId = user.RoleId,
                RoleName = user.RoleName,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Permissions = _rolePermissionRepository.GetPermissionCodesByUserId(user.UserId)
            };
        }
    }
}
