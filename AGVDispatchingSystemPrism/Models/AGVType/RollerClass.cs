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
    /// 辊筒AGV（对应 AGVTypeEnum.RollerAGV = 1）。
    /// 专有能力：与输送线/对接设备做辊道握手，左/右两侧辊道可独立进料、出料，
    /// 支持数量下发（119/120）、充电推杆（122）、开关门及货物进出（123）。
    /// 典型场景：仓库与产线之间的卷料/箱体转运，AGV 靠站后与 PLC 互锁完成进出料。
    /// 所有动作都要求 AGV 处于自动状态（ReadWrite110 == PLCStateEnum.Three）。
    /// </summary>
    public class RollerClass : AGVSuperClass
    {
        /// <summary>
        /// 构造函数：绑定辊筒 AGV 的模型实例
        /// </summary>
        /// <param name="aGVModel">AGV 运行模型</param>
        public RollerClass(AGVModel aGVModel) : base(aGVModel)
        {
        }

        /// <summary>
        /// 通用步骤，做任务之前都需要写入true  
        /// </summary>
        /// <param name="value">写入 109 号点位的电平（中转输送线准备信号）</param>
        /// <returns>true=109 号点位回读与写入一致；false=AGV 不在自动或等待超时</returns>
        public override bool W_zero109(bool value)
        {
            bool b = false;
            startime = DateTime.Now;
            // ReadWrite110 是 AGV 工作模式寄存器，等于 3（自动）才允许动作
            if (AGVModel.AGVStateServer.ReadWrite110 != (int)PLCStateEnum.Three)
            {
                AGVModel.logclass.Push($"AGV不在自动状态");
                return b;
            }
            // 轮询：先读回读值，一致即成功；否则持续写线圈 109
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
        /// 对接设备左辊道可以出料：写 110 号线圈并等待 110 号回读一致
        /// </summary>
        /// <param name="value">true=告知 PLC 左辊道可出料</param>
        /// <returns>true=回读一致；false=不在自动或超时</returns>
        public override bool W_zero110(bool value)
        {
            bool b = false;
            startime = DateTime.Now;
            // 非自动模式直接拒绝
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
        /// 对接设备右辊道可以出料：写 111 号线圈并等待回读一致
        /// </summary>
        /// <param name="value">true=告知 PLC 右辊道可出料</param>
        /// <returns>true=回读一致；false=不在自动或超时</returns>
        public override bool W_zero111(bool value)
        {
            bool b = false;
            startime = DateTime.Now;
            // 非自动模式直接拒绝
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
        /// 对接设备左辊道出料完成：写 112 号线圈并等待回读一致
        /// </summary>
        /// <param name="value">true=告知 PLC 左辊道出料完成</param>
        /// <returns>true=回读一致；false=不在自动或超时</returns>
        public override bool W_zero112(bool value)
        {
            bool b = false;
            startime = DateTime.Now;
            // 非自动模式直接拒绝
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
        /// 对接设备右辊道出料完成：写 113 号线圈并等待回读一致
        /// </summary>
        /// <param name="value">true=告知 PLC 右辊道出料完成</param>
        /// <returns>true=回读一致；false=不在自动或超时</returns>
        public override bool W_zero113(bool value)
        {
            bool b = false;
            startime = DateTime.Now;
            // 非自动模式直接拒绝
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
        /// 对接设备左辊道可以进料：写 114 号点位并等待回读一致
        /// </summary>
        /// <param name="value">true=告知 PLC 左辊道可进料</param>
        /// <returns>true=回读一致；false=不在自动或超时</returns>
        public override bool W_zero114(bool value)
        {
            bool b = false;
            startime = DateTime.Now;
            // 非自动模式直接拒绝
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
        /// 对接设备右辊道可以进料：写 115 号点位并等待回读一致
        /// </summary>
        /// <param name="value">true=告知 PLC 右辊道可进料</param>
        /// <returns>true=回读一致；false=不在自动或超时</returns>
        public override bool W_zero115(bool value)
        {
            bool b = false;
            startime = DateTime.Now;
            // 非自动模式直接拒绝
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
        /// 左辊道对接设备所有进料完成：写 116 号线圈并等待回读一致
        /// </summary>
        /// <param name="value">true=告知 PLC 左辊道全部进料完成</param>
        /// <returns>true=回读一致；false=不在自动或超时</returns>
        public override bool W_zero116(bool value)
        {
            bool b = false;
            startime = DateTime.Now;
            // 非自动模式直接拒绝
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
        /// 右辊道对接设备所有进料完成：写 117 号线圈并等待回读一致
        /// </summary>
        /// <param name="value">true=告知 PLC 右辊道全部进料完成</param>
        /// <returns>true=回读一致；false=不在自动或超时</returns>
        public override bool W_zero117(bool value)
        {
            bool b = false;
            startime = DateTime.Now;
            // 非自动模式直接拒绝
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
        /// agv左辊道要进数量-写入：把数量写到 119 号寄存器，回读一致即成功
        /// </summary>
        /// <param name="Offset">左辊道要进的货物数量</param>
        /// <returns>true=119 号寄存器回读等于写入值；false=不在自动或超时</returns>
        public override bool W_four119(int Offset)
        {
            bool b = false;
            startime = DateTime.Now;
            // 非自动模式直接拒绝
            if (AGVModel.AGVStateServer.ReadWrite110 != (int)PLCStateEnum.Three)
            {
                AGVModel.logclass.Push($"AGV不在自动状态");
                return b;
            }
            while (GlobalValues.isClosing && AGVActionTimeOut && AGVModel.IsWalking)
            {
                // 回读 119 号寄存器，与目标数量一致即完成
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
        /// agv右辊道要进数量-写入：把数量写到 120 号寄存器，回读一致即成功
        /// </summary>
        /// <param name="Offset">右辊道要进的货物数量</param>
        /// <returns>true=120 号寄存器回读等于写入值；false=不在自动或超时</returns>
        public override bool W_four120(int Offset)
        {
            bool b = false;
            startime = DateTime.Now;
            // 非自动模式直接拒绝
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
        /// 充电推杆动作并校验到位【0复位/1伸/2缩】：
        /// 指令写 122 号寄存器，回读 122 一致后再用 115 的 bit7/bit8 判断伸出/缩回到位。
        /// </summary>
        /// <param name="value">0=复位，1=伸出，2=缩回</param>
        /// <returns>true=指令回读一致且对应到位限位有效；false=不在自动或超时</returns>
        public override bool W_four123(int value)
        {
            bool b = false;
            startime = DateTime.Now;
            // 非自动模式直接拒绝
            if (AGVModel.AGVStateServer.ReadWrite110 != (int)PLCStateEnum.Three)
            {
                AGVModel.logclass.Push($"AGV不在自动状态");
                return b;
            }
            // 往复轮询：先确认指令被 PLC 接收，再等待机械限位到位
            while (GlobalValues.isClosing && AGVActionTimeOut && AGVModel.IsWalking)
            {
                if (AGVModel.AGVStateServer.ReadWrite122 == value)
                {
                    // bit7=1 且 bit8=0 表示推杆伸出到位
                    if (value == 1 && AGVModel.AGVStateServer.ReadWrite115_bit7 == 1 && AGVModel.AGVStateServer.ReadWrite115_bit8 == 0)//伸出到位
                    {
                        b = true;
                        return b;
                    }
                    // bit7=0 且 bit8=1 表示推杆缩回到位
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
        /// 开关门及货物进出【1开左门/2开右门/3开中间/4关左门/5关右门/6关中间/7关所有门且升阻挡】：
        /// 指令写 123 号寄存器，回读 123 与指令一致即完成。
        /// </summary>
        /// <param name="value">门控动作码，取值 1~7</param>
        /// <returns>true=123 号寄存器回读等于指令；false=不在自动或超时</returns>
        public override bool W_four124(int value)
        {
            bool b = false;
            startime = DateTime.Now;
            // 非自动模式直接拒绝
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
        /// 复位开关门：把 123 号门控寄存器写回 0（PLCActionEnum.Zero），回读为 0 即成功
        /// </summary>
        /// <returns>true=123 号寄存器回读为 0；false=复位超时</returns>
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
        /// 复位动作指令：自动模式下把 123 号门控寄存器写成指定动作码，
        /// 回读已等于目标值则返回 true（不做轮询，由调用方循环）。
        /// </summary>
        /// <param name="pLCActionEnum">要下发的动作码</param>
        /// <returns>true=123 号寄存器已等于该动作码；false=非自动模式或尚未写入成功</returns>
        private bool IssueInstructions(PLCActionEnum pLCActionEnum)
        {
            bool b = false;
            ushort value = (ushort)pLCActionEnum;
            // 只有自动模式才允许下发动作指令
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
        /// 人工确认按钮判断di0：读 DI0 电平，高电平表示现场已人工确认
        /// </summary>
        /// <returns>true=DI0 已触发；false=未触发</returns>
        public override bool personOk()
        {
            bool b = AGVModel.AGVStateServer?.BReadOnly_DI_0 == true ? true : false;
            //AGVModel.logclass.Push($"确认按钮Di0是否触发[{b}]");
            return b;
        }
    }
}