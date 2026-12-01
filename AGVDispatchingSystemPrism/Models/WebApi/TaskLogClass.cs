using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    /// <summary>
    /// 任务日志上报模型：调度系统调用 WMS 上行接口（InterfaceEnum.TaskLogUpload）时提交的任务状态变更记录。
    /// 经 GlobalValues.TaskLogUpload(url, taskLogClass, ref message) 序列化为 JSON 后 POST 给对方。
    /// </summary>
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
    /// <para>
    /// 对应 InterfaceEnum 的“申请进入”上行接口：AGV 到达需要互锁的区域（如输送线、电梯口）前，
    /// 先向 WMS/上位系统申请进入许可，等对方确认后才继续行驶。
    /// </para>
    /// </summary>
    public class ApplyEnterClass
    {
        /// <summary>
        /// 任务号
        /// </summary>
        public string taskid { get; set; }
        /// <summary>
        /// 任务状态
        /// </summary>
        public int taskstate { get; set; }
        /// <summary>
        /// 请求时间
        /// </summary>
        public string reqtime { get; set; }
    }

    /// <summary>
    /// AGV-取放货完成
    /// <para>
    /// 既用于上行通知（AGV 完成取货/放货后告知 WMS），也作为 WMS 回调 /DeviceGetPutFinish 的请求体，
    /// 表示某个任务节点已执行完毕。
    /// </para>
    /// </summary>
    public class TaskCompleteClass
    {
        /// <summary>
        /// 任务号
        /// </summary>
        public string taskid { get; set; }
        /// <summary>
        /// 任务状态
        /// </summary>
        public int taskstate { get; set; }
        /// <summary>
        /// 请求时间
        /// </summary>
        public string reqtime { get; set; }
    }

}
