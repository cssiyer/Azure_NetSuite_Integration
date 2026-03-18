using PA.NS.Intergration.Repository.Parameters;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PA.NS.Intergration.Infra.Interfaces
{
    public interface IMessageSender
    {
        Task SendMessageAsync(string topicName, string messageBody);
    }
}
