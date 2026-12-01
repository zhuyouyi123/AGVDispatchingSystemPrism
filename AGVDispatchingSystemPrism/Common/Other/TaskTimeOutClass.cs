using AGVDispatchingSystemEFModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Common
{
    /// <summary>
    /// 任务超时判定结果：把某个任务、它允许的超时秒数以及是否已超时的判定结果打包在一起，
    /// 供调度线程在处理任务时做超时检查与告警。
    /// </summary>
    public class TaskTimeOutClass
    {
        /// <summary>被检查的任务实体</summary>
        public TaskInfo taskInfo {  get; set; }
        /// <summary>允许的超时时长（秒），与任务执行/创建时间比较</summary>
        public int tasktimeout { get; set; }
        /// <summary>判定结果：true 表示已超时</summary>
        public bool istimeout { get; set; }
    }

    /// <summary>
    /// 任务动作描述：描述一个可执行动作的名称、类型编码与中文说明，
    /// 用于界面展示或动作配置下拉。
    /// </summary>
    public class TaskActionClass
    {
        /// <summary>动作名称</summary>
        public string actionname {  get; set; }
        /// <summary>动作类型编码</summary>
        public int actiontype { get; set; }
        /// <summary>动作中文描述</summary>
        public string actiondes { get; set; }
    }


    /// <summary>
    /// 任务历史记录：一条已完成/已结束任务的各关键信息快照，
    /// 用于任务历史列表展示与导出。
    /// </summary>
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
