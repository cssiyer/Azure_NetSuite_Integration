using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PA.NS.Intergration.Service
{
    public interface IPurchaseOrderService
    {
        Task ProcessMessageAsync(string messageBody);
    }
}
