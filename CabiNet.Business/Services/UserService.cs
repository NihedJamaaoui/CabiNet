
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using CabiNet.Business.Security;
using CabiNet.Data.Repositories;
using CabiNet.Models.Entities;
using CabiNet.Models.Users;

namespace CabiNet.Business.Services
{
    public class UserService
    {
        // =========================================
        // 1. DEPENDANCES
        // =========================================

        private readonly UserRepository userRepository;
        private readonly RoleRepository roleRepository;

        public UserService()
        {
            userRepository = new UserRepository();
            roleRepository = new RoleRepository();
        }

        // =========================================
        // 2. RECUPERER LES ROLES
        // =========================================

        public List<Role> GetRoles()
        {
            return roleRepository.GetAll();
        }

        // =========================================
        // 3. RECUPERER LA LISTE DES UTILISATEURS
        // =========================================

        public async Task<List<User>> GetUsersAsync(
            UserFilter filter)
        {
            if (filter == null)
                filter = new UserFilter();

            if (filter.SearchText == null)
                filter.SearchText = "";

            filter.SearchText = filter.SearchText.Trim();

            return await userRepository.GetAllAsync(filter);
        }

        // =========================================
        // 4. RECUPERER UN UTILISATEUR PAR ID
        // =========================================

        public async Task<User> GetUserByIdAsync(int userId)
        {
            if (userId <= 0)
            {
                throw new ArgumentException(
                    "Identifiant utilisateur invalide.");
            }

            User user =
                await userRepository.GetByIdAsync(userId);

            if (user == null)
            {
                throw new InvalidOperationException(
                    "Utilisateur introuvable.");
            }

            return user;
        }

        // =========================================
        // 5. AJOUTER UN UTILISATEUR
        // =========================================

        public async Task<int> AddUserAsync(
            User user,
            string plainPassword)
        {
            // VALIDATION DES INFORMATIONS
            ValidateUser(user);

            // VALIDATION DU MOT DE PASSE
            ValidatePassword(plainPassword);

            // VERIFICATION DU ROLE
            ValidateRole(user.RoleId);

            // NORMALISATION
            NormalizeUser(user);

            // VERIFICATION EMAIL
            if (await userRepository.EmailExistsAsync(user.Email))
            {
                throw new InvalidOperationException(
                    "Cette adresse email est déjà utilisée.");
            }

            // VERIFICATION USERNAME
            if (await userRepository.UsernameExistsAsync(user.Username))
            {
                throw new InvalidOperationException(
                    "Ce nom d'utilisateur est déjà utilisé.");
            }

            // HACHAGE DU MOT DE PASSE
            user.PasswordHash =
                PasswordHasher.Hash(plainPassword);

            // NOUVEAU COMPTE ACTIF PAR DEFAUT
            user.IsActive = true;

            // INSERTION EN BASE
            int newUserId =
                await userRepository.AddAsync(user);

            if (newUserId <= 0)
            {
                throw new InvalidOperationException(
                    "La création du compte a échoué.");
            }

            return newUserId;
        }

        // =========================================
        // 6. MODIFIER UN UTILISATEUR
        // =========================================

        public async Task UpdateUserAsync(User user)
        {
            if (user == null || user.UserId <= 0)
            {
                throw new ArgumentException(
                    "Utilisateur invalide.");
            }

            // VALIDATION
            ValidateUser(user);

            ValidateRole(user.RoleId);

            // RECUPERER L'UTILISATEUR EXISTANT
            User existing =
                await userRepository.GetByIdAsync(user.UserId);

            if (existing == null)
            {
                throw new InvalidOperationException(
                    "Utilisateur introuvable.");
            }

            // VERIFIER EMAIL
            if (await userRepository.EmailExistsAsync(
                user.Email, user.UserId))
            {
                throw new InvalidOperationException(
                    "Cette adresse email est déjà utilisée.");
            }

            // VERIFIER USERNAME
            if (await userRepository.UsernameExistsAsync(
                user.Username, user.UserId))
            {
                throw new InvalidOperationException(
                    "Ce nom d'utilisateur est déjà utilisé.");
            }

            // NORMALISATION
            NormalizeUser(user);

            // PROTECTION DU DERNIER ADMINISTRATEUR ACTIF
            bool wasAdministrator =
                IsAdministrator(existing.RoleName);

            bool remainsAdministrator =
                IsAdministrator(
                    GetRoleName(user.RoleId));

            bool losesAdministratorAccess =
                !user.IsActive || !remainsAdministrator;

            if (wasAdministrator &&
                existing.IsActive &&
                losesAdministratorAccess)
            {
                int activeAdmins =
                    await CountActiveAdministratorsAsync();

                if (activeAdmins <= 1)
                {
                    throw new InvalidOperationException(
                        "Impossible de désactiver ou de retirer le rôle du dernier administrateur actif.");
                }
            }

            // MODIFICATION
            bool updated =
                await userRepository.UpdateAsync(user);

            if (!updated)
            {
                throw new InvalidOperationException(
                    "La modification de l'utilisateur a échoué.");
            }

            // Le statut est modifié séparément par SetUserActiveAsync.
        }

        // =========================================
        // 7. ACTIVER / DESACTIVER UN UTILISATEUR
        // =========================================

        public async Task SetUserActiveAsync(
            int userId,
            bool isActive)
        {
            if (userId <= 0)
            {
                throw new ArgumentException(
                    "Identifiant utilisateur invalide.");
            }

            User user =
                await userRepository.GetByIdAsync(userId);

            if (user == null)
            {
                throw new InvalidOperationException(
                    "Utilisateur introuvable.");
            }

            // AUCUN CHANGEMENT NECESSAIRE
            if (user.IsActive == isActive)
                return;

            // PROTECTION DU DERNIER ADMINISTRATEUR
            if (!isActive &&
                IsAdministrator(user.RoleName))
            {
                int activeAdmins =
                    await CountActiveAdministratorsAsync();

                if (activeAdmins <= 1)
                {
                    throw new InvalidOperationException(
                        "Impossible de désactiver le dernier administrateur actif.");
                }
            }

            bool updated =
                await userRepository.SetActiveAsync(
                    userId,
                    isActive);

            if (!updated)
            {
                throw new InvalidOperationException(
                    "Impossible de modifier le statut du compte.");
            }
        }

        // =========================================
        // 8. SUPPRIMER UN UTILISATEUR
        // =========================================

        public async Task DeleteUserAsync(int userId)
        {
            if (userId <= 0)
            {
                throw new ArgumentException(
                    "Identifiant utilisateur invalide.");
            }

            User user =
                await userRepository.GetByIdAsync(userId);

            if (user == null)
            {
                throw new InvalidOperationException(
                    "Utilisateur introuvable.");
            }

            // PROTECTION DU DERNIER ADMINISTRATEUR
            if (user.IsActive &&
                IsAdministrator(user.RoleName))
            {
                int activeAdmins =
                    await CountActiveAdministratorsAsync();

                if (activeAdmins <= 1)
                {
                    throw new InvalidOperationException(
                        "Impossible de supprimer le dernier administrateur actif.");
                }
            }

            bool deleted =
                await userRepository.DeleteAsync(userId);

            if (!deleted)
            {
                throw new InvalidOperationException(
                    "La suppression de l'utilisateur a échoué.");
            }
        }

        // =========================================
        // 9. COMPTER LES ADMINISTRATEURS ACTIFS
        // =========================================

        private async Task<int> CountActiveAdministratorsAsync()
        {
            int administratorRoleId =
                GetAdministratorRoleId();

            UserFilter filter = new UserFilter();

            filter.RoleId = administratorRoleId;

            filter.IsActive = true;

            List<User> administrators =
                await userRepository.GetAllAsync(filter);

            return administrators.Count;
        }

        // =========================================
        // 10. RECUPERER L'ID DU ROLE ADMINISTRATEUR
        // =========================================

        private int GetAdministratorRoleId()
        {
            List<Role> roles =
                roleRepository.GetAll();

            foreach (Role role in roles)
            {
                if (IsAdministrator(role.RoleName))
                {
                    return role.RoleId;
                }
            }

            throw new InvalidOperationException(
                "Le rôle Administrateur est introuvable dans la base de données.");
        }

        // =========================================
        // 11. RECUPERER LE NOM D'UN ROLE
        // =========================================

        private string GetRoleName(int roleId)
        {
            List<Role> roles =
                roleRepository.GetAll();

            foreach (Role role in roles)
            {
                if (role.RoleId == roleId)
                {
                    return role.RoleName;
                }
            }

            throw new InvalidOperationException(
                "Le rôle sélectionné est introuvable.");
        }

        // =========================================
        // 12. VERIFIER SI UN ROLE EST ADMINISTRATEUR
        // =========================================

        private bool IsAdministrator(string roleName)
        {
            return string.Equals(
                roleName,
                "Administrateur",
                StringComparison.OrdinalIgnoreCase);
        }

        // =========================================
        // 13. VALIDATION DES INFORMATIONS
        // =========================================

        private void ValidateUser(User user)
        {
            if (user == null)
            {
                throw new ArgumentNullException(
                    "user",
                    "Les informations utilisateur sont obligatoires.");
            }

            if (string.IsNullOrWhiteSpace(user.FirstName))
            {
                throw new ArgumentException(
                    "Le prénom est obligatoire.");
            }

            if (string.IsNullOrWhiteSpace(user.LastName))
            {
                throw new ArgumentException(
                    "Le nom est obligatoire.");
            }

            if (string.IsNullOrWhiteSpace(user.Email))
            {
                throw new ArgumentException(
                    "L'adresse email est obligatoire.");
            }

            if (string.IsNullOrWhiteSpace(user.Username))
            {
                throw new ArgumentException(
                    "Le nom d'utilisateur est obligatoire.");
            }

            if (user.FirstName.Trim().Length > 100)
            {
                throw new ArgumentException(
                    "Le prénom ne doit pas dépasser 100 caractères.");
            }

            if (user.LastName.Trim().Length > 100)
            {
                throw new ArgumentException(
                    "Le nom ne doit pas dépasser 100 caractères.");
            }

            if (user.Email.Trim().Length > 150)
            {
                throw new ArgumentException(
                    "L'adresse email ne doit pas dépasser 150 caractères.");
            }

            if (user.Username.Trim().Length > 50)
            {
                throw new ArgumentException(
                    "Le nom d'utilisateur ne doit pas dépasser 50 caractères.");
            }

            // VALIDATION EMAIL
            if (!Regex.IsMatch(
                user.Email.Trim(),
                @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                throw new ArgumentException(
                    "L'adresse email n'est pas valide.");
            }

            // VALIDATION ROLE
            if (user.RoleId <= 0)
            {
                throw new ArgumentException(
                    "Veuillez sélectionner un rôle.");
            }
        }

        // =========================================
        // 14. NORMALISATION DES INFORMATIONS
        // =========================================

        private void NormalizeUser(User user)
        {
            user.FirstName =
                user.FirstName.Trim();

            user.LastName =
                user.LastName.Trim();

            user.Email =
                user.Email.Trim();

            user.Username =
                user.Username.Trim();
        }

        // =========================================
        // 15. VALIDATION DU ROLE
        // =========================================

        private void ValidateRole(int roleId)
        {
            if (roleId <= 0)
            {
                throw new ArgumentException(
                    "Veuillez sélectionner un rôle.");
            }

            List<Role> roles =
                roleRepository.GetAll();

            foreach (Role role in roles)
            {
                if (role.RoleId == roleId)
                    return;
            }

            throw new InvalidOperationException(
                "Le rôle sélectionné n'existe pas.");
        }

        // =========================================
        // 16. VALIDATION DU MOT DE PASSE
        // =========================================

        private void ValidatePassword(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                throw new ArgumentException(
                    "Le mot de passe est obligatoire.");
            }

            if (password.Length < 8)
            {
                throw new ArgumentException(
                    "Le mot de passe doit contenir au moins 8 caractères.");
            }

            if (!Regex.IsMatch(password, "[A-Z]"))
            {
                throw new ArgumentException(
                    "Le mot de passe doit contenir au moins une majuscule.");
            }

            if (!Regex.IsMatch(password, "[a-z]"))
            {
                throw new ArgumentException(
                    "Le mot de passe doit contenir au moins une minuscule.");
            }

            if (!Regex.IsMatch(password, "[0-9]"))
            {
                throw new ArgumentException(
                    "Le mot de passe doit contenir au moins un chiffre.");
            }
        }
    }
}
