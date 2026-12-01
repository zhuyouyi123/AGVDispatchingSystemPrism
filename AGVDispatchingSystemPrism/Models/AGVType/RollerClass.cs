using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;

namespace AGVDispatchingSystemPrism.Models
{
    /// <summary>
    /// 辊道agv
    /// </summary>
    public class RollerClass : AGVSuperClass
    {
        public RollerClass(AGVModel aGVModel) : base(aGVModel)
        {
        }

        /// <summary>
        /// 通用步骤，做任务之前都需要写入true  
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public override bool W_zero109(bool value)
        {
            bool b = false;
            startime = DateTime.Now;
            if (AGVModel.AGVStateServer.ReadWrite110 != (int)PLCStateEnum.Three)
            {
                AGVModel.logclass.Push($"AGV不在自动状态");
                return b;
            }
            while (GlobalValues.isClosing && AGVActionTimeOut && AGVModel.IsWalking)
            {
                if (AGVModel.AGVStateServer.BReadOnly109 == value)
                {
                    b = true;
                    return b;
                }
                else
                {
                    AGVModel.AGVStateServer.ModbusPine.WriteSingleCoil(109, value);
                }
                Task.Delay(PineMath.MaxTime).Wait();
            }
            AGVModel.logclass.Push($"准备进料/出料,写入【{value}】");
            return b;
        }

        /// <summary>
        /// 对接设备左辊道可以出料
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public override bool W_zero110(bool value)
        {
            bool b = false;
            startime = DateTime.Now;
            if (AGVModel.AGVStateServer.ReadWrite110 != (int)PLCStateEnum.Three)
            {
                AGVModel.logclass.Push($"AGV不在自动状态");
                return b;
            }
            while (GlobalValues.isClosing && AGVActionTimeOut && AGVModel.IsWalking)
            {
                    if (AGVModel.AGVStateServer.BReadOnly110 == value )
                    {
                        b = true;
                    return b;
                }
                else
                {
                    AGVModel.AGVStateServer.ModbusPine.WriteSingleCoil(110, value);
                }
                Task.Delay(PineMath.MaxTime).Wait();
            }
            AGVModel.logclass.Push($"对接设备左辊道可以出料,写入【{value}】");
            return b;
        }

        /// <summary>
        /// 对接设备右辊道可以出料
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public override bool W_zero111(bool value)
        {
            bool b = false;
            startime = DateTime.Now;
            if (AGVModel.AGVStateServer.ReadWrite110 != (int)PLCStateEnum.Three)
            {
                AGVModel.logclass.Push($"AGV不在自动状态");
                return b;
            }
            while (GlobalValues.isClosing && AGVActionTimeOut && AGVModel.IsWalking)
            {
                if (AGVModel.AGVStateServer.BReadOnly111 == value)// 
                {
                    b = true;
                    return b;
                }
                else
                {
                    AGVModel.AGVStateServer.ModbusPine.WriteSingleCoil(111, value);
                }
                Task.Delay(PineMath.MaxTime).Wait();
            }
            AGVModel.logclass.Push($"对接设备右辊道可以出料,写入【{value}】");
            return b;
        }
        /// <summary>
        /// 对接设备左辊道出料完成
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public override bool W_zero112(bool value)
        {
            bool b = false;
            startime = DateTime.Now;
            if (AGVModel.AGVStateServer.ReadWrite110 != (int)PLCStateEnum.Three)
            {
                AGVModel.logclass.Push($"AGV不在自动状态");
                return b;
            }
            while (GlobalValues.isClosing && AGVActionTimeOut && AGVModel.IsWalking)
            {
                //if (AGVModel.AGVStateServer.BReadOnly112 == value && AGVModel.AGVStateServer.ReadWrite114 == 2)   //2
                if (AGVModel.AGVStateServer.BReadOnly112 == value)//2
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
            AGVModel.logclass.Push($"对接设备左辊道出料完成,写入【{value}】");
            return b;
        }
        /// <summary>
        /// 对接设备右辊道出料完成
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public override bool W_zero113(bool value)
        {
            bool b = false;
            startime = DateTime.Now;
            if (AGVModel.AGVStateServer.ReadWrite110 != (int)PLCStateEnum.Three)
            {
                AGVModel.logclass.Push($"AGV不在自动状态");
                return b;
            }
            while (GlobalValues.isClosing && AGVActionTimeOut && AGVModel.IsWalking)
            {
                //if (AGVModel.AGVStateServer.BReadOnly113 == value && AGVModel.AGVStateServer.ReadWrite114 == 2)//2
                    if (AGVModel.AGVStateServer.BReadOnly113 == value)//2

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
            AGVModel.logclass.Push($"对接设备右辊道出料完成,写入【{value}】");
            return b;
        }
        /// <summary>
        /// 对接设备左辊道可以进料
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public override bool W_zero114(bool value)
        {
            bool b = false;
            startime = DateTime.Now;
            if (AGVModel.AGVStateServer.ReadWrite110 != (int)PLCStateEnum.Three)
            {
                AGVModel.logclass.Push($"AGV不在自动状态");
                return b;
            }
            while (GlobalValues.isClosing && AGVActionTimeOut && AGVModel.IsWalking)
            {
                //if (AGVModel.AGVStateServer.BReadOnly114 == value && AGVModel.AGVStateServer.ReadWrite114 == 1)//写入true + 1读取进料中
                    if (AGVModel.AGVStateServer.BReadOnly114 == value )//写入true + 1读取进料中

                    {
                        b = true;
                    return b;
                }
                else
                {
                    AGVModel.AGVStateServer.ModbusPine.WriteSingleCoil(114, value);
                }
                Task.Delay(PineMath.MaxTime).Wait();
            }
            AGVModel.logclass.Push($"对接设备左辊道可以进料,写入【{value}】");
            return b;
        }
        /// <summary>
        /// 对接设备右辊道可以进料
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public override bool W_zero115(bool value)
        {
            bool b = false;
            startime = DateTime.Now;
            if (AGVModel.AGVStateServer.ReadWrite110 != (int)PLCStateEnum.Three)
            {
                AGVModel.logclass.Push($"AGV不在自动状态");
                return b;
            }
            while (GlobalValues.isClosing && AGVActionTimeOut && AGVModel.IsWalking)
            {
                //if (AGVModel.AGVStateServer.BReadOnly115 == value && AGVModel.AGVStateServer.ReadWrite114 == 1)
                    if (AGVModel.AGVStateServer.BReadOnly115 == value )

                    {
                        b = true;
                    return b;
                }
                else
                {
                    AGVModel.AGVStateServer.ModbusPine.WriteSingleCoil(115, value);
                }
                Task.Delay(PineMath.MaxTime).Wait();
            }
            AGVModel.logclass.Push($"对接设备右辊道可以进料,写入【{value}】");
            return b;
        }
        /// <summary>
        /// 左辊道对接设备所有进料完成
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public override bool W_zero116(bool value)
        {
            bool b = false;
            startime = DateTime.Now;
            if (AGVModel.AGVStateServer.ReadWrite110 != (int)PLCStateEnum.Three)
            {
                AGVModel.logclass.Push($"AGV不在自动状态");
                return b;
            }
            while (GlobalValues.isClosing && AGVActionTimeOut && AGVModel.IsWalking)
            {
                if (AGVModel.AGVStateServer.BReadOnly116 == value )
                {
                    b = true;
                    return b;
                }
                else
                {
                    AGVModel.AGVStateServer.ModbusPine.WriteSingleCoil(116, value);
                }
                Task.Delay(PineMath.MaxTime).Wait();
            }
            AGVModel.logclass.Push($"左辊道对接设备所有进料完成,写入【{value}】");
            return b;
        }

        /// <summary>
        /// 右辊道对接设备所有进料完成
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public override bool W_zero117(bool value)
        {
            bool b = false;
            startime = DateTime.Now;
            if (AGVModel.AGVStateServer.ReadWrite110 != (int)PLCStateEnum.Three)
            {
                AGVModel.logclass.Push($"AGV不在自动状态");
                return b;
            }
            while (GlobalValues.isClosing && AGVActionTimeOut && AGVModel.IsWalking)
            {

                if (AGVModel.AGVStateServer.BReadOnly117 == value)
                {
                    b = true;
                    return b;
                }
                else
                {
                    AGVModel.AGVStateServer.ModbusPine.WriteSingleCoil(117, value);
                }
                Task.Delay(PineMath.MaxTime).Wait();
            }
            AGVModel.logclass.Push($"右辊道对接设备所有进料完成,写入【{value}】");
            return b;
        }


        /// <summary>
        /// agv左辊道要进数量-写入
        /// </summary>
        /// <param name="Offset"></param>
        /// <returns></returns>
        public override bool W_four119(int Offset)
        {
            bool b = false;
            startime = DateTime.Now;
            if (AGVModel.AGVStateServer.ReadWrite110 != (int)PLCStateEnum.Three)
            {
                AGVModel.logclass.Push($"AGV不在自动状态");
                return b;
            }
            while (GlobalValues.isClosing && AGVActionTimeOut && AGVModel.IsWalking)
            {
                if (AGVModel.AGVStateServer.ReadWrite119 == Offset)
                {
                    b = true;
                    return b;
                }
                else
                {
                    //左辊道要进数量
                    AGVModel.AGVStateServer.ModbusPine.WriteUshort(119, new ushort[] { (ushort)Offset });
                }
                Task.Delay(PineMath.MaxTime).Wait();
            }
            AGVModel.logclass.Push($"左辊道要进数量，写入超时-{Offset}！");
            return b;
        }


        /// <summary>
        /// agv右辊道要进数量-写入
        /// </summary>
        /// <param name="Offset"></param>
        /// <returns></returns>
        public override bool W_four120(int Offset)
        {
            bool b = false;
            startime = DateTime.Now;
            if (AGVModel.AGVStateServer.ReadWrite110 != (int)PLCStateEnum.Three)
            {
                AGVModel.logclass.Push($"AGV不在自动状态");
                return b;
            }
            while (GlobalValues.isClosing && AGVActionTimeOut && AGVModel.IsWalking)
            {
                if (AGVModel.AGVStateServer.ReadWrite120 == Offset)
                {
                    b = true;
                    return b;
                }
                else
                {
                    //左辊道要进数量
                    AGVModel.AGVStateServer.ModbusPine.WriteUshort(120, new ushort[] { (ushort)Offset });
                }
                Task.Delay(PineMath.MaxTime).Wait();
            }
            AGVModel.logclass.Push($"右辊道要进数量，写入超时-{Offset}！");
            return b;
        }


        /// <summary>
        /// 充电推杆动作【0复位/1伸/2缩】
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public override bool W_four123(int value)
        {
            bool b = false;
            startime = DateTime.Now;
            if (AGVModel.AGVStateServer.ReadWrite110 != (int)PLCStateEnum.Three)
            {
                AGVModel.logclass.Push($"AGV不在自动状态");
                return b;
            }
            while (GlobalValues.isClosing && AGVActionTimeOut && AGVModel.IsWalking)
            {
                if (AGVModel.AGVStateServer.ReadWrite122 == value)
                {
                    if (value == 1 && AGVModel.AGVStateServer.ReadWrite115_bit7 == 1 && AGVModel.AGVStateServer.ReadWrite115_bit8 == 0)//伸出到位
                    {
                        b = true;
                        return b;
                    }
                    else if (value == 2 && AGVModel.AGVStateServer.ReadWrite115_bit7 == 0 && AGVModel.AGVStateServer.ReadWrite115_bit8 == 1)//缩回到位
                    {
                        b = true;
                        return b;
                    }
                }
                else
                {
                    AGVModel.AGVStateServer.ModbusPine.WriteUshort(122, new ushort[] { (ushort)value });
                }
                Task.Delay(PineMath.TwoTime).Wait();
            }
            AGVModel.logclass.Push($"写入充电推杆动作【0复位/1伸/2缩】-{value}");
            return b;
        }





        /// <summary>
        /// 开关门及货物进出【1开左门/2开右门/3开中间/4关左门/5关右门/6关中间/7关所有门且升阻挡】
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public override bool W_four124(int value)
        {
            bool b = false;
            startime = DateTime.Now;
            if (AGVModel.AGVStateServer.ReadWrite110 != (int)PLCStateEnum.Three)
            {
                AGVModel.logclass.Push($"AGV不在自动状态");
                return b;
            }
            while (GlobalValues.isClosing && AGVActionTimeOut && AGVModel.IsWalking)
            {
                if (AGVModel.AGVStateServer.ReadWrite123 == value)
                {
                    b = true;
                    return b;
                }
                else
                {
                    AGVModel.AGVStateServer.ModbusPine.WriteUshort(123, new ushort[] { (ushort)value });
                }
                Task.Delay(PineMath.MaxTime).Wait();
            }
            AGVModel.logclass.Push($"写入开关门及货物进出-{value}");
            return b;
        }


    
        /// <summary>
        /// 复位开关门
        /// </summary>
        /// <returns></returns>
        public override bool Reset()
        {
            bool b = false;
            startime = DateTime.Now;
            ushort value = (int)PLCActionEnum.Zero;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                if (AGVModel.AGVStateServer.ReadWrite123 != value)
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
            AGVModel.logclass.Push($"室外AGV写入复位门失败！");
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
            if (AGVModel.AGVStateServer.ReadWrite110 == (int)PLCStateEnum.Three)
            {
                if (AGVModel.AGVStateServer.ReadWrite123 != value)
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
 
        /// <summary>
        /// 人工确认按钮判断di0
        /// </summary>
        /// <returns></returns>[
        public override bool personOk()
        {
            bool b = AGVModel.AGVStateServer?.BReadOnly_DI_0 == true ? true : false;
            //AGVModel.logclass.Push($"确认按钮Di0是否触发[{b}]");
            return b;
        }
    }
}