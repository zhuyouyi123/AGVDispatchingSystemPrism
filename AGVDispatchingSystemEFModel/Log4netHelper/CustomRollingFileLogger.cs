using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Collections.Concurrent;
using System.Configuration;
using log4net;
using log4net.Appender;
using log4net.Core;
using log4net.Layout;
using log4net.Repository;
using log4net.Repository.Hierarchy;

namespace AGVDispatchingSystemEFModel
{
    /// <summary>
    /// log4net 记录器工厂：不依赖 config 文件，全部用代码动态构建 Appender。
    /// 按 loggerName 缓存 ILog（并发字典），同名 logger 全项目共用一个文件句柄；
    /// 滚动策略为"按日期滚动"——文件名形如 yyyyMMdd.txt，目录为 Log\{loggerName}\。
    /// </summary>
    public static class CustomRollingFileLogger
    {
        /// <summary>
        /// 已创建的记录器缓存（key 为日志名），保证同名日志不会重复创建 Appender
        /// </summary>
        private static readonly ConcurrentDictionary<string, ILog> loggerContainer = new ConcurrentDictionary<string, ILog>();
        /// <summary>
        /// 外部可定制的 Appender 参数缓存（key 为日志名），存在时优先使用其中的配置
        /// </summary>
        private static readonly Dictionary<string, ReadParamAppender> appenderContainer = new Dictionary<string, ReadParamAppender>();
        //默认配置
        // 日志保留天数，与 PineMath.SaveInfo 保持一致（默认 30 天），由 IRollingFileAppender 按此值删除过期文件
        private static int MAX_SIZE_ROLL_BACKUPS = PineMath.SaveInfo;
        // 单条日志的格式：时间/级别/线程ID/内容，每项一行，便于人工排查
        private const string LAYOUT_PATTERN = "【时间】:%d%n【日志级别】:%p%n【线程ID】:%thread%n【日志内容】:%m%n%n";
        // 文件按天滚动：每天一个 yyyyMMdd.txt（带引号的 .txt 是 log4net 的转义写法）
        private const string DATE_PATTERN = "yyyyMMdd\".txt\"";
        // 单个文件最大 10MB，超过后 log4net 会自动滚动出新的备份文件
        private const string MAXIMUM_FILE_SIZE = "10240KB";
        // 记录所有级别（Level.All 由下面的 logger.Level 设置，此处保留默认级别名）
        private const string LEVEL = "debug";

        /// <summary>
        /// 获取（不存在则创建）指定名称的记录器
        /// </summary>
        /// <param name="loggerName">日志名，同时决定日志文件所在目录 Log\{loggerName}\</param>
        /// <param name="category">日志分类名，当前未使用</param>
        /// <param name="additivity">是否同时向父记录器（Root）冒泡输出，默认 false 避免重复写</param>
        /// <returns>可直接调用的 log4net ILog 实例</returns>
        public static ILog GetCustomLogger(string loggerName, string category = null, bool additivity = false)
        {
            return loggerContainer.GetOrAdd(loggerName, delegate (string name)
            {
                RollingFileAppender newAppender = null;
                ReadParamAppender appender = null;
                if (appenderContainer.ContainsKey(loggerName))
                {
                    appender = appenderContainer[loggerName];
                    newAppender = GetNewFileApender(loggerName, string.IsNullOrEmpty(appender.File) ? GetFile(loggerName) : appender.File, appender.MaxSizeRollBackups,
                        appender.AppendToFile, true, appender.MaximumFileSize, RollingFileAppender.RollingMode.Composite, appender.DatePattern, appender.LayoutPattern);
                }
                else
                {
                    newAppender = GetNewFileApender(loggerName, GetFile(loggerName), MAX_SIZE_ROLL_BACKUPS, true, false, MAXIMUM_FILE_SIZE, RollingFileAppender.RollingMode.Date,
                        DATE_PATTERN, LAYOUT_PATTERN);
                }
                log4net.Repository.Hierarchy.Hierarchy repository = (log4net.Repository.Hierarchy.Hierarchy)LogManager.GetRepository();
                Logger logger = repository.LoggerFactory.CreateLogger(repository, loggerName);
                logger.Hierarchy = repository;
                logger.Parent = repository.Root;
                logger.Level = Level.All;
                logger.Additivity = additivity;
                logger.AddAppender(newAppender);
                logger.Repository.Configured = true;
                return new LogImpl(logger);
            });
        }

        /// <summary>
        /// 日志文件路径：Log\{loggerName}\（log4net 在其下按日期生成 yyyyMMdd.txt）
        /// </summary>
        /// <param name="loggerName">日志名</param>
        /// <returns>相对路径</returns>
        private static string GetFile(string loggerName)
        {
            return string.Format(@"Log\{0}\", loggerName);
        }

        /// <summary>
        /// 构造一个按日期滚动的文件 Appender
        /// </summary>
        /// <param name="appenderName">Appender 名称（用日志名）</param>
        /// <param name="file">日志文件路径</param>
        /// <param name="maxSizeRollBackups">保留的备份个数</param>
        /// <param name="appendToFile">是否追加写入（false 会覆盖）</param>
        /// <param name="staticLogFileName">是否固定文件名（false 表示文件名随日期变化）</param>
        /// <param name="maximumFileSize">单文件大小上限，如 10240KB</param>
        /// <param name="rollingMode">滚动方式：Date 按日期 / Composite 按日期+大小</param>
        /// <param name="datePattern">文件名中的日期格式</param>
        /// <param name="layoutPattern">单条日志的输出格式</param>
        /// <returns>已激活的 Appender</returns>
        private static RollingFileAppender GetNewFileApender(string appenderName, string file, int maxSizeRollBackups, bool appendToFile = true, bool staticLogFileName = false, string maximumFileSize = "5MB", RollingFileAppender.RollingMode rollingMode = RollingFileAppender.RollingMode.Date, string datePattern = "yyyyMMdd\".txt\"", string layoutPattern = "%d [%t] %-5p %c  - %m%n")
        {
            RollingFileAppender appender = new IRollingFileAppender
            {
                LockingModel = new FileAppender.MinimalLock(),
                Name = appenderName,
                OutDateDays=PineMath.SaveInfo,
                File = file,
                AppendToFile = appendToFile,
                MaxSizeRollBackups = maxSizeRollBackups,
                MaximumFileSize = maximumFileSize,
                StaticLogFileName = staticLogFileName,
                RollingStyle = rollingMode,
                DatePattern = datePattern,
                CountDirection = -1
            };
            PatternLayout layout = new PatternLayout(layoutPattern);
            appender.Layout = layout;
            layout.ActivateOptions();
            appender.ActivateOptions();
            return appender;
        }
    }
}
