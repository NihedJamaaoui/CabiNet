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
    public class RolePermissionRepository
    {
        public List<RolePermission> GetByRoleId(int roleId)
        {
            var result = new List<RolePermission>();

            using (SqlConnection connection =
                DatabaseConnection.GetConnection())
            {
                const string query = @"
                    SELECT
                        RP.RoleId,
                        RP.PermissionId,
                        RP.AssignedAt,
                        P.Code,
                        P.Name,
                        P.Module
                    FROM dbo.RolePermissions RP
                    INNER JOIN dbo.Permissions P
                        ON P.PermissionId = RP.PermissionId
                    WHERE RP.RoleId = @RoleId
                    ORDER BY P.Module, P.Name;";

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    command.Parameters.Add(
                        "@RoleId", SqlDbType.Int).Value = roleId;

                    connection.Open();

                    using (SqlDataReader reader =
                        command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            result.Add(new RolePermission
                            {
                                RoleId = reader.GetInt32(0),
                                PermissionId = reader.GetInt32(1),
                                AssignedAt = reader.GetDateTime(2),
                                PermissionCode = reader.GetString(3),
                                PermissionName = reader.GetString(4),
                                Module = reader.GetString(5)
                            });
                        }
                    }
                }
            }

            return result;
        }

        public void SaveRolePermissions(
            int roleId,
            List<int> permissionIds,
            int currentUserId)
        {
            if (roleId <= 0)
                throw new ArgumentException("Rôle invalide.");

            if (permissionIds == null)
                throw new ArgumentNullException(
                    nameof(permissionIds));

            if (currentUserId <= 0)
                throw new ArgumentException(
                    "Utilisateur connecté invalide.");

            List<int> uniqueIds = permissionIds.Distinct().ToList();

            if (uniqueIds.Count != permissionIds.Count)
                throw new ArgumentException(
                    "La liste contient des permissions en double.");

            using (SqlConnection connection =
                DatabaseConnection.GetConnection())
            {
                connection.Open();

                using (SqlTransaction transaction =
                    connection.BeginTransaction())
                {
                    try
                    {
                        // 1. Vérifier que le rôle existe.
                        const string roleQuery = @"
                            SELECT COUNT(*)
                            FROM dbo.Roles
                            WHERE RoleId = @RoleId;";

                        using (SqlCommand command =
                            new SqlCommand(
                                roleQuery, connection, transaction))
                        {
                            command.Parameters.Add(
                                "@RoleId", SqlDbType.Int).Value = roleId;

                            if (Convert.ToInt32(
                                command.ExecuteScalar()) != 1)
                            {
                                throw new Exception(
                                    "Le rôle demandé n'existe pas.");
                            }
                        }

                        // 2. Vérifier les permissions sélectionnées.
                        foreach (int permissionId in uniqueIds)
                        {
                            const string validationQuery = @"
                                SELECT COUNT(*)
                                FROM dbo.Permissions
                                WHERE PermissionId = @PermissionId
                                  AND IsActive = 1;";

                            using (SqlCommand command =
                                new SqlCommand(
                                    validationQuery,
                                    connection,
                                    transaction))
                            {
                                command.Parameters.Add(
                                    "@PermissionId",
                                    SqlDbType.Int).Value = permissionId;

                                if (Convert.ToInt32(
                                    command.ExecuteScalar()) != 1)
                                {
                                    throw new Exception(
                                        "Permission invalide : "
                                        + permissionId);
                                }
                            }
                        }

                        // 3. Supprimer les anciennes associations.
                        const string deleteQuery = @"
                            DELETE FROM dbo.RolePermissions
                            WHERE RoleId = @RoleId;";

                        using (SqlCommand command =
                            new SqlCommand(
                                deleteQuery, connection, transaction))
                        {
                            command.Parameters.Add(
                                "@RoleId", SqlDbType.Int).Value = roleId;

                            command.ExecuteNonQuery();
                        }

                        // 4. Insérer les nouvelles associations.
                        const string insertQuery = @"
                            INSERT INTO dbo.RolePermissions
                                (RoleId, PermissionId)
                            VALUES
                                (@RoleId, @PermissionId);";

                        foreach (int permissionId in uniqueIds)
                        {
                            using (SqlCommand command =
                                new SqlCommand(
                                    insertQuery,
                                    connection,
                                    transaction))
                            {
                                command.Parameters.Add(
                                    "@RoleId",
                                    SqlDbType.Int).Value = roleId;

                                command.Parameters.Add(
                                    "@PermissionId",
                                    SqlDbType.Int).Value = permissionId;

                                command.ExecuteNonQuery();
                            }
                        }

                        // 5. Enregistrer l'opération dans ActivityLogs.
                        const string logQuery = @"
                            INSERT INTO dbo.ActivityLogs
                                (UserId, ActionName, Description)
                            VALUES
                                (@UserId, @ActionName, @Description);";

                        using (SqlCommand command =
                            new SqlCommand(
                                logQuery, connection, transaction))
                        {
                            command.Parameters.Add(
                                "@UserId",
                                SqlDbType.Int).Value = currentUserId;

                            command.Parameters.Add(
                                "@ActionName",
                                SqlDbType.NVarChar, 200).Value =
                                "ROLE_PERMISSIONS_UPDATED";

                            command.Parameters.Add(
                                "@Description",
                                SqlDbType.NVarChar, 1000).Value =
                                "Modification des permissions du rôle ID "
                                + roleId;

                            command.ExecuteNonQuery();
                        }

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public List<string> GetPermissionCodesByUserId(int userId)
        {
            var permissions = new List<string>();

            using (SqlConnection connection =
                DatabaseConnection.GetConnection())
            {
                const string query = @"
            SELECT DISTINCT P.Code
            FROM dbo.Users U
            INNER JOIN dbo.RolePermissions RP
                ON RP.RoleId = U.RoleId
            INNER JOIN dbo.Permissions P
                ON P.PermissionId = RP.PermissionId
            WHERE U.UserId = @UserId
              AND U.IsActive = 1
              AND P.IsActive = 1;";

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    command.Parameters.Add(
                        "@UserId", SqlDbType.Int).Value = userId;

                    connection.Open();

                    using (SqlDataReader reader =
                        command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            permissions.Add(reader.GetString(0));
                        }
                    }
                }
            }

            return permissions;
        }

    }
}
