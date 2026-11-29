using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Media3D;

namespace AGVDispatchingSystemPrism.Models
{
    /// <summary>
    ///悬臂轴AGV
    /// </summary>
    public class CantileverAxisClass : AGVSuperClass
    {
        public CantileverAxisClass(AGVModel aGVModel) : base(aGVModel)
        {
        }
        #region
        ///// <summary>
        ///// 物料检测
        ///// </summary>
        ///// <param name="isExist"></param>
        ///// <returns></returns>
        //public override bool MaterialDetection(bool isExist)
        //{
        //    bool b = AGVModel.AGVStateServer.BReadOnly121 == isExist;
        //    return b;
        //}
        ///// <summary>
        ///// 高度举升
        ///// </summary>
        ///// <param name="height"></param>
        ///// <param name="isLift"></param>
        ///// <returns></returns>
        //public override bool ForkLift(float height, bool isLift)
        //{
        //    bool b = false;
        //    startime = DateTime.Now;
        //    while (GlobalValues.isClosing && AGVActionTimeOut)
        //    {
        //        b = IssueInstructions(0);
        //        if (b) break;
        //        Task.Delay(PineMath.MaxTime).Wait();
        //    }
        //    if (!b)
        //    {
        //        AGVModel.logclass.Push($"悬臂轴AGV复位失败！");
        //        return b;
        //    }
        //    b = false;
        //    while (GlobalValues.isClosing && AGVActionTimeOut)
        //    {
        //        if (AGVModel.AGVStateServer.ReadWrite110 == 3)
        //        {
        //            if (AGVModel.AGVStateServer.ReadWrite123 == 0)
        //            {
        //                if (AGVModel.AGVStateServer.ReadWrite119 == height)
        //                {
        //                    AGVModel.AGVStateServer.ModbusPine.WriteUshort(AGVModel.AGVStateServer.ReadWritePoint123, new ushort[] { 1 });
        //                    AGVModel.logclass.Push($"读取写入高度-{AGVModel.AGVStateServer.ReadWrite119}！");
        //                }
        //                else
        //                {
        //                    AGVModel.AGVStateServer.ModbusPine.WriteUshort(AGVModel.AGVStateServer.ReadWritePoint119, new ushort[] { (ushort)height });
        //                    AGVModel.logclass.Push($"写入高度-{height}！");
        //                }
        //            }
        //            else
        //            {
        //                if (AGVModel.AGVStateServer.ReadWrite109 == 1 && AGVModel.AGVStateServer.ReadWrite113 == height)
        //                {
        //                    b = true;
        //                    AGVModel.logclass.Push($"读取反馈高度-{AGVModel.AGVStateServer.ReadWrite113}，读取运行动作-{AGVModel.AGVStateServer.ReadWrite109}！");
        //                    return b;
        //                }
        //            }
        //        }
        //        Task.Delay(PineMath.MaxTime).Wait();
        //    }
        //    AGVModel.logclass.Push($"悬臂轴AGV举升超时-{height}！");
        //    return b;
        //}


        ///// <summary>
        ///// 先验证高度再举升
        ///// </summary>
        ///// <param name="frontheight"></param>
        ///// <param name="height"></param>
        ///// <param name="isLift"></param>
        ///// <returns></returns>
        //public override bool IsHeightForkLift(float frontheight, float height, bool isLift)
        //{
        //    bool b = false;
        //    if (AGVModel.AGVStateServer.ReadWrite113 != frontheight)
        //    {
        //        AGVModel.logclass.Push($"悬臂轴AGV当前高度与前置高度不一致！");
        //        return b;
        //    }
        //    startime = DateTime.Now;
        //    while (GlobalValues.isClosing && AGVActionTimeOut)
        //    {
        //        b = IssueInstructions(0);
        //        if (b) break;
        //        Task.Delay(PineMath.MaxTime).Wait();
        //    }
        //    if (!b)
        //    {
        //        AGVModel.logclass.Push($"悬臂轴AGV复位失败！");
        //        return b;
        //    }
        //    b = false;
        //    while (GlobalValues.isClosing && AGVActionTimeOut)
        //    {
        //        if (AGVModel.AGVStateServer.ReadWrite110 == 3)
        //        {
        //            if (AGVModel.AGVStateServer.ReadWrite123 == 0)
        //            {
        //                if (AGVModel.AGVStateServer.ReadWrite119 == height)
        //                {
        //                    AGVModel.AGVStateServer.ModbusPine.WriteUshort(AGVModel.AGVStateServer.ReadWritePoint123, new ushort[] { 1 });
        //                }
        //                else
        //                {
        //                    AGVModel.AGVStateServer.ModbusPine.WriteUshort(AGVModel.AGVStateServer.ReadWritePoint119, new ushort[] { (ushort)height });
        //                }
        //            }
        //            else
        //            {
        //                if (AGVModel.AGVStateServer.ReadWrite109 == 1 && AGVModel.AGVStateServer.ReadWrite113 == height)
        //                {
        //                    b = true;
        //                    return b;
        //                }
        //            }
        //        }
        //        Task.Delay(PineMath.MaxTime).Wait();
        //    }
        //    AGVModel.logclass.Push($"悬臂轴AGV举升超时-{height}！");
        //    return b;
        //}
        ///// <summary>
        ///// 复位
        ///// </summary>
        ///// <returns></returns>
        //public override bool Reset()
        //{
        //    bool b = false;
        //    startime = DateTime.Now;
        //    while (GlobalValues.isClosing && AGVActionTimeOut)
        //    {
        //        b = IssueInstructions(0);
        //        if (b) return b;
        //        Task.Delay(PineMath.MaxTime).Wait();

        //    }
        //    AGVModel.logclass.Push($"悬臂轴AGV复位失败");
        //    return b;
        //}
        ///// <summary>
        ///// 到位信号
        ///// </summary>
        ///// <returns></returns>
        //public override bool IsArrived()
        //{
        //    bool b = false;
        //    //if (AGVModel.AGVStateServer.BReadOnly122 && AGVModel.AGVStateServer.BReadOnly123)
        //    if (AGVModel.AGVStateServer.BReadOnly122)
        //    {
        //        b = true;
        //    }
        //    return b;
        //}
        ///// <summary>
        ///// 推杆前进
        ///// </summary>
        ///// <returns></returns>
        //public override bool Advance()
        //{
        //    bool b = false;
        //    startime = DateTime.Now;
        //    while (GlobalValues.isClosing && AGVActionTimeOut)
        //    {
        //        b = IssueInstructions(0);
        //        if (b) break;
        //        Task.Delay(PineMath.MaxTime).Wait();
        //    }
        //    if (!b)
        //    {
        //        AGVModel.logclass.Push($"悬臂轴AGV复位失败");
        //        return b;
        //    }
        //    b = false;
        //    while (GlobalValues.isClosing && AGVActionTimeOut)
        //    {
        //        if (AGVModel.AGVStateServer.ReadWrite110 == 3)
        //        {
        //            if (AGVModel.AGVStateServer.ReadWrite123 == 0)
        //            {
        //                AGVModel.AGVStateServer.ModbusPine.WriteUshort(AGVModel.AGVStateServer.ReadWritePoint123, new ushort[] { 2 });
        //            }
        //            else
        //            {
        //                if (AGVModel.AGVStateServer.BReadOnly124)
        //                {
        //                    b = true;
        //                    return b;
        //                }
        //            }
        //        }
        //        Task.Delay(PineMath.MaxTime).Wait();
        //    }
        //    AGVModel.logclass.Push($"悬臂轴AGV推杆前进失败");
        //    return b;
        //}
        ///// <summary>
        ///// 推杆后退
        ///// </summary>
        ///// <returns></returns>
        //public override bool Backward()
        //{
        //    bool b = false;
        //    startime = DateTime.Now;
        //    while (GlobalValues.isClosing && AGVActionTimeOut)
        //    {
        //        b = IssueInstructions(0);
        //        if (b) break;
        //        Task.Delay(PineMath.MaxTime).Wait();
        //    }
        //    if (!b)
        //    {
        //        AGVModel.logclass.Push($"悬臂轴AGV复位失败");
        //        return b;
        //    }
        //    b = false;
        //    while (GlobalValues.isClosing && AGVActionTimeOut)
        //    {
        //        if (AGVModel.AGVStateServer.ReadWrite110 == 3)
        //        {
        //            if (AGVModel.AGVStateServer.ReadWrite123 == 0)
        //            {
        //                AGVModel.AGVStateServer.ModbusPine.WriteUshort(AGVModel.AGVStateServer.ReadWritePoint123, new ushort[] { 3 });
        //            }
        //            else
        //            {
        //                if (AGVModel.AGVStateServer.BReadOnly125)
        //                {
        //                    b = true;
        //                    return b;
        //                }
        //            }
        //        }
        //        Task.Delay(PineMath.MaxTime).Wait();
        //    }
        //    AGVModel.logclass.Push($"悬臂轴AGV推杆后退失败");
        //    return b;
        //}

        //private bool IssueInstructions(ushort value)
        //{
        //    bool b = false;
        //    if (AGVModel.AGVStateServer.ReadWrite110 == 3)
        //    {
        //        if (AGVModel.AGVStateServer.ReadWrite123 != value)
        //        {
        //            AGVModel.AGVStateServer.ModbusPine.WriteUshort(AGVModel.AGVStateServer.ReadWritePoint123, new ushort[] { value });
        //        }
        //        else
        //        {
        //            b = true;
        //        }
        //    }
        //    return b;
        //}

        ///// <summary>
        ///// 缓慢下降
        ///// </summary>
        ///// <returns></returns>
        //public override bool SlowDescent()
        //{
        //    bool b = false;
        //    startime = DateTime.Now;
        //    while (GlobalValues.isClosing && AGVActionTimeOut)
        //    {
        //        b = IssueInstructions(0);
        //        if (b) break;
        //        Task.Delay(PineMath.MaxTime).Wait();
        //    }
        //    if (!b)
        //    {
        //        AGVModel.logclass.Push($"悬臂轴AGV复位失败");
        //        return b;
        //    }
        //    b = false;
        //    while (GlobalValues.isClosing && AGVActionTimeOut)
        //    {
        //        if (AGVModel.AGVStateServer.ReadWrite110 == 3)
        //        {
        //            if (AGVModel.AGVStateServer.ReadWrite123 == 0)
        //            {
        //                AGVModel.AGVStateServer.ModbusPine.WriteUshort(AGVModel.AGVStateServer.ReadWritePoint123, new ushort[] { 4 });
        //            }
        //            else
        //            {
        //                if (AGVModel.AGVStateServer.ReadWrite109 == 1)
        //                {
        //                    b = true;
        //                    return b;
        //                }
        //            }
        //        }
        //        Task.Delay(PineMath.MaxTime).Wait();
        //    }
        //    AGVModel.logclass.Push($"悬臂轴AGV缓慢下降");
        //    return b;
        //}
        #endregion
    }
}
