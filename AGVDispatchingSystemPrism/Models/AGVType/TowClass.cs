using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    /// <summary>
    /// 牵引式AGV（对应 AGVTypeEnum.TowAGV = 3）。
    /// 专有能力：通过牵引销/挂钩做"挂接取货"与"脱钩放货"，没有高度概念，
    /// 因此 ForkLift 只按 isLift 分派到挂接或脱钩，忽略 height 参数。
    /// 典型场景：拖挂料车在仓库与产线之间长距离牵引运输。
    /// </summary>
    public class TowClass : AGVSuperClass
    {
        /// <summary>
        /// 构造函数：绑定牵引 AGV 的模型实例
        /// </summary>
        /// <param name="aGVModel">AGV 运行模型</param>
        public TowClass(AGVModel aGVModel) : base(aGVModel)
        {
        }

        /// <summary>
        /// 放料（脱钩）：触发 Drag_Uinstall（牵引销脱开），随后轮询到位信号直到超时。
        /// </summary>
        /// <returns>true=脱钩后到位；false=超时</returns>
        private bool Discharging()
        {
            AGVModel.AGVStateServer.Drag_Uinstall = AGVTriggerEnum.Action;//放料
            startime = DateTime.Now;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                Task.Delay(PineMath.MidTime).Wait();
                // 导航到位视为脱钩动作完成
                if (IsArrived())
                {
                    Task.Delay(PineMath.MidTime).Wait();
                    return true;
                }
            }
            AGVModel.logclass.Push("牵引AGV下降超时！");
            return false;
        }
        /// <summary>
        /// 取料（挂接）：触发 Drag_Install（牵引销挂上料车），随后轮询到位信号直到超时。
        /// </summary>
        /// <returns>true=挂接后到位；false=超时</returns>
        private bool Reclaiming()
        {
            AGVModel.AGVStateServer.Drag_Install = AGVTriggerEnum.Action;//取料
            startime = DateTime.Now;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                Task.Delay(PineMath.MidTime).Wait();
                // 导航到位视为挂接动作完成
                if (IsArrived())
                {
                    Task.Delay(PineMath.MidTime).Wait();
                    return true;
                }
            }
            AGVModel.logclass.Push("牵引AGV上升超时！");
            return false;
        }

        /// <summary>
        /// 牵引动作分派：据 isLift 决定挂接取料（true）还是脱钩放料（false），height 不参与。
        /// </summary>
        /// <param name="height">高度参数，本车型不使用</param>
        /// <param name="isLift">true=挂接取料，false=脱钩放料</param>
        /// <returns>true=动作到位；false=超时</returns>
        public override bool ForkLift(float height, bool isLift)
        {
            if (isLift == true) return Reclaiming();
            return Discharging();
        }
    }
}
