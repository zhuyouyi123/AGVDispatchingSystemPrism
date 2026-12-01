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
    /// 地牛式AGV（对应 AGVTypeEnum.CattleAGV = 4）。
    /// 专有能力：以液压顶升/落下代替货叉，只有两个开关量动作——HighlevelDo1 顶起取货、HighlevelDo2 落下放货，
    /// 不支持高度定位，因此 ForkLift 忽略 height，仅按 isLift 分派。
    /// 典型场景：托盘类货物的低高度搬运与产线上下料。
    /// </summary>
    public class CattleClass : AGVSuperClass
    {
        /// <summary>
        /// 构造函数：绑定地牛 AGV 的模型实例
        /// </summary>
        /// <param name="aGVModel">AGV 运行模型</param>
        public CattleClass(AGVModel aGVModel) : base(aGVModel)
        {
        }
        /// <summary>
        /// 放料（落下）：触发 HighlevelDo2，随后轮询到位信号直到超时。
        /// </summary>
        /// <returns>true=落下后到位；false=超时</returns>
        private bool Discharging()
        {
            AGVModel.AGVStateServer.HighlevelDo2();//放料
            startime = DateTime.Now;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                Task.Delay(PineMath.MidTime).Wait();
                // 到位信号确认落下完成
                if (IsArrived())
                {
                    Task.Delay(PineMath.MidTime).Wait();
                    return true;
                }
            }
            AGVModel.logclass.Push("地牛AGV下降超时！");
            return false;
        }

        /// <summary>
        /// 取料（顶起）：触发 HighlevelDo1，随后轮询到位信号直到超时。
        /// </summary>
        /// <returns>true=顶起后到位；false=超时</returns>
        private bool Reclaiming()
        {
            AGVModel.AGVStateServer.HighlevelDo1();//取料
            startime = DateTime.Now;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                Task.Delay(PineMath.MidTime).Wait();
                // 到位信号确认顶起完成
                if (IsArrived())
                {
                    Task.Delay(PineMath.MidTime).Wait();
                    return true;
                }
            }
            AGVModel.logclass.Push("地牛AGV上升超时！");
            return false;
        }

        /// <summary>
        /// 顶升动作分派：isLift=true 顶起取货，false 落下放货，height 不参与。
        /// </summary>
        /// <param name="height">高度参数，本车型不使用</param>
        /// <param name="isLift">true=顶起取货，false=落下放货</param>
        /// <returns>true=动作到位；false=超时</returns>
        public override bool ForkLift(float height, bool isLift)
        {
            if (isLift == true) return Reclaiming();
            return Discharging();
        }
    }
}
