using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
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

    public class NetsuiteJSONRepository : BaseRepository, INetsuiteJSONRepository
    {
        private readonly ILogger<NetsuiteJSONRepository> _logger;

        public NetsuiteJSONRepository(string connectionString, ILogger<NetsuiteJSONRepository> logger)
            : base(connectionString)
        {
            _logger = logger;
        }

        public async Task InsertRecordAsync(NetsuiteJsonRecord record)
        {
            string query = @"INSERT INTO NetsuiteJSON (Payload, EntityType, EntityID, IsActive, ExceptionDetails)  
                         VALUES (@Payload, @EntityType, @EntityID, 1, @ExceptionDetails)";
            SqlParameter[] parameters = new SqlParameter[]
            {
            new SqlParameter("@Payload", record.Payload),
            new SqlParameter("@EntityType", record.EntityType),
            new SqlParameter("@EntityID", record.EntityID),
            new SqlParameter("@ExceptionDetails", record.ExceptionDetails)
            };

            await ExecuteNonQueryAsync(query, parameters);
        }

        public async Task UpdateRecordAsync(NetsuiteJsonRecord record)
        {
            string query = @"UPDATE NetsuiteJSON  
                         SET Payload = @Payload, EntityType = @EntityType, EntityID = @EntityID, IsActive = @IsActive, ExceptionDetails = @ExceptionDetails  
                         WHERE ID = @ID";
            SqlParameter[] parameters = new SqlParameter[]
            {
            new SqlParameter("@ID", record.ID),
            new SqlParameter("@Payload", record.Payload),
            new SqlParameter("@EntityType", record.EntityType),
            new SqlParameter("@EntityID", record.EntityID),
            new SqlParameter("@IsActive", record.IsActive),
            new SqlParameter("@ExceptionDetails", record.ExceptionDetails)
            };

            await ExecuteNonQueryAsync(query, parameters);
        }

        public async Task DeleteRecordAsync(int id)
        {
            string query = "DELETE FROM NetsuiteJSON WHERE ID = @ID";
            SqlParameter[] parameters = new SqlParameter[]
            {
            new SqlParameter("@ID", id)
            };

            await ExecuteNonQueryAsync(query, parameters);
        }
        public async Task<NetsuiteJsonRecord> GetRecordAsync(int id)
        {
            string query = "SELECT * FROM NetsuiteJSON WHERE ID = @ID";
            SqlParameter[] parameters = new SqlParameter[]
            {
            new SqlParameter("@ID", id)
            };

            DataTable dataTable = await ExecuteQueryAsync(query, parameters);
            if (dataTable.Rows.Count == 0)
            {
                return null;
            }

            DataRow row = dataTable.Rows[0];
            return new NetsuiteJsonRecord
            {
                ID = (int)row["ID"],
                Payload = row["Payload"].ToString(),
                EntityType = row["EntityType"].ToString(),
                EntityID = row["EntityID"].ToString(),
                IsActive = (bool)row["IsActive"],
                ExceptionDetails = row["ExceptionDetails"].ToString()
            };
        }

        public async Task<List<NetsuiteJsonRecord>> GetAllRecordsAsync()
        {
            string query = "SELECT * FROM NetsuiteJSON where IsActive =1";

            DataTable dataTable = await ExecuteQueryAsync(query, null);
            List<NetsuiteJsonRecord> records = new List<NetsuiteJsonRecord>();

            foreach (DataRow row in dataTable.Rows)
            {
                records.Add(new NetsuiteJsonRecord
                {
                    ID = (int)row["ID"],
                    Payload = row["Payload"].ToString(),
                    EntityType = row["EntityType"].ToString(),
                    EntityID = row["EntityID"].ToString(),
                    IsActive = (bool)row["IsActive"],
                    ExceptionDetails = row["ExceptionDetails"].ToString()
                });
            }

            return records;
        }

        public async Task UpsertRecordAsync(NetsuiteJsonRecord record)
        {
            // Check for an active record with the given EntityType and EntityID  
            string query = "SELECT * FROM NetsuiteJSON WHERE EntityType = @EntityType AND EntityID = @EntityID AND IsActive =1";
            SqlParameter[] parameters = new SqlParameter[]
            {
        new SqlParameter("@EntityType", record.EntityType),
        new SqlParameter("@EntityID", record.EntityID)
            };

            DataTable dataTable = await ExecuteQueryAsync(query, parameters);

            if (dataTable.Rows.Count > 0)
            {
                // Active record exists, check the Payload  
                DataRow existingRow = dataTable.Rows[0];
                int existingId = (int)existingRow["ID"];
                string existingPayload = existingRow["Payload"].ToString();
                if(record.IsSuccess)
                {
                    await SetRecordActiveStatusAsync(existingId, false);
                    return;
                }
                if (existingPayload == record.Payload)
                {
                    // Payload is the same, update the existing record  
                    record.ID = existingId; // Set the ID for the update
                    record.IsActive = true;
                    await UpdateRecordAsync(record);
                }
                else
                {
                    // Payload is different, deactivate the existing record  
                    await SetRecordActiveStatusAsync(existingId, false);

                    // Insert the new record with the updated payload  
                    await InsertRecordAsync(record);
                }
            }
            else if(!record.IsSuccess)
            {
                // No active record found, insert the new record  
                await InsertRecordAsync(record);
            }
        }
    

        public async Task SetRecordActiveStatusAsync(int id, bool isActive)
        {
            string query = @"UPDATE NetsuiteJSON   
                     SET IsActive = @IsActive   
                     WHERE ID = @ID";
            SqlParameter[] parameters = new SqlParameter[]
            {
        new SqlParameter("@ID", id),
        new SqlParameter("@IsActive", isActive)
            };

            await ExecuteNonQueryAsync(query, parameters);
        }

    }


}