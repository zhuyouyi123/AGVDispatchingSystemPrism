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
    ///双举升AGV
    /// </summary>
    public class DualLiftClass : AGVSuperClass
    {
        public DualLiftClass(AGVModel aGVModel) : base(aGVModel)
        {
        }
        public override bool IsForkLift(float height, bool isLift)
        {
            return AGVModel.AGVStateServer.ReadWrite114 == height;
        }
        /// <summary>
        /// 高度举升
        /// </summary>
        /// <param name="height"></param>
        /// <param name="isLift"></param>
        /// <returns></returns>
        public override bool ForkLift(float height, bool isLift)
        {
            bool b = false;
            startime = DateTime.Now;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                b = IssueInstructions(PLCActionEnum.Zero);
                if (b) break;
                Task.Delay(PineMath.MaxTime).Wait();
            }
            if(!b)
            {
                AGVModel.logclass.Push($"双举升AGV复位失败！");
                return b;
            }
            b = false;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                if (AGVModel.AGVStateServer.ReadWrite111 ==(int)PLCStateEnum.Three)
                {
                    if(AGVModel.AGVStateServer.ReadWrite124 == (int)PLCActionEnum.Zero)
                    {
                        if(AGVModel.AGVStateServer.ReadWrite120 == height)
                        {
                            AGVModel.AGVStateServer.ModbusPine.WriteUshort(123, new ushort[] { (int)PLCActionEnum.One });
                            Task.Delay(PineMath.MaxMaxTime).Wait();
                        }
                        else
                        {
                            AGVModel.AGVStateServer.ModbusPine.WriteUshort(119, new ushort[] { (ushort)height });
                        }
                    }
                    else
                    {
                        if(AGVModel.AGVStateServer.ReadWrite124 == (int)PLCActionEnum.One && AGVModel.AGVStateServer.ReadWrite114 == height&& AGVModel.AGVStateServer.ReadWrite110==1)
                        {
                            b = true;
                            return b;
                        }
                    }
                }
                Task.Delay(PineMath.MaxTime).Wait();
            }
            AGVModel.logclass.Push($"双举升AGV举升超时-{height}！");
            return b;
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
            if (AGVModel.AGVStateServer.ReadWrite114 != frontheight)
            {
                AGVModel.logclass.Push($"双举升AGV当前高度与前置高度不一致！");
                return b;
            }
            b = ForkLift(height, isLift);
            return b;
        }

        #region 左右偏移
        /// <summary>
        /// 左右偏移
        /// </summary>
        /// <param name="Offset"></param>
        /// <returns></returns>
        public override bool Deviation(int Offset)
        {
            bool b = false;
            startime = DateTime.Now;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                b = IssueInstructions(PLCActionEnum.Zero);
                if (b) break;
                Task.Delay(PineMath.MaxTime).Wait();
            }
            if (!b)
            {
                AGVModel.logclass.Push($"双举升AGV复位失败！");
                return b;
            }
            b = false;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                if (AGVModel.AGVStateServer.ReadWrite111 == (int)PLCStateEnum.Three)
                {
                    if (AGVModel.AGVStateServer.ReadWrite124 == (int)PLCActionEnum.Zero)
                    {
                        if (AGVModel.AGVStateServer.ReadWrite122 == Offset && AGVModel.AGVStateServer.ReadWrite121 == 0)
                        {
                            AGVModel.AGVStateServer.ModbusPine.WriteUshort(123, new ushort[] { (int)PLCActionEnum.Two });
                            Task.Delay(PineMath.MaxMaxTime).Wait();
                        }
                        else
                        {
                            //偏移值
                            AGVModel.AGVStateServer.ModbusPine.WriteUshort(121, new ushort[] { (ushort)Offset });
                            //宽度值
                            AGVModel.AGVStateServer.ModbusPine.WriteUshort(120, new ushort[] { 0 });
                        }

                    }
                    else
                    {
                        if (AGVModel.AGVStateServer.ReadWrite124 == (int)PLCActionEnum.Two && AGVModel.AGVStateServer.ReadWrite116 == Offset && AGVModel.AGVStateServer.ReadWrite110 == 1)
                        {
                            b = true;
                            return b;
                        }
                    }
                }
                Task.Delay(PineMath.MaxTime).Wait();
            }
            AGVModel.logclass.Push($"双举升AGV举升超时-{Offset}！");
            return b;
        }
        /// <summary>
        /// 负数转写入数据
        /// </summary>
        /// <param name="number"></param>
        /// <returns></returns>
        ushort[] CalculateComplement(int number)
        {
            if (number < 0)
            {
                ulong ulongValue = (ulong)number;
                ushort highPart = (ushort)(ulongValue >> 16);
                ushort lowPart = (ushort)ulongValue;
                return new ushort[] { highPart, lowPart };
            }
            else
            {
                ulong ulongValue = (ulong)number;
                return new ushort[] { (ushort)(ulongValue >> 16), (ushort)ulongValue };
            }
        }
        /// <summary>
        /// 读取数据转负数
        /// </summary>
        /// <param name="complement"></param>
        /// <returns></returns>
        int ConvertComplementToNumber(ushort[] complement)
        {
            ulong ulongValue = (ulong)complement[0] << 16 | complement[1];
            return unchecked((int)ulongValue);
        }
        #endregion

        #region 调整宽度
        /// <summary>
        /// 调整宽度
        /// </summary>
        /// <param name="Offset"></param>
        /// <returns></returns>
        public override bool AdjustWidth(int Offset)
        {
            bool b = false;
            startime = DateTime.Now;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                b = IssueInstructions(PLCActionEnum.Zero);
                if (b) break;
                Task.Delay(PineMath.MaxTime).Wait();
            }
            if (!b)
            {
                AGVModel.logclass.Push($"双举升AGV复位失败！");
                return b;
            }
            b = false;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                if (AGVModel.AGVStateServer.ReadWrite111 == (int)PLCStateEnum.Three)
                {
                    if (AGVModel.AGVStateServer.ReadWrite124 == (int)PLCActionEnum.Zero)
                    {
                        if (AGVModel.AGVStateServer.ReadWrite121 == Offset)
                        {
                            AGVModel.AGVStateServer.ModbusPine.WriteUshort(123, new ushort[] { (int)PLCActionEnum.Two });
                            Task.Delay(PineMath.MaxMaxTime).Wait();
                        }
                        else
                        {
                            AGVModel.AGVStateServer.ModbusPine.WriteUshort(120, new ushort[] { (ushort)Offset });
                        }
                    }
                    else
                    {
                        if (AGVModel.AGVStateServer.ReadWrite124 == (int)PLCActionEnum.Two && AGVModel.AGVStateServer.ReadWrite115 == Offset && AGVModel.AGVStateServer.ReadWrite110 == 1)
                        {
                            b = true;
                            return b;
                        }
                    }
                }
                Task.Delay(PineMath.MaxTime).Wait();
            }
            AGVModel.logclass.Push($"双举升AGV举升超时-{Offset}！");
            return b;
        }
        #endregion

        #region 满料轴取放料写入
        public override bool IsTake(int Offset)
        {
            bool b = false;
            startime = DateTime.Now;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                if (AGVModel.AGVStateServer.ReadWrite119 == Offset)
                {
                    b = true;
                    return b;
                }
                else
                {
                    AGVModel.AGVStateServer.ModbusPine.WriteUshort(118, new ushort[] { (ushort)Offset });
                }
                Task.Delay(PineMath.MaxTime).Wait();
            }
            AGVModel.logclass.Push($"告知是否取料-{Offset}！");
            return b;
        }
        #endregion

        #region 打开相机自动定位
        public override bool OpenFrontCamera()
        {
            return OpenCamera(PLCActionEnum.Three,"执行屏幕侧相机自动定位");
        }

        public override bool OpenBackCamera()
        {
            return OpenCamera(PLCActionEnum.Four, "执行屏幕对面侧相机自动定位");
        }

        private bool OpenCamera(PLCActionEnum pLCActionEnum,string msg)
        {
            bool b = false;
            startime = DateTime.Now;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                if (AGVModel.AGVStateServer.ReadWrite111 == (int)PLCStateEnum.Three)
                {
                    if (AGVModel.AGVStateServer.ReadWrite124 != (int)pLCActionEnum)
                    {
                        AGVModel.AGVStateServer.ModbusPine.WriteUshort(123, new ushort[] { (ushort)pLCActionEnum });
                        Task.Delay(PineMath.MaxMaxTime).Wait();
                    }
                    else
                    {
                        if (AGVModel.AGVStateServer.ReadWrite124 == (int)pLCActionEnum && AGVModel.AGVStateServer.ReadWrite110 == 1)
                        {
                            b = true;
                            return b;
                        }
                    }
                }
                Task.Delay(PineMath.MaxTime).Wait();
            }
            AGVModel.logclass.Push($"双举升AGV{msg}超时！");
            return b;
        }
        #endregion

        /// <summary>
        /// 打开或关闭前雷达-空卷轴
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public override bool OpenOrCloseFront(bool value)
        {
            bool b = false;
            startime = DateTime.Now;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                if (value)
                {
                   b= AGVModel.AGVStateServer.OpenDo7();
                }
                else
                {
                    b = AGVModel.AGVStateServer.CloseDo7();
                }
                if (b)
                {
                    return b;
                }
                Task.Delay(PineMath.MaxTime).Wait();
            }
            AGVModel.logclass.Push($"双举升AGV打开或关闭前雷达失败-{value}！");
            return b;

        }
        /// <summary>
        /// 打开或关闭后雷达-满料卷
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public override bool OpenOrCloseBck(bool value)
        {
            bool b = false;
            startime = DateTime.Now;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                if (value)
                {
                    b = AGVModel.AGVStateServer.OpenDo8();
                }
                else
                {
                    b = AGVModel.AGVStateServer.CloseDo8();
                }
                if (b)
                {
                    return b;
                }
                Task.Delay(PineMath.MaxTime).Wait();
            }
            AGVModel.logclass.Push($"双举升AGV打开或关闭后雷达失败-{value}！");
            return b;
        }
        /// <summary>
        /// 打开或关闭左右雷达1
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public override bool OpenOrCloseLeftRight01(bool value)
        {
            bool b = false;
            startime = DateTime.Now;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                if (AGVModel.AGVStateServer.BReadOnly113 == value)
                {
                    b = true;
                    return b;
                }
                else
                {
                    AGVModel.AGVStateServer.ModbusPine.WriteSingleCoil(112, value);
                }
                Task.Delay(PineMath.MaxTime).Wait();
            }
            AGVModel.logclass.Push($"双举升AGV打开或关闭左右雷达1失败-{value}！");
            return b;
        }
        /// <summary>
        /// 打开或关闭左右雷达2
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public override bool OpenOrCloseLeftRight02(bool value)
        {
            bool b = false;
            startime = DateTime.Now;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                if (AGVModel.AGVStateServer.BReadOnly114 == value)
                {
                    b = true;
                    return b;
                }
                else
                {
                    AGVModel.AGVStateServer.ModbusPine.WriteSingleCoil(113, value);
                }
                Task.Delay(PineMath.MaxTime).Wait();
            }
            AGVModel.logclass.Push($"双举升AGV打开或关闭左右雷达2失败-{value}！");
            return b;
        }
        /// <summary>
        /// 检测信号1+是否取放好-空卷轴
        /// </summary>
        /// <param name="isExist"></param>
        /// <returns></returns>
        public override bool MaterialDetection1(bool isExist)
        {
            bool b = false;
            if (AGVModel.AGVStateServer.BReadOnly122 == isExist)
            {
                b = true;
            }
            AGVModel.logclass.Push($"双举升AGV检测信号1-{AGVModel.AGVStateServer.BReadOnly122}-{b}！");
            return b;
        }
        /// <summary>
        /// 检测信号2+是否取放好-满料卷
        /// </summary>
        /// <param name="isExist"></param>
        /// <returns></returns>
        public override bool MaterialDetection2(bool isExist)
        {
            bool b = false;
            if (AGVModel.AGVStateServer.BReadOnly123 == isExist)
            {
                b = true;
            }
            AGVModel.logclass.Push($"双举升AGV检测信号2-【{AGVModel.AGVStateServer.BReadOnly123}】-【{b}】");
            return b;
        }
        /// <summary>
        /// 放好状态
        /// </summary>
        /// <param name="isExist"></param>
        /// <returns></returns>
        public override bool PutAway(int isExist)
        {
            bool b = false;
            if (AGVModel.AGVStateServer.ReadWrite112 == isExist)
            {
                b = true;
            }
            AGVModel.logclass.Push($"双举升AGV放好-【{AGVModel.AGVStateServer.ReadWrite112}】-【{b}】");
            return b;
        }
        /// <summary>
        /// 写入设备类型
        /// </summary>
        /// <param name="isExist"></param>
        /// <returns></returns>
        public override bool WriteDeviceType(int value)
        {
            bool b = false;
            startime = DateTime.Now;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                if (AGVModel.AGVStateServer.ReadWrite123 == value)
                {
                    b = true;
                    return b;
                }
                else
                {
                    AGVModel.AGVStateServer.ModbusPine.WriteUshort(122, new ushort[] { (ushort)value });
                }
                Task.Delay(PineMath.MaxTime).Wait();
            }
            AGVModel.logclass.Push($"写入设备类型-{value}！");
            return b;
        }
        /// <summary>
        /// 复位
        /// </summary>
        /// <returns></returns>
        public override bool Reset()
        {
            bool b = false;
            startime = DateTime.Now;
            ushort value = (int)PLCActionEnum.Zero;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                if(AGVModel.AGVStateServer.ReadWrite124 != value)
                {
                    AGVModel.AGVStateServer.ModbusPine.WriteUshort(123, new ushort[] { value });
                }
                else
                {
                    b = true;
                    return b;
                }
                Task.Delay(PineMath.MaxTime).Wait();
            }
            AGVModel.logclass.Push($"双举升AGV复位失败！");
            return b;
        }
        /// <summary>
        /// 复位动作指令
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        private bool IssueInstructions(PLCActionEnum pLCActionEnum)
        {
            bool b = false;
            ushort value = (ushort)pLCActionEnum;
            if (AGVModel.AGVStateServer.ReadWrite111 == (int)PLCStateEnum.Three)
            {
                if (AGVModel.AGVStateServer.ReadWrite124 != value)
                {
                    AGVModel.AGVStateServer.ModbusPine.WriteUshort(123, new ushort[] { value });
                }
                else
                {
                    b = true;
                }
            }
            return b;
        }
    }
}
