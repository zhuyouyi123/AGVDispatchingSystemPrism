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
    /// 插齿式堆垛AGV
    /// </summary>
    public class GearClass : AGVSuperClass
    {
        public GearClass(AGVModel aGVModel) : base(aGVModel)
        {
        }

        /// <summary>
        /// 先验证高度再举升
        /// </summary>
        /// <param name="frontheight"></param>
        /// <param name="height"></param>
        /// <param name="isLift"></param>
        /// <returns></returns>
        public override bool IsHeightForkLift(float frontheight, float height, bool isLift)
        {
            bool b = false;
            b = IsForkLift(frontheight, isLift);
            if (b)
            {
                b = ForkLift(height, isLift);
            }
            return b;
        }

        /// <summary>
        /// 是否高度举升
        /// </summary>
        /// <param name="height"></param>
        /// <param name="isLift"></param>
        /// <returns></returns>
        public override bool IsForkLift(float height, bool isLift)
        {
            bool b = PineMath.GetDifference(ForkHeight(), height) < PineMath.DifferenceHeight;
            AGVModel.logclass.Push($"AGV当前高度为{ForkHeight()}，检测高度{height}");
            return b;
        }



        /// <summary>
        /// 高度下发
        /// </summary>
        /// <param name="LiftHeight"></param>
        /// <param name="isLift"></param>
        /// <returns></returns>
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
        /// 写入高度
        /// </summary>
        /// <param name="LiftHeight"></param>
        private void LoadHeigth(float LiftHeight)
        {
            if (LiftHeight < 680) LiftHeight = PineMath.MinHeight;
            LiftHeight = LiftHeight > PineMath.MaxHeight ? PineMath.MaxHeight : LiftHeight;
            AGVModel.AGVStateServer.ForkHeight_Set = LiftHeight;
            AGVModel.logclass.Push($"AGV准备举升高度{LiftHeight}");
        }




        /// <summary>
        /// Read叉齿高度
        /// </summary>
        /// <returns></returns>
        public float ForkHeight()
        {
            //return AGVModel.AGVStateServer.ForkHeight;
            return AGVModel.AGVStateServer.JackingHeight_Realtime;//华美背负高度            
        }

        /// <summary>
        /// 人工确认按钮判断di0
        /// </summary>
        /// <returns></returns>
        public override bool personOk()
        {
            bool b = AGVModel.AGVStateServer?.BReadOnly_DI_0 == true ? true : false;
            AGVModel.logclass.Push($"确认按钮Di0是否触发[{b}]");
            return b;
        }



        /// <summary>
        /// 物料检测
        /// </summary>
        /// <param name="isExist"></param>
        /// <returns></returns>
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
