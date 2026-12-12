
using System.Configuration;
using System.Data.SqlClient;

namespace CabiNet.Data.Context
{
    public static class DatabaseConnection
    {
        public static SqlConnection GetConnection()
        {
            string connectionString =
                ConfigurationManager.ConnectionStrings[
                    "CabiNetConnection"
                ].ConnectionString;

            return new SqlConnection(connectionString);
        }
    }
}
