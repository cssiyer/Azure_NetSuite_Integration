using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PA.NS.Intergration.Repository.Interfaces
{
    /// <summary>  
    /// Provides methods for performing database operations related to entity persistence.  
    /// </summary>  
    public interface IEntityPersistenceRepository
    {
        /// <summary>  
        /// Retrieves the name of the table associated with a given entity type ID.  
        /// </summary>  
        /// <param name="entityTypeId">The entity type ID.</param>  
        /// <returns>The name of the table.</returns>  
        Task<string> GetEntityTableNameAsync(int entityTypeId);

        /// <summary>  
        /// Inserts a new record into the specified table and returns the newly created record ID.  
        /// </summary>  
        /// <param name="tableName">The name of the table to insert into.</param>  
        /// <param name="recordData">A dictionary containing column names and their respective values.</param>  
        /// <returns>The ID of the newly created record.</returns>  
        Task<int> InsertRecordAsync(string tableName, Dictionary<string, string> recordData);

        Task<int> InsertOrUpdateRecordAsync(string tableName, Dictionary<string, string> recordData, string primaryKeyColumn);
    }
}
