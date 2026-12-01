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
    /// 举升AGV
    /// </summary>
    public class LiftClass : AGVSuperClass
    {
        public LiftClass(AGVModel aGVModel) : base(aGVModel)
        {
        }

        #region 原版，无高度，只有上下限位

        /// 上升下降
        //public override bool ForkLift(float height, bool isLift)
        //{
        //    if (isLift == true) return Reclaiming();
        //    return Discharging();
        //}
        ///// 下降
        //private bool Discharging()
        //{
        //    AGVModel.AGVStateServer.Jacking_DownCmd = AGVTriggerEnum.Action;//放料
        //    startime = DateTime.Now;
        //    while (GlobalValues.isClosing && AGVActionTimeOut)
        //    {
        //        Task.Delay(PineMath.MidTime).Wait();
        //        if (IsArrived())
        //        {
        //            Task.Delay(PineMath.MidTime).Wait();
        //            return true;
        //        }
        //    }
        //    AGVModel.logclass.Push("举升AGV下降超时！");
        //    return false;
        //}
        ///// 举升
        //private bool Reclaiming()
        //{
        //    AGVModel.AGVStateServer.Jacking_RiseCmd = AGVTriggerEnum.Action;//取料
        //    startime = DateTime.Now;
        //    while (GlobalValues.isClosing && AGVActionTimeOut)
        //    {
        //        Task.Delay(PineMath.MidTime).Wait();
        //        if (IsArrived())
        //        {
        //            Task.Delay(PineMath.MidTime).Wait();
        //            return true;
        //        }
        //    }
        //    AGVModel.logclass.Push("举升AGV上升超时！");
        //    return false;
        //}

        #endregion

        /// <summary>
        /// 高度下发
        /// </summary>
        /// <param name="LiftHeight"></param>
        /// <param name="isLift"></param>
        /// <returns></returns>
        public override bool ForkLift(float LiftHeight, bool isLift)
        {
            if (PineMath.GetDifference(ForkHeight(), LiftHeight) <= PineMath.DifferenceHeight)
            {
                AGVModel.logclass.Push($"AGV高度【{ForkHeight()}】，调度下发高度【{LiftHeight}】，在误差范围内。");
                return true;
            }
            LoadHeigth(LiftHeight);//写入高度

            startime = DateTime.Now;
            while (GlobalValues.isClosing && AGVActionTimeOut && AGVModel.IsWalking)
            {
                if (IsArrived() && PineMath.GetDifference(ForkHeight(), LiftHeight) <= PineMath.DifferenceHeight)
                {
                    Task.Delay(PineMath.MidTime).Wait();
                    return true;
                }
                //AGVModel.logclass.Push($"AGV升降中...");
                Task.Delay(PineMath.TwoTime).Wait();
            }
            AGVModel.logclass.Push($"AGV举升超时-当前高度【{ForkHeight()}】，目标举升高度【{LiftHeight}】");
            return false;
        }

        /// <summary>
        /// 写入src高度
        /// </summary>
        /// <param name="LiftHeight"></param>
        private void LoadHeigth(float LiftHeight)
        {
            if (LiftHeight <= 0) { LiftHeight = PineMath.MinHeight; }
            LiftHeight = LiftHeight > PineMath.MaxHeight ? PineMath.MaxHeight : LiftHeight;
            AGVModel.AGVStateServer.LiftAGVHeight_Set = LiftHeight;
            AGVModel.logclass.Push($"AGV准备举升高度【{LiftHeight}】");
        }

        /// <summary>
        /// 读取src高度
        /// </summary>
        /// <returns></returns>
        public float ForkHeight()
        {
            return AGVModel.AGVStateServer.JackingHeight_Realtime;
        }


        /// <summary>
        /// AGV物料检测18
        /// </summary>
        /// <param name="isExist"></param>
        /// <returns></returns>
        public override bool MaterialDetection(bool isExist)
        {
            bool b = false;
            startime = DateTime.Now;

            while (GlobalValues.isClosing && AGVActionTimeOut && AGVModel.IsWalking)
            {
                bool b1 = AGVModel.AGVStateServer?.BReadOnly_DI_5 == isExist ? true : false;
                bool b2 = AGVModel.AGVStateServer?.BReadOnly_DI_6 == isExist ? true : false;
                if (b2 && b1)
                {
                    b = true;
                    return b;
                }
                else
                {
                    AGVModel.logclass.Push($"agv物料检测不通过，请检查...");        
                }
                Task.Delay(PineMath.MaxMaxTime).Wait();
            }
            AGVModel.logclass.Push("物料检测超时");
            return b;
        }

        /// <summary>
        /// 缓存架有货无货检测
        /// </summary>
        /// <param name="isExist"></param>
        /// <returns></returns>
        public override bool MaterialDetection02(bool isExist)
        {
            //取货前，检测di3触发同时关闭di4
            //取货后,打开di4
            //放货前,检测di3不触发
            bool b = false;
            startime = DateTime.Now;
            while (GlobalValues.isClosing && AGVActionTimeOut && AGVModel.IsWalking)
            {
                bool b3 = AGVModel.AGVStateServer?.BReadOnly_DI_3 == isExist ? true : false;
                if (b3)
                {
                    b = true;
                    return b;
                }
                else
                {
                    AGVModel.logclass.Push($"缓存架货物检测不通过，请检查...");
                }
                Task.Delay(PineMath.MaxMaxTime).Wait();
            }
            return b;
        }

        /// <summary>
        /// DI4开[true]/关[false]
        /// </summary>
        /// <param name="isOpen"></param>
        /// <returns></returns>
        public override bool DI4_OpenClose(bool isOpen)
        {
            bool b = false;
            if (isOpen)//开
            {
                b = AGVModel.AGVStateServer.ModbusPine.WriteUshort(60, new ushort[] { 4 });
                return b;
            }
            else//关
            {
                b = AGVModel.AGVStateServer.ModbusPine.WriteUshort(61, new ushort[] { 4 });
                return b;
            }
        }


        /// <summary>
        /// 充电推杆动作【0复位/1伸/2缩】
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public override bool W_four123(int value)
        {
            bool b = true;
            return b;
        }


    }
}
