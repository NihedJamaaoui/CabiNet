using CabiNet.Data.Context;
using CabiNet.Models.Entities;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CabiNet.Data.Repositories
{
    public class PermissionRepository
    {
        public List<Permission> GetAll()
        {
            var permissions = new List<Permission>();

            using (SqlConnection connection =
                DatabaseConnection.GetConnection())
            {
                const string query = @"
                    SELECT
                        PermissionId,
                        Code,
                        Name,
                        Module,
                        Description,
                        IsActive
                    FROM dbo.Permissions
                    WHERE IsActive = 1
                    ORDER BY Module, Name;";

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    connection.Open();

                    using (SqlDataReader reader =
                        command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            permissions.Add(new Permission
                            {
                                PermissionId = reader.GetInt32(0),
                                Code = reader.GetString(1),
                                Name = reader.GetString(2),
                                Module = reader.GetString(3),
                                Description = reader.IsDBNull(4)
                                    ? null
                                    : reader.GetString(4),
                                IsActive = reader.GetBoolean(5)
                            });
                        }
                    }
                }
            }

            return permissions;
        }

        public List<string> GetModules()
        {
            var modules = new List<string>();

            using (SqlConnection connection =
                DatabaseConnection.GetConnection())
            {
                const string query = @"
                    SELECT DISTINCT Module
                    FROM dbo.Permissions
                    WHERE IsActive = 1
                    ORDER BY Module;";

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    connection.Open();

                    using (SqlDataReader reader =
                        command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            modules.Add(reader.GetString(0));
                        }
                    }
                }
            }

            return modules;
        }

        public int CountActive()
        {
            using (SqlConnection connection =
                DatabaseConnection.GetConnection())
            {
                const string query = @"
                    SELECT COUNT(*)
                    FROM dbo.Permissions
                    WHERE IsActive = 1;";

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    connection.Open();

                    return Convert.ToInt32(
                        command.ExecuteScalar());
                }
            }
        }
        public List<Permission> GetMenuPermissionsByUserId(int userId)
        {
            if (userId <= 0)
                throw new ArgumentException("Utilisateur invalide.");

            var permissions = new List<Permission>();

            const string query = @"
        SELECT DISTINCT
            P.PermissionId,
            P.Code,
            P.Name,
            P.Module,
            P.Description,
            P.IsActive
        FROM dbo.Users U
        INNER JOIN dbo.RolePermissions RP
            ON RP.RoleId = U.RoleId
        INNER JOIN dbo.Permissions P
            ON P.PermissionId = RP.PermissionId
        WHERE U.UserId = @UserId
          AND U.IsActive = 1
          AND P.IsActive = 1
          AND P.Code LIKE '%.view'
        ORDER BY P.Module, P.Name;";

            using (SqlConnection connection = DatabaseConnection.GetConnection())
            using (SqlCommand command = new SqlCommand(query, connection))
            {
                command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;

                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        permissions.Add(new Permission
                        {
                            PermissionId = reader.GetInt32(0),
                            Code = reader.GetString(1),
                            Name = reader.GetString(2),
                            Module = reader.IsDBNull(3) ? "" : reader.GetString(3),
                            Description = reader.IsDBNull(4) ? "" : reader.GetString(4),
                            IsActive = reader.GetBoolean(5)
                        });
                    }
                }
            }

            return permissions;
        }

        public bool InsertIfNotExists(Permission permission)
        {
            if (permission == null)
                throw new ArgumentNullException("permission");

            if (string.IsNullOrWhiteSpace(permission.Code))
                throw new ArgumentException("Code de permission invalide.");

            const string query = @"
        IF NOT EXISTS
        (
            SELECT 1
            FROM dbo.Permissions WITH (UPDLOCK, HOLDLOCK)
            WHERE Code = @Code
        )
        BEGIN
            INSERT INTO dbo.Permissions
            (
                Code,
                Name,
                Module,
                Description,
                IsActive
            )
            VALUES
            (
                @Code,
                @Name,
                @Module,
                @Description,
                1
            );

            SELECT 1;
        END
        ELSE
        BEGIN
            SELECT 0;
        END;";

            using (SqlConnection connection =
                DatabaseConnection.GetConnection())
            using (SqlCommand command =
                new SqlCommand(query, connection))
            {
                command.Parameters.Add("@Code", SqlDbType.NVarChar, 100)
                    .Value = permission.Code.Trim();

                command.Parameters.Add("@Name", SqlDbType.NVarChar, 150)
                    .Value = permission.Name ?? "";

                command.Parameters.Add("@Module", SqlDbType.NVarChar, 100)
                    .Value = permission.Module ?? "";

                command.Parameters.Add("@Description", SqlDbType.NVarChar, -1)
                    .Value = string.IsNullOrWhiteSpace(permission.Description)
                        ? (object)DBNull.Value
                        : permission.Description;

                connection.Open();

                return Convert.ToInt32(command.ExecuteScalar()) == 1;
            }
        }

    }
}
