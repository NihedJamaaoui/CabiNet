
using CabiNet.Data.Context;
using CabiNet.Models;
using CabiNet.Models.Entities;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace CabiNet.Data.Repositories
{
    public class AuthenticationRepository
    {
        public User GetByUsername(string username)
        {
            using (SqlConnection connection =
                   DatabaseConnection.GetConnection())
            {
                const string sql = @"
                    SELECT
                        u.UserId,
                        u.FirstName,
                        u.LastName,
                        u.Email,
                        u.Username,
                        u.PasswordHash,
                        u.RoleId,
                        r.RoleName,
                        u.IsActive
                    FROM Users u
                    INNER JOIN Roles r ON r.RoleId = u.RoleId
                    WHERE u.Username = @Username;";

                using (SqlCommand command =
                       new SqlCommand(sql, connection))
                {
                    command.Parameters.Add(
                        "@Username", SqlDbType.NVarChar, 100
                    ).Value = username;

                    connection.Open();

                    using (SqlDataReader reader =
                           command.ExecuteReader())
                    {
                        if (!reader.Read())
                            return null;

                        return new User
                        {
                            UserId = reader.GetInt32(
                                reader.GetOrdinal("UserId")),

                            FirstName = reader.GetString(
                                reader.GetOrdinal("FirstName")),

                            LastName = reader.GetString(
                                reader.GetOrdinal("LastName")),

                            Email = reader.GetString(
                                reader.GetOrdinal("Email")),

                            Username = reader.GetString(
                                reader.GetOrdinal("Username")),

                            PasswordHash = reader.GetString(
                                reader.GetOrdinal("PasswordHash")),

                            RoleId = reader.GetInt32(
                                reader.GetOrdinal("RoleId")),

                            RoleName = reader.GetString(
                                reader.GetOrdinal("RoleName")),

                            IsActive = reader.GetBoolean(
                                reader.GetOrdinal("IsActive"))
                        };
                    }
                }
            }
        }

        public List<string> GetPermissions(int roleId)
        {
            var permissions = new List<string>();

            using (SqlConnection connection =
                   DatabaseConnection.GetConnection())
            {
                const string sql = @"
                    SELECT DISTINCT p.Code
                    FROM RolePermissions rp
                    INNER JOIN Permissions p
                        ON p.PermissionId = rp.PermissionId
                    WHERE rp.RoleId = @RoleId
                      AND p.IsActive = 1;";

                using (SqlCommand command =
                       new SqlCommand(sql, connection))
                {
                    command.Parameters.Add(
                        "@RoleId", SqlDbType.Int
                    ).Value = roleId;

                    connection.Open();

                    using (SqlDataReader reader =
                           command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            permissions.Add(
                                reader.GetString(0)
                            );
                        }
                    }
                }
            }

            return permissions;
        }
    }
}
