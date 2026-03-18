using PA.NS.Intergration.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PA.NS.Intergration.Repository.Interfaces
{
    public interface IDynamicLookupRepository
    {
        Task<DynamicLookup?> GetDynamicLookupByIdAsync(int dynamicLookupId);

        Task<string?> GetTargetColumnValueAsync(string entityTable, string sourceColumn, string targetColumn, string sourceValue);

        Task<DynamicLookup?> GetDynamicLookupByIdentifier(string identitfier);
    }
}
