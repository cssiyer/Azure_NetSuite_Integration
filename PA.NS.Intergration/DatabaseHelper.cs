using System;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Threading.Tasks;

namespace NetSuiteIntergration
{
    public class DatabaseHelper
    {
        private readonly string _connectionString = "Server=tcp:pasandbox.database.windows.net,1433;Initial Catalog=azureepictransformation;Persist Security Info=False;User ID=sqladmin;Password={your_password};MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;";

        public async Task<int> ExecuteNonQueryAsync(string query, SqlParameter[] parameters)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    if (parameters != null)
                    {
                        command.Parameters.AddRange(parameters);
                    }

                    return await command.ExecuteNonQueryAsync();
                }
            }
        }

        public async Task<DataTable> ExecuteQueryAsync(string query, SqlParameter[] parameters)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    if (parameters != null)
                    {
                        command.Parameters.AddRange(parameters);
                    }

                    using (SqlDataAdapter adapter = new SqlDataAdapter(command))
                    {
                        DataTable dataTable = new DataTable();
                        adapter.Fill(dataTable);
                        return dataTable;
                    }
                }
            }
        }

        public async Task UpdateSalesOrderStatusAsync(string salesOrderId, int status)
        {
            string query = "UPDATE SalesOrder SET Status = @Status WHERE Id = @SalesOrderId";
            SqlParameter[] parameters = new SqlParameter[]
            {
                new SqlParameter("@Status", status),
                new SqlParameter("@SalesOrderId", salesOrderId)
            };

            await ExecuteNonQueryAsync(query, parameters);
        }

        public async Task InsertSalesOrderAsync(string salesOrderId, string entityType, string memo)
        {
            string query = "INSERT INTO SalesOrder (Id, EntityType, Memo) VALUES (@SalesOrderId, @EntityType, @Memo)";
            SqlParameter[] parameters = new SqlParameter[]
            {
                new SqlParameter("@SalesOrderId", salesOrderId),
                new SqlParameter("@EntityType", entityType),
                new SqlParameter("@Memo", memo)
            };

            await ExecuteNonQueryAsync(query, parameters);
        }

        public async Task<DataTable> GetSalesOrderByIdAsync(string salesOrderId)
        {
            string query = "SELECT * FROM SalesOrder WHERE Id = @SalesOrderId";
            SqlParameter[] parameters = new SqlParameter[]
            {
                new SqlParameter("@SalesOrderId", salesOrderId)
            };

            return await ExecuteQueryAsync(query, parameters);
        }
    }
}
