using log4net;
using log4net.Core;
using log4net.Layout;
using log4net.Layout.Pattern;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using System.Web.UI.WebControls;
using System.Windows;
using System.Xml;

namespace AGVDispatchingSystemEFModel
{
    public class LogClass
    {
        public static List<LogClass> logClasses = new List<LogClass>();
        private string LogName { get; set; }
        /// <summary>
        /// 日志集合
        /// </summary>
        public List<string> Logs { get; set; }

        /// <summary>
        /// 日志数量
        /// </summary>
        private int LogNumber { get; set; }
        private ILog iLog { get; set; }
      
        public LogClass(string logname,int number= 0)
        {
            LogName=logname;
            Logs = new List<string>();
            LogNumber = number;
            iLog = CustomRollingFileLogger.GetCustomLogger(LogName);
            logClasses.Add(this);
        }

        public void Push(string msg)
        {
            Task.Factory.StartNew(() =>
            {
                lock (LogName)
                {
                    try
                    {
                        if (LogNumber != 0)
                        {
                            Logs.Add(msg);
                            while (Logs.Count > LogNumber)
                            {
                                Logs.RemoveAt(0);
                            }
                        }
                        iLog.Debug(msg);
                    }
                    catch (Exception ex)
                    {
                        iLog.Debug($"{ex.Message}");
                    }
                }
            });
        }
        /// <summary>
        /// 日志缓存不记录
        /// </summary>
        /// <param name="msg"></param>
        public void PushRecord(string msg)
        {
            Task.Factory.StartNew(() =>
            {
                lock (LogName)
                {
                    try
                    {
                        msg = $"{StringProcess.NowTime}-{msg}";
                        if (LogNumber != 0)
                        {
                            Logs.Add(msg);
                            while (Logs.Count > LogNumber)
                            {
                                Logs.RemoveAt(0);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        iLog.Debug($"{ex.Message}");
                    }
                }
            });
        }
    }
}
