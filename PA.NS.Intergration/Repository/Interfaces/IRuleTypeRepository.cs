namespace PA.NS.Intergration.Repository.Interfaces
{
    /// <summary>  
    /// Provides methods for accessing rule type data.  
    /// </summary>  
    public interface IRuleTypeRepository
    {
        /// <summary>  
        /// Retrieves the RuleTypeID for a given RuleName.  
        /// </summary>  
        /// <param name="ruleName">The name of the rule.</param>  
        /// <returns>The RuleTypeID if found; otherwise, null.</returns>  
        Task<int?> GetRuleTypeIdByNameAsync(string ruleName);
    }
}
