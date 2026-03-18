using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PA.NS.Intergration.Service
{
    public interface ISalesOrderService
    {
        Task ProcessMessageAsync(string messageBody);
    }
}
