using log4net;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PA.EDI.Log
{
    public class LogHelper
    {
        public static ILog Logger = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod()?.DeclaringType);

        public static void Info(string message, LogType logType, string guid, string playLoad)
        {
            var logWithCustomField = getLogWithCustomField(message, logType, guid, playLoad);
            Logger.Info(logWithCustomField);
        }

        public static void Info(string message, LogType logType, string guid)
        {
            Info(message, logType, guid, null);
        }

        public static void Error(string message, LogType logType, string guid, string payLoad, Exception exception)
        {
            var logWithCustomField = getLogWithCustomField(message, logType, guid, payLoad);
            Logger.Error(logWithCustomField, exception);
        }

        public static void Error(string message, LogType logType, string guid, Exception exception)
        {
            Error(message, logType, guid, null, exception);
        }

        private static ActionLoggerInfo getLogWithCustomField(string message, LogType logType, string guid, string payLoad)
        {
            var logWithCustomField = new ActionLoggerInfo();
            logWithCustomField.Type = logType.ToString();
            logWithCustomField.GUID = guid;
            logWithCustomField.Payload = payLoad;
            logWithCustomField.Message = message;
            return logWithCustomField;
        }
    }
    public enum LogType 
    {
        Request = 0,
        Response = 1,
        Exception = 2,
        Activity = 3,
        Orchestrator =4,
    }
}
