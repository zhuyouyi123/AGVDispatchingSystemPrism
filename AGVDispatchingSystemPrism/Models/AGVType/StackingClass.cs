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
    /// 卷筒式堆垛AGV（对应 AGVTypeEnum.StackingAGV = 5）。
    /// 专有能力：按绝对高度举升（下发 ForkHeight_Set，回读 ForkHeight），
    /// 并通过"先校验前置高度、再举升"的两段式接口满足堆垛取放货的高度约束；
    /// 物料检测需 DI3、DI4 两路同时满足。
    /// 典型场景：卷筒类（纸卷/膜卷）货物的多层货架堆垛。
    /// </summary>
    public class StackingClass : AGVSuperClass
    {
        /// <summary>
        /// 构造函数：绑定卷筒堆垛 AGV 的模型实例
        /// </summary>
        /// <param name="aGVModel">AGV 运行模型</param>
        public StackingClass(AGVModel aGVModel) : base(aGVModel)
        {
        }

        /// <summary>
        /// 举升/下降到目标高度：先下发高度，若当前已达标立即返回，否则轮询到位+高度到位。
        /// 注意本车型判定用严格小于（&lt; DifferenceHeight），与其它车型的 &lt;= 略有差异。
        /// </summary>
        /// <param name="LiftHeight">目标高度</param>
        /// <param name="isLift">true=举升，false=下降（仅按高度定位，逻辑上未区分）</param>
        /// <returns>true=到位且高度在误差内；false=超时</returns>
        public override bool ForkLift(float LiftHeight, bool isLift)
        {
            LoadHeigth(LiftHeight);
            if (PineMath.GetDifference(ForkHeight(), LiftHeight) < PineMath.DifferenceHeight)
            {
                AGVModel.logclass.Push($"堆垛AGV当前高度为：{ForkHeight()}，要求举升高度：{LiftHeight}");
                return true;
            }
            AGVModel.logclass.Push($"堆垛AGV当前高度与要求高度大于等于{PineMath.DifferenceHeight}！");
            startime = DateTime.Now;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                Task.Delay(PineMath.MidTime).Wait();
                // 导航到位且实时高度已进入误差带
                if (IsArrived() && PineMath.GetDifference(ForkHeight(), LiftHeight) < PineMath.DifferenceHeight)
                {
                    Task.Delay(PineMath.MidTime).Wait();
                    return true;
                }
            }
            AGVModel.logclass.Push($"堆垛AGV举升下降超时-当前高度为：{ForkHeight()}，要求举升高度：{LiftHeight}！");
            return false;
        }

        /// <summary>
        /// 校验当前高度是否等于期望高度（误差带内），不做任何动作。
        /// </summary>
        /// <param name="height">期望高度</param>
        /// <param name="isLift">举升状态（本车型只校验高度，未使用该参数）</param>
        /// <returns>true=当前高度在误差带内；false=高度不符</returns>
        public override bool IsForkLift(float height, bool isLift)
        {
            bool b = PineMath.GetDifference(ForkHeight(), height) < PineMath.DifferenceHeight;
            AGVModel.logclass.Push($"堆垛AGV当前高度为：{ForkHeight()}，检测高度：{height}");
            return b;
        }
        /// <summary>
        /// 两段式举升：先校验前置高度是否满足，满足后再执行举升到位。
        /// </summary>
        /// <param name="frontheight">动作前必须达到的前置高度</param>
        /// <param name="height">举升目标高度</param>
        /// <param name="isLift">true=举升，false=下降</param>
        /// <returns>true=前置高度通过且举升到位；false=前置高度不符或举升超时</returns>
        public override bool IsHeightForkLift(float frontheight, float height, bool isLift)
        {
            bool b = false;
            // 第一段：校验前置高度
            b = IsForkLift(frontheight, isLift);
            if (b)
            {
                // 第二段：执行举升
                b = ForkLift(height, isLift);
            }
            return b;
        }

        /// <summary>
        /// 下发举升高度：低于 0.09 视为 0 取最小高度，超出上限按最大高度截断。
        /// </summary>
        /// <param name="LiftHeight">目标高度</param>
        private void LoadHeigth(float LiftHeight)
        {
            // 0.09 以下视为无效高度，按最小高度处理；超上限截断
            if (LiftHeight < 0.09) LiftHeight = PineMath.MinHeight;
            LiftHeight = LiftHeight > PineMath.MaxHeight ? PineMath.MaxHeight : LiftHeight;
             AGVModel.AGVStateServer.ForkHeight_Set = LiftHeight;
            AGVModel.logclass.Push($"堆垛AGV准备举升高度:{LiftHeight}");
        }
        /// <summary>
        /// 读取货叉实时高度（本车型取 ForkHeight，与举升式车型的 JackingHeight_Realtime 不同源）
        /// </summary>
        /// <returns>当前货叉高度</returns>
        public float ForkHeight()
        {
            return AGVModel.AGVStateServer.ForkHeight;
        }

        /// <summary>
        /// 物料检测：DI3 与 DI4 两路都与期望状态一致才判定通过，只读一次不重试。
        /// </summary>
        /// <param name="isExist">期望有货(true)/无货(false)</param>
        /// <returns>true=两路检测均符合期望；false=至少一路不符</returns>
        public override bool MaterialDetection(bool isExist)
        {
            bool b1 = AGVModel.AGVStateServer?.BReadOnly_DI_3 == isExist ? true : false;
            bool b2 = AGVModel.AGVStateServer?.BReadOnly_DI_4 == isExist ? true : false;
            bool b = false;
            if (b2 && b1) b = true;
            AGVModel.logclass.Push($"物料判断获取DI信息：{b1}-{b2}-{b}");
            return b;
        }
    }
}
