using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    /// <summary>
    /// 用于承载"自定义日志参数"的 Appender：本身不输出任何日志（Append 为空实现），
    /// 只充当配置容器——外部可把文件路径、滚动个数、文件名格式、日志格式、级别等参数放进
    /// CustomRollingFileLogger.appenderContainer，创建 logger 时优先读取这里的值。
    /// </summary>
    public class ReadParamAppender : log4net.Appender.AppenderSkeleton
    {
        /// <summary>
        /// 日志文件路径（为空时使用默认的 Log\{loggerName}\）
        /// </summary>
        private string _file;
        public string File
        {
            get { return this._file; }
            set { _file = value; }
        }

        /// <summary>
        /// 保留的滚动备份文件个数
        /// </summary>
        private int _maxSizeRollBackups;
        public int MaxSizeRollBackups
        {
            get { return this._maxSizeRollBackups; }
            set { _maxSizeRollBackups = value; }
        }

        /// <summary>
        /// 是否追加写入（false 则每次启动覆盖原文件）
        /// </summary>
        private bool _appendToFile = true;
        public bool AppendToFile
        {
            get { return this._appendToFile; }
            set { _appendToFile = value; }
        }

        /// <summary>
        /// 单个日志文件的大小上限，如 "10240KB"
        /// </summary>
        private string _maximumFileSize;
        public string MaximumFileSize
        {
            get { return this._maximumFileSize; }
            set { _maximumFileSize = value; }
        }

        /// <summary>
        /// 单条日志的输出格式（log4net PatternLayout 语法）
        /// </summary>
        private string _layoutPattern;
        public string LayoutPattern
        {
            get { return this._layoutPattern; }
            set { _layoutPattern = value; }
        }

        /// <summary>
        /// 滚动文件名中的日期格式，如 yyyyMMdd".txt"
        /// </summary>
        private string _datePattern;
        public string DatePattern
        {
            get { return this._datePattern; }
            set { _datePattern = value; }
        }

        /// <summary>
        /// 记录器级别名，如 debug / info
        /// </summary>
        private string _level;
        public string Level
        {
            get { return this._level; }
            set { _level = value; }
        }

        /// <summary>
        /// 空实现：本类只做参数载体，不负责输出日志
        /// </summary>
        /// <param name="loggingEvent">log4net 日志事件</param>
        protected override void Append(log4net.Core.LoggingEvent loggingEvent)
        {
        }

    }
}

