using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using log4net.Appender;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    /// <summary>
    /// 扩展 log4net 的 RollingFileAppender：在原有"按日期/大小滚动"的基础上，
    /// 额外支持"启动时清理超过 N 天的历史日志文件"（OutDateDays），避免日志目录无限增长。
    /// </summary>
    public class IRollingFileAppender : RollingFileAppender
    { 
        /// <summary>
        /// 删除模式
        /// </summary>
        public enum DeleteMode
        {
            /// <summary>
            /// 按最后修改时间判断文件年龄
            /// </summary>
            LastWriteTime = 0,
            /// <summary>
            /// 按创建时间判断文件年龄
            /// </summary>
            CreationTime = 1,
            /// <summary>
            /// 按最后访问时间判断文件年龄
            /// </summary>
            LastAccessTime = 2,
        }
        /// <summary>
        /// 保留的最大文件个数（配合 DeleteLogFilesForOverCount 使用，当前未启用）
        /// </summary>
        public int MaximumFileCount { get; set; }
        /// <summary>
        /// 自动删除N天之前的日志
        /// </summary>
        public int OutDateDays { get; set; } = PineMath.SaveInfo;
        /// <summary>
        /// 选择删除时的匹配条件
        /// </summary>
        public DeleteMode DeleteStyle { get; set; }
        /// <summary>
        /// Appender 生效时回调：先完成基类初始化，再异步清理过期日志文件。
        /// 清理放在后台任务中执行，避免程序启动时被大量文件遍历拖慢。
        /// </summary>
        public override void ActivateOptions()
        {
            base.ActivateOptions();
            DeleteLogFilesForOutDate();
            //DeleteLogFilesForOverCount();

        }
        /// <summary>
        /// 删除当前日志所在目录下的过期文件：遍历目录中的每个文件，按 DeleteStyle 判断是否超过 OutDateDays 天
        /// </summary>
        public void DeleteLogFilesForOutDate()
        {
            Task.Factory.StartNew(() =>
            {
                try
                {
                    string strBasepath = System.IO.Path.GetDirectoryName(File);
                    foreach (string file in Directory.GetFiles(strBasepath))
                    {
                        DeleteLogFiles(file, DeleteStyle);
                    }
                }
                catch(Exception ex)
                {
                   
                }
            });
        }
        /// <summary>
        /// 删除超过指定数量的日志（按 DeleteStyle 排序后保留最新的 N 个）。
        /// 取 MaxSizeRollBackups 与 MaximumFileCount 中的较大值作为保留个数。
        /// 当前未在 ActivateOptions 中调用，如需"按个数"回收可放开注释。
        /// </summary>
        public void DeleteLogFilesForOverCount()
        {
            try
            {
                string strBasepath = System.IO.Path.GetDirectoryName(File);
                int a = MaxSizeRollBackups;
                int b = MaximumFileCount;
                int n = a > b ? a : b;
                DirectoryInfo di = new DirectoryInfo(strBasepath);
                FileInfo[] query = di.GetFiles();
                if (n >= query.Length) return;

                if (DeleteStyle == DeleteMode.CreationTime)
                {
                    var querySort = query.OrderByDescending(o => o.CreationTime).ToArray();
                    for (int i = n; i < querySort.Length; i++)
                    {
                        try
                        {
                            System.IO.File.Delete(querySort[i].FullName);
                        }
                        catch
                        {
                        }
                    }
                }
                else if (DeleteStyle == DeleteMode.LastAccessTime)
                {
                    var querySort = query.OrderByDescending(o => o.LastAccessTime).ToArray();
                    for (int i = n; i < querySort.Length; i++)
                    {
                        try
                        {
                            System.IO.File.Delete(query[i].FullName);
                        }
                        catch
                        {
                        }
                    }
                }
                else if (DeleteStyle == DeleteMode.LastWriteTime)
                {
                    var querySort = query.OrderByDescending(o => o.LastWriteTime).ToArray();
                    for (int i = n; i < querySort.Length; i++)
                    {
                        try
                        {
                            System.IO.File.Delete(querySort[i].FullName);
                        }
                        catch
                        {
                        }
                    }
                }

            }
            catch (Exception ex)
            {
               
            }
        }
        /// <summary>
        /// 根据时间条件删除文件
        /// </summary>
        /// <param name="file">文件完整路径</param>
        /// <param name="mode">按哪种时间属性判断文件年龄</param>
        private void DeleteLogFiles(string file, DeleteMode mode = DeleteMode.CreationTime)
        {
            try
            {
                int odd = OutDateDays;
                if (string.IsNullOrWhiteSpace(file)) return;
                if (System.IO.File.Exists(file) == false) return;
                System.IO.FileInfo fi = new FileInfo(file);
                if (mode == DeleteMode.CreationTime && fi.CreationTime < DateTime.Now.AddDays(-odd))
                {
                    System.IO.File.Delete(file);
                }
                else if (mode == DeleteMode.LastWriteTime && fi.LastWriteTime < DateTime.Now.AddDays(-odd))
                {
                    System.IO.File.Delete(file);
                }
                else if (mode == DeleteMode.LastAccessTime && fi.LastAccessTime < DateTime.Now.AddDays(-odd))
                {
                    System.IO.File.Delete(file);
                }
            }
            catch (Exception ex)
            {
             
            }
        }
    }
}