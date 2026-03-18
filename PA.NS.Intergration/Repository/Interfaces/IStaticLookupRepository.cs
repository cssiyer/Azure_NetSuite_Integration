namespace PA.NS.Intergration.Repository.Interfaces
{
    /// <summary>  
    /// Provides methods for accessing static lookup data.  
    /// </summary>  
    public interface IStaticLookupRepository
    {
        /// <summary>  
        /// Retrieves the target value for a given lookup identifier and source value.  
        /// </summary>  
        /// <param name="lookupIdentifier">The lookup identifier.</param>  
        /// <param name="sourceValue">The source value to look up.</param>  
        /// <returns>The target value if found; otherwise, null.</returns>  
        Task<string> GetTargetValueAsync(string lookupIdentifier, string sourceValue);
    }
}
