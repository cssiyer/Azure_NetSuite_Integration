using Microsoft.Data.SqlClient;
using PA.NS.Intergration.Models;
using PA.NS.Intergration.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PA.NS.Intergration.Repository
{

    public class ProcessMessageRepository: IProcessMessageRepository
    {
        private readonly string _connectionString;

        public ProcessMessageRepository(string connectionString)
        {
            _connectionString = connectionString;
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


        public async Task<EntityType> GetEntityTypeAsync(int entityTypeId)
        {
            string query = "SELECT * FROM EntityType WHERE EntityTypeID = @EntityTypeID";
            SqlParameter[] parameters = new SqlParameter[]
            {
            new SqlParameter("@EntityTypeID", entityTypeId)
            };

            DataTable dataTable = await ExecuteQueryAsync(query, parameters);
            if (dataTable.Rows.Count == 0)
            {
                return null;
            }

            DataRow row = dataTable.Rows[0];
            return new EntityType
            {
                EntityTypeID = Convert.ToInt32(row["EntityTypeID"]),
                NetSuiteURL = row["NetSuiteURL"].ToString(),
                DBTableName = row["DBTableName"].ToString(),
                DBTableKey = row["DBTableKey"].ToString(),
                Name = ""
            };
        }

        public async Task<DataRow> GetRecordAsync(string tableName, string externalId,string dbTableKey)
        {
            string query = $"SELECT * FROM {tableName} WHERE {dbTableKey} = @ExternalID";
            SqlParameter[] parameters = new SqlParameter[]
            {
            new SqlParameter("@ExternalID", externalId)
            };

            DataTable dataTable = await ExecuteQueryAsync(query, parameters);
            if (dataTable.Rows.Count == 0)
            {
                return null;
            }

            return dataTable.Rows[0];
        }

        public async Task UpdateRecordAsync(string tableName,string tableKey, string externalId, int status, int retryCount)
        {
            string query = $"UPDATE {tableName} SET Status = @Status, RetryCount = @RetryCount WHERE {tableKey} = @ExternalID";
            SqlParameter[] parameters = new SqlParameter[]
            {
            new SqlParameter("@Status", status),
            new SqlParameter("@RetryCount", retryCount),
            new SqlParameter("@ExternalID", externalId)
            };

            await ExecuteNonQueryAsync(query, parameters);
        }
    }
}