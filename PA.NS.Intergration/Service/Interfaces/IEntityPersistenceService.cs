using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PA.NS.Intergration.Service.Interfaces
{
    /// <summary>  
    /// Provides methods for coordinating entity persistence operations.  
    /// </summary>  
    public interface IEntityPersistenceService
    {
        /// <summary>  
        /// Inserts a new record for a given entity type and returns the newly created record ID.  
        /// </summary>  
        /// <param name="entityTypeId">The entity type ID.</param>  
        /// <param name="recordData">A dictionary containing column names and their respective values.</param>  
        /// <returns>The ID of the newly created record.</returns>  
        Task<int> InsertRecordAsync(int entityTypeId, Dictionary<string, string> recordData);

        Task<int> InsertOrUpdateRecordAsync(int entityTypeId, Dictionary<string, string> recordData);
    }
}
