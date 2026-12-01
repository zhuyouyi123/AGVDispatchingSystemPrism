using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    /// <summary>
    /// 主流程模型：系统启动时的总装入口，负责拉起任务处理与 PLC 通讯两大部分。
    /// 由 MainViewModel 构造时所创建，生命周期与主窗口一致。
    /// </summary>
    public class MainModel
    {
        /// <summary>
        /// 和设备建立连接,PLC
        /// </summary>
        public PLCServerModel PLCServerModel { get; set; }

        /// <summary>
        /// 构造即启动：在系统处于运行状态（GlobalValues.isClosing 为 true，该标志语义是“运行中”，
        /// 置 false 表示已请求退出）时，初始化任务处理模型（任务分配、状态推进），
        /// 再初始化 PLC 服务模型（读取 HardwarePLCInfo 并为每台 PLC 建立协议实例与后续的惰性连接）。
        /// </summary>
        public MainModel()
        {
            if (GlobalValues.isClosing)
            {
                GlobalValues.GetTaskProcessModel();//任务处理                
                PLCServerModel = new PLCServerModel();//读取点位信息
            }
        }
    }
}
