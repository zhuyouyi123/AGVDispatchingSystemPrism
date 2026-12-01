using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    public class TaskLogClass
    {
        /// <summary>
        /// 任务号
        /// </summary>
        public string taskid { get; set; }
        /// <summary>
        /// 任务状态
        /// </summary>
        public int taskstate { get; set; }
    }

    /// <summary>
    /// AGV-申请进入
    /// </summary>
    public class ApplyEnterClass
    {
        public string taskid { get; set; }
        public int taskstate { get; set; }
        public string reqtime { get; set; }
    }

    /// <summary>
    /// AGV-取放货完成
    /// </summary>
    public class TaskCompleteClass
    {
        public string taskid { get; set; }
        public int taskstate { get; set; }
        public string reqtime { get; set; }
    }

}
