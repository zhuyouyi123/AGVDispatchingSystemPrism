using AGVDispatchingSystemEFModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Common
{
    public class TaskTimeOutClass
    {
        public TaskInfo taskInfo {  get; set; }
        public int tasktimeout { get; set; }
        public bool istimeout { get; set; }
    }

    public class TaskActionClass
    {
        public string actionname {  get; set; }
        public int actiontype { get; set; }
        public string actiondes { get; set; }
    }


    public class TaskHisClass
    {
        /// <summary>
        /// 任务号
        /// </summary>
        public string taskid { get; set; }
        /// <summary>
        /// 取料设备
        /// </summary>
        public string devidget { get; set; }
        /// <summary>
        /// 取放点
        /// </summary>
        public string devidgetput { get; set; }
        /// <summary>
        /// 放料设备
        /// </summary>
        public string devidput { get; set; }
        /// <summary>
        /// 执行agv编号
        /// </summary>
        public string agvdevid { get; set; }
        /// <summary>
        /// 设备编号
        /// </summary>
        public string devid { get; set; }
        /// <summary>
        /// 条码
        /// </summary>
        public string code { get; set; }
        /// <summary>
        /// 创建时间
        /// </summary>
        public string createtime { get; set; }
        /// <summary>
        /// 执行时间
        /// </summary>
        public string implementtime { get; set; }
        /// <summary>
        /// 完成时间
        /// </summary>
        public string completetime { get; set; }
        /// <summary>
        /// 结束时间
        /// </summary>
        public string finishtime { get; set; }
        /// <summary>
        /// 任务时长
        /// </summary>
        public string time { get; set; }
    }
}
