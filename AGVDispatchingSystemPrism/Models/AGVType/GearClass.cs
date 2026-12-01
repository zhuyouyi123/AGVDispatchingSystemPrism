using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    /// <summary>
    /// 插齿式堆垛AGV（对应 AGVTypeEnum.GearAGV = 6）。
    /// 专有能力：插齿（货叉）按绝对高度举升，支持的举升行程更大（下限按 680 判断）；
    /// 提供"先校验前置高度再举升"的两段式接口；物料检测改用 DI7、DI8 两路。
    /// 典型场景：托盘/箱体高位货架的插取堆垛。
    /// </summary>
    public class GearClass : AGVSuperClass
    {
        /// <summary>
        /// 构造函数：绑定插齿式堆垛 AGV 的模型实例
        /// </summary>
        /// <param name="aGVModel">AGV 运行模型</param>
        public GearClass(AGVModel aGVModel) : base(aGVModel)
        {
        }

        /// <summary>
        /// 先验证高度再举升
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
        /// 是否高度举升：仅校验当前举升高度是否已在期望高度的误差带内，不驱动动作。
        /// </summary>
        /// <param name="height">期望高度</param>
        /// <param name="isLift">举升状态（本车型只校验高度）</param>
        /// <returns>true=高度在误差带内；false=高度不符</returns>
        public override bool IsForkLift(float height, bool isLift)
        {
            bool b = PineMath.GetDifference(ForkHeight(), height) < PineMath.DifferenceHeight;
            AGVModel.logclass.Push($"AGV当前高度为{ForkHeight()}，检测高度{height}");
            return b;
        }



        /// <summary>
        /// 高度下发：先写目标高度，若当前已在误差带内直接返回；否则轮询"到位+高度到位"直到超时。
        /// </summary>
        /// <param name="LiftHeight">目标举升高度</param>
        /// <param name="isLift">true=举升，false=下降（本车型按高度定位，未区分方向）</param>
        /// <returns>true=到位且高度在误差内；false=举升超时</returns>
        public override bool ForkLift(float LiftHeight, bool isLift)
        {
            LoadHeigth(LiftHeight);//写入高度

            if (PineMath.GetDifference(ForkHeight(), LiftHeight) < PineMath.DifferenceHeight)
            {
                AGVModel.logclass.Push($"AGV当前高度为{ForkHeight()}，要求举升高度{LiftHeight}");
                return true;
            }
            AGVModel.logclass.Push($"AGV当前高度与要求高度相差数值{PineMath.DifferenceHeight}");
            startime = DateTime.Now;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                Task.Delay(PineMath.MidTime).Wait();
                // 导航到位 + 实时高度进入误差带，才算举升结束
                if (IsArrived() && PineMath.GetDifference(ForkHeight(), LiftHeight) <= PineMath.DifferenceHeight)
                {
                    Task.Delay(PineMath.MidTime).Wait();
                    return true;
                }
            }
            AGVModel.logclass.Push($"AGV举升下降超时-当前高度为{ForkHeight()}，要求举升高度{LiftHeight}！");
            return false;
        }

        /// <summary>
        /// 写入高度：低于 680 视为无效值按最小高度处理，超出上限按最大高度截断，再写 ForkHeight_Set。
        /// </summary>
        /// <param name="LiftHeight">目标举升高度</param>
        private void LoadHeigth(float LiftHeight)
        {
            // 680 以下视为无效高度（插齿最低工作高度限制）；超上限截断
            if (LiftHeight < 680) LiftHeight = PineMath.MinHeight;
            LiftHeight = LiftHeight > PineMath.MaxHeight ? PineMath.MaxHeight : LiftHeight;
            AGVModel.AGVStateServer.ForkHeight_Set = LiftHeight;
            AGVModel.logclass.Push($"AGV准备举升高度{LiftHeight}");
        }




        /// <summary>
        /// Read叉齿高度：读取举升实时高度（华美背负高度点位 JackingHeight_Realtime）
        /// </summary>
        /// <returns>当前叉齿高度</returns>
        public float ForkHeight()
        {
            //return AGVModel.AGVStateServer.ForkHeight;
            return AGVModel.AGVStateServer.JackingHeight_Realtime;//华美背负高度            
        }

        /// <summary>
        /// 人工确认按钮判断di0
        /// </summary>
        /// <returns>true=DI0 人工确认按钮已触发；false=未触发</returns>
        public override bool personOk()
        {
            bool b = AGVModel.AGVStateServer?.BReadOnly_DI_0 == true ? true : false;
            AGVModel.logclass.Push($"确认按钮Di0是否触发[{b}]");
            return b;
        }



        /// <summary>
        /// 物料检测：20250712 起改用 DI7、DI8 两路，二者都与期望状态一致才判定通过（单次读取，不重试）。
        /// </summary>
        /// <param name="isExist">期望有货(true)/无货(false)</param>
        /// <returns>true=DI7 与 DI8 均符合期望；false=至少一路不符</returns>
        public override bool MaterialDetection(bool isExist)
        {
            //bool b1 = AGVModel.AGVStateServer?.BReadOnly_DI_3 == isExist ? true : false;
            //bool b2 = AGVModel.AGVStateServer?.BReadOnly_DI_4 == isExist ? true : false;

            //20250712  
            bool b1 = AGVModel.AGVStateServer?.BReadOnly_DI_7 == isExist ? true : false;
            bool b2 = AGVModel.AGVStateServer?.BReadOnly_DI_8 == isExist ? true : false;
            bool b = false;
            if (b2 && b1) b = true;
            AGVModel.logclass.Push($"物料判断获取DI信息：{b1}-{b2}-{b}");
            return b;
        }
    }
}
