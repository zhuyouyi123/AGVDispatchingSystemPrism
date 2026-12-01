using log4net;
using log4net.Core;
using log4net.Layout;
using log4net.Layout.Pattern;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Xml;

namespace AGVDispatchingSystemEFModel
{
    public class LogClass
    {
        public static List<LogClass> logClasses = new List<LogClass>();
        /// <summary>
        /// 日志集合
        /// </summary>
        private List<string> Logs { get; set; }
        /// <summary>
        /// 保留日志
        /// </summary>
        public List<string> ReserveLogs { get; set; } 
        /// <summary>
        /// 日志数量
        /// </summary>
        private int LogNumber { get; set; }
        private ILog iLog { get; set; }
      
        public LogClass(string logname,int number= 0)
        {
            Logs = new List<string>();
            ReserveLogs = new List<string>();
            LogNumber = number;
            iLog = CustomRollingFileLogger.GetCustomLogger(logname);
            logClasses.Add(this);
        }

      
        public void Push(string msg)
        {
            msg = StringProcess.NowTime3 + "：" + msg;
            if (LogNumber != 0)
            {
                ReserveLogs.Add(msg);
            }
            Logs.Add(msg);
            Task.Factory.StartNew(() =>
            {
                lock ("PushLock")
                {
                    try
                    {
                        if (LogNumber != 0)
                        {
                            while (ReserveLogs.Count > LogNumber)
                            {
                                ReserveLogs.RemoveAt(0);
                            }
                        }
                        while (Logs.Count > 0)
                        {
                            iLog.Debug(msg);
                            Logs.RemoveAt(0);
                        }
                    }
                    catch (Exception)
                    {

                    }
                }
            });
        }
        public void PushEx(Exception ex)
        {
            string errorMsg = BeautyErrorMsg(ex);
            Push(errorMsg);
        }
        /// <summary>
        /// Exception
        /// </summary>
        /// <param name="ex"></param>
        /// <returns></returns>
        private string BeautyErrorMsg(Exception ex)
        {
            string errorMsg = $"{StringProcess.NowTime}：【异常类型】:{ex.GetType().Name}\r\n【异常信息】:{ex.Message}\r\n【堆栈调用】:{ex.StackTrace}";
            return errorMsg;
        }
    }
}
