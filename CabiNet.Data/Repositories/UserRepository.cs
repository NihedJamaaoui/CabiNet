using CabiNet.Data.Context;
using CabiNet.Models.Entities;
using CabiNet.Models.Users;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CabiNet.Data.Repositories
{
    public class UserRepository
    {
        // =========================================
        // 1. LISTE ET FILTRES
        // =========================================

        public async Task<List<User>> GetAllAsync(UserFilter filter)
        {
            List<User> users = new List<User>();

            string query = @"
                SELECT
                    u.UserId,
                    u.FirstName,
                    u.LastName,
                    u.Email,
                    u.Username,
                    u.PasswordHash,
                    u.RoleId,
                    r.RoleName,
                    u.IsActive,
                    u.CreatedAt
                FROM dbo.Users u
                INNER JOIN dbo.Roles r
                    ON u.RoleId = r.RoleId
                WHERE
                    (
                        @Search = ''
                        OR u.FirstName LIKE @Pattern
                        OR u.LastName LIKE @Pattern
                        OR u.Email LIKE @Pattern
                        OR u.Username LIKE @Pattern
                    )
                    AND
                    (
                        @RoleId IS NULL
                        OR u.RoleId = @RoleId
                    )
                    AND
                    (
                        @IsActive IS NULL
                        OR u.IsActive = @IsActive
                    )
                ORDER BY u.CreatedAt DESC, u.UserId DESC;
            ";

            using (SqlConnection connection =
                   DatabaseConnection.GetConnection())
            using (SqlCommand command =
                   new SqlCommand(query, connection))
            {
                string search = (filter.SearchText ?? "").Trim();

                command.Parameters.Add(
                    "@Search", SqlDbType.NVarChar, 150
                ).Value = search;

                command.Parameters.Add(
                    "@Pattern", SqlDbType.NVarChar, 302
                ).Value = "%" + search + "%";

                command.Parameters.Add(
                    "@RoleId", SqlDbType.Int
                ).Value = (object)filter.RoleId ?? DBNull.Value;

                command.Parameters.Add(
                    "@IsActive", SqlDbType.Bit
                ).Value = (object)filter.IsActive ?? DBNull.Value;

                await connection.OpenAsync();

                using (SqlDataReader reader =
                       await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        users.Add(MapUser(reader));
                    }
                }
            }

            return users;
        }

        // =========================================
        // 2. UTILISATEUR PAR IDENTIFIANT
        // =========================================

        public async Task<User> GetByIdAsync(int userId)
        {
            string query = @"
                SELECT
                    u.UserId,
                    u.FirstName,
                    u.LastName,
                    u.Email,
                    u.Username,
                    u.PasswordHash,
                    u.RoleId,
                    r.RoleName,
                    u.IsActive,
                    u.CreatedAt
                FROM dbo.Users u
                INNER JOIN dbo.Roles r
                    ON u.RoleId = r.RoleId
                WHERE u.UserId = @UserId;
            ";

            using (SqlConnection connection =
                   DatabaseConnection.GetConnection())
            using (SqlCommand command =
                   new SqlCommand(query, connection))
            {
                command.Parameters.Add(
                    "@UserId", SqlDbType.Int
                ).Value = userId;

                await connection.OpenAsync();

                using (SqlDataReader reader =
                       await command.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        return MapUser(reader);
                    }
                }
            }

            return null;
        }

        // =========================================
        // 3. VERIFICATION EMAIL
        // =========================================

        public async Task<bool> EmailExistsAsync(
            string email, int? excludedUserId = null)
        {
            string query = @"
                SELECT COUNT(*)
                FROM dbo.Users
                WHERE Email = @Email
                  AND (@UserId IS NULL OR UserId <> @UserId);
            ";

            using (SqlConnection connection =
                   DatabaseConnection.GetConnection())
            using (SqlCommand command =
                   new SqlCommand(query, connection))
            {
                command.Parameters.Add(
                    "@Email", SqlDbType.NVarChar, 150
                ).Value = email;

                command.Parameters.Add(
                    "@UserId", SqlDbType.Int
                ).Value = (object)excludedUserId ?? DBNull.Value;

                await connection.OpenAsync();

                int count = Convert.ToInt32(
                    await command.ExecuteScalarAsync());

                return count > 0;
            }
        }

        // =========================================
        // 4. VERIFICATION USERNAME
        // =========================================

        public async Task<bool> UsernameExistsAsync(
            string username, int? excludedUserId = null)
        {
            string query = @"
                SELECT COUNT(*)
                FROM dbo.Users
                WHERE Username = @Username
                  AND (@UserId IS NULL OR UserId <> @UserId);
            ";

            using (SqlConnection connection =
                   DatabaseConnection.GetConnection())
            using (SqlCommand command =
                   new SqlCommand(query, connection))
            {
                command.Parameters.Add(
                    "@Username", SqlDbType.NVarChar, 50
                ).Value = username;

                command.Parameters.Add(
                    "@UserId", SqlDbType.Int
                ).Value = (object)excludedUserId ?? DBNull.Value;

                await connection.OpenAsync();

                int count = Convert.ToInt32(
                    await command.ExecuteScalarAsync());

                return count > 0;
            }
        }

        // =========================================
        // 5. AJOUTER UN UTILISATEUR
        // =========================================

        public async Task<int> AddAsync(User user)
        {
            string query = @"
                INSERT INTO dbo.Users
                (
                    FirstName,
                    LastName,
                    Email,
                    Username,
                    PasswordHash,
                    RoleId,
                    IsActive
                )
                OUTPUT INSERTED.UserId
                VALUES
                (
                    @FirstName,
                    @LastName,
                    @Email,
                    @Username,
                    @PasswordHash,
                    @RoleId,
                    @IsActive
                );
            ";

            using (SqlConnection connection =
                   DatabaseConnection.GetConnection())
            using (SqlCommand command =
                   new SqlCommand(query, connection))
            {
                AddUserParameters(command, user, true);

                await connection.OpenAsync();

                return Convert.ToInt32(
                    await command.ExecuteScalarAsync());
            }
        }

        // =========================================
        // 6. MODIFIER UN UTILISATEUR
        // =========================================

        public async Task<bool> UpdateAsync(User user)
        {
            string query = @"
                UPDATE dbo.Users
                SET
                    FirstName = @FirstName,
                    LastName = @LastName,
                    Email = @Email,
                    Username = @Username,
                    RoleId = @RoleId
                WHERE UserId = @UserId;
            ";

            using (SqlConnection connection =
                   DatabaseConnection.GetConnection())
            using (SqlCommand command =
                   new SqlCommand(query, connection))
            {
                AddUserParameters(command, user, false);

                command.Parameters.Add(
                    "@UserId", SqlDbType.Int
                ).Value = user.UserId;

                await connection.OpenAsync();

                return await command.ExecuteNonQueryAsync() > 0;
            }
        }

        // =========================================
        // 7. ACTIVER / DESACTIVER
        // =========================================

        public async Task<bool> SetActiveAsync(
            int userId, bool isActive)
        {
            string query = @"
                UPDATE dbo.Users
                SET IsActive = @IsActive
                WHERE UserId = @UserId;
            ";

            using (SqlConnection connection =
                   DatabaseConnection.GetConnection())
            using (SqlCommand command =
                   new SqlCommand(query, connection))
            {
                command.Parameters.Add(
                    "@IsActive", SqlDbType.Bit
                ).Value = isActive;

                command.Parameters.Add(
                    "@UserId", SqlDbType.Int
                ).Value = userId;

                await connection.OpenAsync();

                return await command.ExecuteNonQueryAsync() > 0;
            }
        }

        // =========================================
        // 8. SUPPRIMER UN UTILISATEUR
        // =========================================

        public async Task<bool> DeleteAsync(int userId)
        {
            string query = @"
                DELETE FROM dbo.Users
                WHERE UserId = @UserId;
            ";

            using (SqlConnection connection =
                   DatabaseConnection.GetConnection())
            using (SqlCommand command =
                   new SqlCommand(query, connection))
            {
                command.Parameters.Add(
                    "@UserId", SqlDbType.Int
                ).Value = userId;

                await connection.OpenAsync();

                return await command.ExecuteNonQueryAsync() > 0;
            }
        }

        // =========================================
        // 9. MAPPING SQL VERS MODEL
        // =========================================

        private User MapUser(SqlDataReader reader)
        {
            return new User
            {
                UserId = Convert.ToInt32(reader["UserId"]),

                FirstName = reader["FirstName"].ToString(),

                LastName = reader["LastName"].ToString(),

                Email = reader["Email"].ToString(),

                Username = reader["Username"].ToString(),

                PasswordHash = reader["PasswordHash"].ToString(),

                RoleId = Convert.ToInt32(reader["RoleId"]),

                RoleName = reader["RoleName"].ToString(),

                IsActive = Convert.ToBoolean(reader["IsActive"]),

                CreatedAt = Convert.ToDateTime(reader["CreatedAt"])
            };
        }

        // =========================================
        // 10. PARAMETRES COMMUNS
        // =========================================

        private void AddUserParameters(
            SqlCommand command,
            User user,
            bool includePassword)
        {
            command.Parameters.Add(
                "@FirstName", SqlDbType.NVarChar, 100
            ).Value = user.FirstName;

            command.Parameters.Add(
                "@LastName", SqlDbType.NVarChar, 100
            ).Value = user.LastName;

            command.Parameters.Add(
                "@Email", SqlDbType.NVarChar, 150
            ).Value = user.Email;

            command.Parameters.Add(
                "@Username", SqlDbType.NVarChar, 50
            ).Value = user.Username;

            command.Parameters.Add(
                "@RoleId", SqlDbType.Int
            ).Value = user.RoleId;

            if (includePassword)
            {
                command.Parameters.Add(
                    "@PasswordHash", SqlDbType.NVarChar, 500
                ).Value = user.PasswordHash;

                command.Parameters.Add(
                    "@IsActive", SqlDbType.Bit
                ).Value = user.IsActive;
            }
        }
    }
}