
using CabiNet.Data.Context;
using CabiNet.Models.Entities;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace CabiNet.Data.Repositories
{
    public class RoleRepository
    {
        public List<Role> GetAll()
        {
            List<Role> roles = new List<Role>();

            string query = @"
                SELECT RoleId, RoleName, Description
                FROM Roles
                ORDER BY RoleId";

            using (SqlConnection connection =
                   DatabaseConnection.GetConnection())
            using (SqlCommand command =
                   new SqlCommand(query, connection))
            {
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        Role role = new Role
                        {
                            RoleId = reader.GetInt32(0),
                            RoleName = reader.GetString(1),
                            Description = reader.IsDBNull(2)
                                ? null
                                : reader.GetString(2)
                        };

                        roles.Add(role);
                    }
                }
            }

            return roles;
        }
    }
}
