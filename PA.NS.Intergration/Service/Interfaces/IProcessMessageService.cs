using PA.NS.Intergration.Models;

namespace PA.NS.Intergration.Service.Interfaces
{
    public interface IProcessMessageService
    {
        Task<ProcessResult> ProcessMessageAsync(string messageBody, string guid, bool isManualRetry = false);

        Task<(int?, int?)?> GetStatusForRecord(ProcessResult processResult);
    }
}