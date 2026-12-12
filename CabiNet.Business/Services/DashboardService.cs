
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using CabiNet.Data.Repositories;
using CabiNet.Models.Dashboard;

namespace CabiNet.Business.Services
{
    public class DashboardService
    {
        // =========================================
        // 1. REPOSITORY
        // =========================================

        private readonly DashboardRepository repository;

        // =========================================
        // 2. CONSTRUCTEUR
        // =========================================

        public DashboardService()
        {
            repository = new DashboardRepository();
        }

        // =========================================
        // 3. STATISTIQUES GENERALES
        // =========================================

        public async Task<DashboardStatistics> GetStatisticsAsync()
        {
            DashboardStatistics statistics =
                await repository.GetStatisticsAsync();

            if (statistics == null)
            {
                throw new InvalidOperationException(
                    "Impossible de récupérer les statistiques."
                );
            }

            if (statistics.TotalUsers !=
                statistics.ActiveUsers + statistics.InactiveUsers)
            {
                throw new InvalidOperationException(
                    "Les statistiques des utilisateurs sont incohérentes."
                );
            }

            return statistics;
        }

        // =========================================
        // 4. REPARTITION DES ROLES
        // =========================================

        public async Task<List<RoleStatistic>> GetRoleDistributionAsync()
        {
            List<RoleStatistic> roles =
                await repository.GetRoleDistributionAsync();

            if (roles == null)
            {
                throw new InvalidOperationException(
                    "Impossible de récupérer la répartition des rôles."
                );
            }

            return roles;
        }

        // =========================================
        // 5. ACTIVITES RECENTES
        // =========================================

        public async Task<List<RecentActivity>> GetRecentActivitiesAsync()
        {
            List<RecentActivity> activities =
                await repository.GetRecentActivitiesAsync();

            if (activities == null)
            {
                throw new InvalidOperationException(
                    "Impossible de récupérer les activités récentes."
                );
            }

            return activities;
        }
    }
}
