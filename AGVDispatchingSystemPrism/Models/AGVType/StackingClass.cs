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
    /// 卷筒式堆垛AGV
    /// </summary>
    public class StackingClass : AGVSuperClass
    {
        public StackingClass(AGVModel aGVModel) : base(aGVModel)
        {
        }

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
                if (IsArrived() && PineMath.GetDifference(ForkHeight(), LiftHeight) < PineMath.DifferenceHeight)
                {
                    Task.Delay(PineMath.MidTime).Wait();
                    return true;
                }
            }
            AGVModel.logclass.Push($"堆垛AGV举升下降超时-当前高度为：{ForkHeight()}，要求举升高度：{LiftHeight}！");
            return false;
        }

        public override bool IsForkLift(float height, bool isLift)
        {
            bool b = PineMath.GetDifference(ForkHeight(), height) < PineMath.DifferenceHeight;
            AGVModel.logclass.Push($"堆垛AGV当前高度为：{ForkHeight()}，检测高度：{height}");
            return b;
        }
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

        private void LoadHeigth(float LiftHeight)
        {
            if (LiftHeight < 0.09) LiftHeight = PineMath.MinHeight;
            LiftHeight = LiftHeight > PineMath.MaxHeight ? PineMath.MaxHeight : LiftHeight;
             AGVModel.AGVStateServer.ForkHeight_Set = LiftHeight;
            AGVModel.logclass.Push($"堆垛AGV准备举升高度:{LiftHeight}");
        }
        public float ForkHeight()
        {
            return AGVModel.AGVStateServer.ForkHeight;
        }

        /// <summary>
        /// 物料检测
        /// </summary>
        /// <param name="isExist"></param>
        /// <returns></returns>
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
