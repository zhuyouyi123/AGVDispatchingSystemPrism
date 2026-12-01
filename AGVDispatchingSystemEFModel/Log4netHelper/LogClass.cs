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
    /// <summary>
    /// log4net 的轻量封装：一个实例对应一个日志文件（logname 即文件夹/文件名）。
    /// 对外只暴露 Push 系列方法：消息先入内存队列，再由后台线程异步写盘，
    /// 这样业务线程不会被磁盘 IO 阻塞；同时可按 number 参数在内存中保留最近若干条，供界面实时显示。
    /// </summary>
    public class LogClass
    {
        /// <summary>
        /// 所有已创建的日志实例（便于程序退出时统一处理或界面列出日志分类）
        /// </summary>
        public static List<LogClass> logClasses = new List<LogClass>();
        /// <summary>
        /// 日志集合：待写入磁盘的消息队列（后台线程消费后逐条移除）
        /// </summary>
        private List<string> Logs { get; set; }
        /// <summary>
        /// 保留日志：内存中保留的最近若干条日志（LogNumber 为 0 时不使用），用于界面展示
        /// </summary>
        public List<string> ReserveLogs { get; set; } 
        /// <summary>
        /// 日志数量：内存中最多保留的条数，0 表示不保留
        /// </summary>
        private int LogNumber { get; set; }
        /// <summary>
        /// 底层 log4net 记录器（由 CustomRollingFileLogger 按名字创建，按日期滚动文件）
        /// </summary>
        private ILog iLog { get; set; }
      
        /// <summary>
        /// 创建/获取一个日志分类
        /// </summary>
        /// <param name="logname">日志名，同时作为日志目录名</param>
        /// <param name="number">内存中保留的最近日志条数，0 表示只在磁盘留档</param>
        public LogClass(string logname,int number= 0)
        {
            Logs = new List<string>();
            ReserveLogs = new List<string>();
            LogNumber = number;
            iLog = CustomRollingFileLogger.GetCustomLogger(logname);
            logClasses.Add(this);
        }

      
        /// <summary>
        /// 写一条日志：自动加上时间前缀（yyyy-MM-dd HH:mm:ss）后入队，由后台线程异步落盘，不阻塞调用方。
        /// 多次调用会并发启动多个写盘任务，故内部用固定的 lock 字符串做互斥，保证同一时刻只有一个线程在写文件。
        /// </summary>
        /// <param name="msg">日志正文</param>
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
        /// <summary>
        /// 记录一个异常：把异常类型、消息、堆栈格式化成多行文本后走普通日志流程
        /// </summary>
        /// <param name="ex">要记录的异常</param>
        public void PushEx(Exception ex)
        {
            string errorMsg = BeautyErrorMsg(ex);
            Push(errorMsg);
        }
        /// <summary>
        /// 把异常整理成"异常类型/异常信息/堆栈调用"三段式文本，便于日志检索
        /// </summary>
        /// <param name="ex">异常对象</param>
        /// <returns>格式化后的异常文本</returns>
        private string BeautyErrorMsg(Exception ex)
        {
            string errorMsg = $"{StringProcess.NowTime}：【异常类型】:{ex.GetType().Name}\r\n【异常信息】:{ex.Message}\r\n【堆栈调用】:{ex.StackTrace}";
            return errorMsg;
        }
    }
}
