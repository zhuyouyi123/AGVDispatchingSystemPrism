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
    /// 双举升AGV（对应 AGVTypeEnum.DualLiftAGV = 8）。
    /// 专有能力：除按高度举升外，还能左右偏移（Deviation）、调整宽度（AdjustWidth）以对准卷筒；
    /// 前后左右四路雷达可独立开关，前后相机可做自动定位；支持取放料告知（IsTake）与设备类型下发。
    /// 点位约定：109=运行中反馈、110=工作模式(3 自动)、114=当前高度回读、115=宽度回读、116=偏移回读、
    /// 119=目标高度、120=目标宽度、121=目标偏移、122=设备类型、123=动作码(0 复位/1 举升/2 偏移/3、4 相机定位)。
    /// 典型场景：卷筒类货物在产线两侧的精确对接（屏幕侧/屏幕对面侧）。
    /// </summary>
    public class DualLiftClass : AGVSuperClass
    {
        /// <summary>
        /// 构造函数：绑定双举升 AGV 的模型实例
        /// </summary>
        /// <param name="aGVModel">AGV 运行模型</param>
        public DualLiftClass(AGVModel aGVModel) : base(aGVModel)
        {
        }
        /// <summary>
        /// 校验当前高度：直接比较 114 号当前高度回读与期望高度是否相等，不做误差带处理。
        /// </summary>
        /// <param name="height">期望高度值</param>
        /// <param name="isLift">举升状态（本车型未使用）</param>
        /// <returns>true=114 号回读等于期望高度；false=不相等</returns>
        public override bool IsForkLift(float height, bool isLift)
        {
            return AGVModel.AGVStateServer.ReadWrite114 == height;
        }
        /// <summary>
        /// 高度举升：先复位（123→0），再在自动模式下写目标高度到 119，最后写动作码 1 启动举升，
        /// 以 123=1、114=目标高度、109=1（运行中）三条同时满足作为到位判据。
        /// </summary>
        /// <param name="height">目标举升高度</param>
        /// <param name="isLift">true=举升，false=下降（本车型按高度定位，未区分方向）</param>
        /// <returns>true=举升到位；false=复位失败或举升超时</returns>
        public override bool ForkLift(float height, bool isLift)
        {
            bool b = false;
            startime = DateTime.Now;
            // 第一步：复位动作码（123→0），避免沿用车上的旧指令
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
                // 必须处于自动模式（110==3）才允许下发
                if (AGVModel.AGVStateServer.ReadWrite110 ==(int)PLCStateEnum.Three)
                {
                    if(AGVModel.AGVStateServer.ReadWrite123 == (int)PLCActionEnum.Zero)
                    {
                        // 目标高度未写入则先写 119 号高度寄存器
                        if(AGVModel.AGVStateServer.ReadWrite120 == height)
                        {
                            // 动作码 1=举升，写完稍等让 PLC 接收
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
                        // 到位判据：动作码仍为 1 且当前高度 114 等于目标、且 109 反馈运行中
                        if(AGVModel.AGVStateServer.ReadWrite123 == (int)PLCActionEnum.One && AGVModel.AGVStateServer.ReadWrite114 == height&& AGVModel.AGVStateServer.ReadWrite109==1)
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
        /// 先验证高度再举升：先要求 114 号回读等于前置高度，再执行 ForkLift。
        /// </summary>
        /// <param name="frontheight">动作前必须达到的前置高度</param>
        /// <param name="height">举升目标高度</param>
        /// <param name="isLift">true=举升，false=下降</param>
        /// <returns>true=前置高度一致且举升到位；false=前置高度不一致或举升超时</returns>
        public override bool IsHeightForkLift(float frontheight, float height, bool isLift)
        {
            bool b = false;
            // 前置高度校验：不相等直接退出，不动作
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
        /// 左右偏移：先复位，再写偏移量到 121（同时把宽度 120 清 0），写动作码 2 启动，
        /// 以 123=2、116 号偏移回读等于目标、109=1 作为到位判据。
        /// </summary>
        /// <param name="Offset">目标左右偏移量</param>
        /// <returns>true=偏移到位；false=复位失败或偏移超时</returns>
        public override bool Deviation(int Offset)
        {
            bool b = false;
            startime = DateTime.Now;
            // 先复位动作码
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
                // 自动模式下才下发
                if (AGVModel.AGVStateServer.ReadWrite110 == (int)PLCStateEnum.Three)
                {
                    if (AGVModel.AGVStateServer.ReadWrite123 == (int)PLCActionEnum.Zero)
                    {
                        // 偏移量已写入且当前无宽度要求时，下发动作码 2 启动偏移
                        if (AGVModel.AGVStateServer.ReadWrite122 == Offset&& AGVModel.AGVStateServer.ReadWrite121==0)
                        {
                            AGVModel.AGVStateServer.ModbusPine.WriteUshort(123, new ushort[] { (int)PLCActionEnum.Two });
                            Task.Delay(PineMath.MaxMaxTime).Wait();
                        }
                        else
                        {
                            //偏移值
                            AGVModel.AGVStateServer.ModbusPine.WriteUshort(121, new ushort[] { (ushort)Offset });
                            //宽度值
                            AGVModel.AGVStateServer.ModbusPine.WriteUshort(120, new ushort[] {0});
                        }
                    }
                    else
                    {
                        // 到位判据：动作码为 2 且 116 号偏移回读等于目标、109 反馈运行中
                        if (AGVModel.AGVStateServer.ReadWrite123 == (int)PLCActionEnum.Two && AGVModel.AGVStateServer.ReadWrite116 == Offset && AGVModel.AGVStateServer.ReadWrite109 == 1)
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
        /// 负数转写入数据：把 int 拆成"高 16 位 + 低 16 位"两个 ushort，
        /// 负数按补码原样拆分，交由 PLC 按 32 位有符号数解读。
        /// </summary>
        /// <param name="number">待写入的整数（可为负）</param>
        /// <returns>长度为 2 的 ushort 数组：[高字, 低字]</returns>
        ushort[] CalculateComplement(int number)
        {
            if (number < 0)
            {
                // 负数转 ulong 即得到 64 位补码，再按高低 16 位拆开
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
        /// 读取数据转负数：把 PLC 回读的 [高字, 低字] 拼回 32 位整数，按有符号解释（unchecked 保留补码语义）。
        /// </summary>
        /// <param name="complement">PLC 回读的两个 ushort</param>
        /// <returns>还原后的有符号整数</returns>
        int ConvertComplementToNumber(ushort[] complement)
        {
            ulong ulongValue = (ulong)complement[0] << 16 | complement[1];
            return unchecked((int)ulongValue);
        }
        #endregion

        #region 调整宽度
        /// <summary>
        /// 调整宽度：先复位，再把目标宽度写 120，写动作码 2 启动，
        /// 以 123=2、115 号宽度回读等于目标、109=1 作为到位判据。
        /// </summary>
        /// <param name="Offset">目标宽度值</param>
        /// <returns>true=调宽到位；false=复位失败或调宽超时</returns>
        public override bool AdjustWidth(int Offset)
        {
            bool b = false;
            startime = DateTime.Now;
            // 先复位动作码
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
                // 自动模式下才下发
                if (AGVModel.AGVStateServer.ReadWrite110 == (int)PLCStateEnum.Three)
                {
                    if (AGVModel.AGVStateServer.ReadWrite123 == (int)PLCActionEnum.Zero)
                    {
                        // 宽度值已写入则下发动作码 2 启动调宽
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
                        // 到位判据：动作码为 2 且 115 号宽度回读等于目标、109 反馈运行中
                        if (AGVModel.AGVStateServer.ReadWrite123 == (int)PLCActionEnum.Two && AGVModel.AGVStateServer.ReadWrite115 == Offset && AGVModel.AGVStateServer.ReadWrite109 == 1)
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

        /// <summary>
        /// 满料轴取料告知：把取料标识写 118，直到 119 号回读等于该标识；
        /// Offset 为 1 通常表示有料/可取的满料卷轴。
        /// </summary>
        /// <param name="Offset">取放料标识</param>
        /// <returns>true=119 号回读等于标识；false=超时</returns>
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
        #region 打开相机自动定位
        /// <summary>
        /// 打开前（屏幕侧）相机自动定位：下发动作码 3，等 123=3 且 109=1 确认执行
        /// </summary>
        /// <returns>true=定位完成；false=超时</returns>
        public override bool OpenFrontCamera()
        {
            return OpenCamera(PLCActionEnum.Three,"执行屏幕侧相机自动定位");
        }

        /// <summary>
        /// 打开后（屏幕对面侧）相机自动定位：下发动作码 4，等 123=4 且 109=1 确认执行
        /// </summary>
        /// <returns>true=定位完成；false=超时</returns>
        public override bool OpenBackCamera()
        {
            return OpenCamera(PLCActionEnum.Four, "执行屏幕对面侧相机自动定位");
        }

        /// <summary>
        /// 相机自动定位的公共实现：自动模式下把动作码写 123，回读 123 等于该码且 109=1 视为完成。
        /// </summary>
        /// <param name="pLCActionEnum">定位动作码（3=屏幕侧，4=对面侧）</param>
        /// <param name="msg">写日志用的动作描述</param>
        /// <returns>true=定位执行完成；false=超时</returns>
        private bool OpenCamera(PLCActionEnum pLCActionEnum,string msg)
        {
            bool b = false;
            startime = DateTime.Now;
    
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                if (AGVModel.AGVStateServer.ReadWrite110 == (int)PLCStateEnum.Three)
                {
                    if (AGVModel.AGVStateServer.ReadWrite123 != (int)pLCActionEnum)
                    {
                        AGVModel.AGVStateServer.ModbusPine.WriteUshort(123, new ushort[] { (ushort)pLCActionEnum });
                        Task.Delay(PineMath.MaxMaxTime).Wait();
                    }
                    else
                    {
                        if (AGVModel.AGVStateServer.ReadWrite123 == (int)pLCActionEnum && AGVModel.AGVStateServer.ReadWrite109 == 1)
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
        /// 打开或关闭前雷达-空卷轴：写 112 号线圈，等 113 号回读等于目标电平
        /// </summary>
        /// <param name="value">true=打开，false=关闭</param>
        /// <returns>true=回读已生效；false=超时</returns>
        public override bool OpenOrCloseFront(bool value)
        {
            bool b = false;
            startime = DateTime.Now;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                if( AGVModel.AGVStateServer.BReadOnly113 == value)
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
            AGVModel.logclass.Push($"双举升AGV打开或关闭前雷达失败-{value}！");
            return b;

        }
        /// <summary>
        /// 打开或关闭后雷达-满料卷：写 113 号线圈，等 114 号回读等于目标电平
        /// </summary>
        /// <param name="value">true=打开，false=关闭</param>
        /// <returns>true=回读已生效；false=超时</returns>
        public override bool OpenOrCloseBck(bool value)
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
            AGVModel.logclass.Push($"双举升AGV打开或关闭后雷达失败-{value}！");
            return b;
        }
        /// <summary>
        /// 打开或关闭左右雷达1：写 114 号线圈，等 115 号回读等于目标电平
        /// </summary>
        /// <param name="value">true=打开，false=关闭</param>
        /// <returns>true=回读已生效；false=超时</returns>
        public override bool OpenOrCloseLeftRight01(bool value)
        {
            bool b = false;
            startime = DateTime.Now;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                if (AGVModel.AGVStateServer.BReadOnly115 == value)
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
            AGVModel.logclass.Push($"双举升AGV打开或关闭左右雷达1失败-{value}！");
            return b;
        }
        /// <summary>
        /// 打开或关闭左右雷达2：写 115 号线圈，等 116 号回读等于目标电平
        /// </summary>
        /// <param name="value">true=打开，false=关闭</param>
        /// <returns>true=回读已生效；false=超时</returns>
        public override bool OpenOrCloseLeftRight02(bool value)
        {
            bool b = false;
            startime = DateTime.Now;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                if (AGVModel.AGVStateServer.BReadOnly116 == value)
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
            AGVModel.logclass.Push($"双举升AGV打开或关闭左右雷达2失败-{value}！");
            return b;
        }
        /// <summary>
        /// 检测信号1+是否取放好-空卷轴：直接比对 122 号只读点与期望状态（单次读取，不重试）
        /// </summary>
        /// <param name="isExist">期望有货(true)/无货(false)</param>
        /// <returns>true=122 号回读等于期望；false=不一致</returns>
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
        /// 检测信号2+是否取放好-满料卷：直接比对 123 号只读点与期望状态（单次读取，不重试）
        /// </summary>
        /// <param name="isExist">期望有货(true)/无货(false)</param>
        /// <returns>true=123 号回读等于期望；false=不一致</returns>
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
        //public override bool PutAway(int isExist)
        //{
        //    bool b = false;
        //    if (AGVModel.AGVStateServer.ReadWrite112 == isExist)
        //    {
        //        b = true;
        //    }
        //    AGVModel.logclass.Push($"双举升AGV放好-【{AGVModel.AGVStateServer.ReadWrite112}】-【{b}】");
        //    return b;
        //}  

        /// <summary>
        /// 写入设备类型：把设备类型编码写 122 号寄存器，等 123 号回读等于该编码
        /// </summary>
        /// <param name="value">设备类型编码</param>
        /// <returns>true=123 号回读等于写入值；false=超时</returns>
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
        /// 复位：把动作码寄存器 123 写回 0，回读为 0 即成功
        /// </summary>
        /// <returns>true=123 号回读为 0；false=复位超时</returns>
        public override bool Reset()
        {
            bool b = false;
            startime = DateTime.Now;
            ushort value = (int)PLCActionEnum.Zero;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                if(AGVModel.AGVStateServer.ReadWrite123 != value)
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
        /// 复位动作指令：在自动模式下把动作码写入 123 号寄存器，
        /// 回读已等于目标码则返回 true（不做轮询，由调用方循环重试）。
        /// </summary>
        /// <param name="pLCActionEnum">要下发的动作码</param>
        /// <returns>true=123 号已等于该动作码；false=非自动模式或尚未写入成功</returns>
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
    }
}
