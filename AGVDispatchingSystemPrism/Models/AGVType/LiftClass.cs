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
    /// 举升式AGV（对应 AGVTypeEnum.LiftAGV = 2）。
    /// 专有能力：按绝对高度举升/下降（下发 LiftAGVHeight_Set，回读 JackingHeight_Realtime），
    /// 背板双点位物料检测（DI5/DI6）、缓存架检测（DI3）、DI4 开闭（写 60/61 寄存器）。
    /// 典型场景：背负料架在工位间转运，需精确升降对接不同高度的输送线或货架。
    /// </summary>
    public class LiftClass : AGVSuperClass
    {
        /// <summary>
        /// 构造函数：绑定举升 AGV 的模型实例
        /// </summary>
        /// <param name="aGVModel">AGV 运行模型</param>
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
        /// 高度下发：把目标高度写入举升控制器（LiftAGVHeight_Set 即下发高度）并等待到位。
        /// 进入前若当前高度已在误差范围内，直接认为完成，不再动作。
        /// </summary>
        /// <param name="LiftHeight">目标高度（mm）</param>
        /// <param name="isLift">true=上升取货，false=下降放货（本车型仅按高度定位，未用该参数）</param>
        /// <returns>true=到位且高度在误差范围内；false=等待超时</returns>
        public override bool ForkLift(float LiftHeight, bool isLift)
        {
            // 当前高度与目标高度差在允许误差内，无需动作
            if (PineMath.GetDifference(ForkHeight(), LiftHeight) <= PineMath.DifferenceHeight)
            {
                AGVModel.logclass.Push($"AGV高度【{ForkHeight()}】，调度下发高度【{LiftHeight}】，在误差范围内。");
                return true;
            }
            LoadHeigth(LiftHeight);//写入高度

            startime = DateTime.Now;
            // 同时满足"导航到位"和"实时高度到达目标"才算举升完成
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
        /// 写入src高度：先做下限（≤0 取 MinHeight）与上限（&gt;MaxHeight 取 MaxHeight）限幅，
        /// 再写到 AGVStateServer.LiftAGVHeight_Set 由控制器执行。
        /// </summary>
        /// <param name="LiftHeight">请求的举升高度（mm）</param>
        private void LoadHeigth(float LiftHeight)
        {
            // 非法高度按最小高度处理；超上限按最大高度截断
            if (LiftHeight <= 0) { LiftHeight = PineMath.MinHeight; }
            LiftHeight = LiftHeight > PineMath.MaxHeight ? PineMath.MaxHeight : LiftHeight;
            AGVModel.AGVStateServer.LiftAGVHeight_Set = LiftHeight;
            AGVModel.logclass.Push($"AGV准备举升高度【{LiftHeight}】");
        }

        /// <summary>
        /// 读取src高度：取举升机构的实时高度（mm）
        /// </summary>
        /// <returns>当前实时举升高度</returns>
        public float ForkHeight()
        {
            return AGVModel.AGVStateServer.JackingHeight_Realtime;
        }


        /// <summary>
        /// AGV物料检测18：背板两路检测点 DI5、DI6 同时与期望状态一致才算通过；
        /// 不通过时按 MaxMaxTime 间隔反复重试直到超时。
        /// </summary>
        /// <param name="isExist">期望有货(true)/无货(false)</param>
        /// <returns>true=DI5 与 DI6 均等于期望；false=检测超时</returns>
        public override bool MaterialDetection(bool isExist)
        {
            bool b = false;
            startime = DateTime.Now;

            while (GlobalValues.isClosing && AGVActionTimeOut && AGVModel.IsWalking)
            {
                // 两路检测点分别与期望值比对
                bool b1 = AGVModel.AGVStateServer?.BReadOnly_DI_5 == isExist ? true : false;
                bool b2 = AGVModel.AGVStateServer?.BReadOnly_DI_6 == isExist ? true : false;
                // 两路都满足才通过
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
        /// 缓存架有货无货检测：只比对一路 DI3 与期望状态，超时未满足则返回 false。
        /// </summary>
        /// <param name="isExist">期望有货(true)/无货(false)</param>
        /// <returns>true=DI3 与期望一致；false=检测超时</returns>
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
        /// DI4开[true]/关[false]：开动作写 60 号寄存器，关动作写 61 号寄存器，写入值固定为 4。
        /// 直接返回写入结果，不做回读轮询。
        /// </summary>
        /// <param name="isOpen">true=闭合 DI4，false=断开 DI4</param>
        /// <returns>true=写寄存器成功；false=写入失败</returns>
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
        /// 充电推杆动作【0复位/1伸/2缩】：举升式 AGV 无充电推杆，直接返回成功。
        /// </summary>
        /// <param name="value">动作码（本车型忽略）</param>
        /// <returns>恒为 true</returns>
        public override bool W_four123(int value)
        {
            bool b = true;
            return b;
        }


    }
}
