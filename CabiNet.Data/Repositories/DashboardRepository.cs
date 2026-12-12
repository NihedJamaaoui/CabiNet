
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Threading.Tasks;

using CabiNet.Data.Context;
using CabiNet.Models.Dashboard;

namespace CabiNet.Data.Repositories
{
    public class DashboardRepository
    {
        // =========================================
        // 1. STATISTIQUES GENERALES
        // =========================================

        public async Task<DashboardStatistics> GetStatisticsAsync()
        {
            string query = @"
                SELECT
                    (SELECT COUNT(*)
                     FROM dbo.Users) AS TotalUsers,

                    (SELECT COUNT(*)
                     FROM dbo.Users
                     WHERE IsActive = 1) AS ActiveUsers,

                    (SELECT COUNT(*)
                     FROM dbo.Users
                     WHERE IsActive = 0) AS InactiveUsers,

                    (SELECT COUNT(*)
                     FROM dbo.Roles) AS TotalRoles;
            ";

            using (SqlConnection connection =
                   DatabaseConnection.GetConnection())
            using (SqlCommand command =
                   new SqlCommand(query, connection))
            {
                await connection.OpenAsync().ConfigureAwait(false);

                using (SqlDataReader reader =
                       await command.ExecuteReaderAsync().ConfigureAwait(false))
                {
                    if (await reader.ReadAsync().ConfigureAwait(false))
                    {
                        return new DashboardStatistics
                        {
                            TotalUsers = Convert.ToInt32(
                                reader["TotalUsers"]),

                            ActiveUsers = Convert.ToInt32(
                                reader["ActiveUsers"]),

                            InactiveUsers = Convert.ToInt32(
                                reader["InactiveUsers"]),

                            TotalRoles = Convert.ToInt32(
                                reader["TotalRoles"])
                        };
                    }
                }
            }

            return new DashboardStatistics();
        }

        // =========================================
        // 2. REPARTITION DES UTILISATEURS PAR ROLE
        // =========================================

        public async Task<List<RoleStatistic>> GetRoleDistributionAsync()
        {
            List<RoleStatistic> results =
                new List<RoleStatistic>();

            string query = @"
                SELECT
                    r.RoleName,
                    COUNT(u.UserId) AS UserCount
                FROM dbo.Roles r
                LEFT JOIN dbo.Users u
                    ON r.RoleId = u.RoleId
                GROUP BY r.RoleId, r.RoleName
                ORDER BY r.RoleId;
            ";

            using (SqlConnection connection =
                   DatabaseConnection.GetConnection())
            using (SqlCommand command =
                   new SqlCommand(query, connection))
            {
                await connection.OpenAsync().ConfigureAwait(false);

                using (SqlDataReader reader =
                       await command.ExecuteReaderAsync().ConfigureAwait(false))
                {
                    while (await reader.ReadAsync().ConfigureAwait(false))
                    {
                        results.Add(new RoleStatistic
                        {
                            RoleName = reader["RoleName"].ToString(),

                            UserCount = Convert.ToInt32(
                                reader["UserCount"])
                        });
                    }
                }
            }

            return results;
        }

        // =========================================
        // 3. ACTIVITES RECENTES
        // =========================================

        public async Task<List<RecentActivity>> GetRecentActivitiesAsync()
        {
            List<RecentActivity> activities =
                new List<RecentActivity>();

            string query = @"
                SELECT TOP 10
                    a.ActivityId,

                    COALESCE(
                        NULLIF(
                            LTRIM(RTRIM(
                                ISNULL(u.FirstName, '') + ' ' +
                                ISNULL(u.LastName, '')
                            )),
                            ''
                        ),
                        'Système'
                    ) AS UserName,

                    a.ActionName,
                    a.Description,
                    a.CreatedAt

                FROM dbo.ActivityLogs a

                LEFT JOIN dbo.Users u
                    ON a.UserId = u.UserId

                ORDER BY
                    a.CreatedAt DESC,
                    a.ActivityId DESC;
            ";

            using (SqlConnection connection =
                   DatabaseConnection.GetConnection())
            using (SqlCommand command =
                   new SqlCommand(query, connection))
            {
                await connection.OpenAsync().ConfigureAwait(false);

                using (SqlDataReader reader =
                       await command.ExecuteReaderAsync().ConfigureAwait(false))
                {
                    while (await reader.ReadAsync().ConfigureAwait(false))
                    {
                        activities.Add(new RecentActivity
                        {
                            ActivityId = Convert.ToInt32(
                                reader["ActivityId"]),

                            UserName = reader["UserName"].ToString(),

                            ActionName = reader["ActionName"].ToString(),

                            Description =
                                reader["Description"] == DBNull.Value
                                ? ""
                                : reader["Description"].ToString(),

                            CreatedAt = Convert.ToDateTime(
                                reader["CreatedAt"])
                        });
                    }
                }
            }

            return activities;
        }
    }
}
