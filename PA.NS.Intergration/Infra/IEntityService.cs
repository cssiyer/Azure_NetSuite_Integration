using PA.NS.Intergration.Repository.Parameters;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PA.NS.Intergration.Infra
{
    public interface IEntityService
    {
        Task<MessageStatus> ProcessMessageAsync(string messageBody);
    }
}
