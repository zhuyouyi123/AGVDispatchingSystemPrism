using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using ImTools;
using S7.Net;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Model
{
    /// <summary>
    /// 西门子 S7 协议实现（CommunicationType.One）。基于 S7.Net 库的 <see cref="Plc"/> 对象，通过 ISO-TCP 102 端口读写 DB 块。
    /// <para>
    /// 与配置表的关系：IP / 机架号 rack / 槽号 slot / CPU 型号 s7plctype 均取自 HardwarePLCInfo；
    /// 每个点位要读写的 DB 块号（dborarea）、块内起始字节（point）、读取长度（length）、数据类型（datatype）、位号（bitpoint）
    /// 均取自 HardwarePointInfo。
    /// </para>
    /// <para>
    /// 连接策略：不做常驻心跳，采用“用则连”——每次读写先判断 plc 是否已连接，断开就用最新配置重建对象并 Open；
    /// 建连当次不返回数据（本次读写算失败），等下一次调用再正常通讯。任何异常都会 Close 掉连接，把重连交给下一次调用。
    /// </para>
    /// </summary>
    public class PLCS7Server : PLCParentServer
    {
        /// <summary>
        /// S7 String 头部固定占 2 字节（最大长度 + 实际长度），保留常量便于对照协议。
        /// </summary>
        private const int StartLength = 2;
        /// <summary>
        /// S7.Net 的 PLC 连接对象；为 null 或 IsConnected=false 时表示需要重连。
        /// </summary>
        private Plc plc { get; set; }
        /// <summary>
        /// 构造函数：只透传 PLC 配置给基类（建日志器、初始化锁名），不建立连接。
        /// </summary>
        /// <param name="list">该 PLC 的配置实体</param>
        public PLCS7Server(HardwarePLCInfo list) : base(list)
        {
        }
        /// <summary>
        /// 读取一个点位并与期望值比较。
        /// <para>
        /// 读区域：由点位配置的 dbdatatype（S7.Net 的 DataType，如 DB/Input/Output/Memory）+ dborarea（DB 号）+ point（块内字节偏移）决定。
        /// </para>
        /// <para>
        /// 按数据类型分支：
        /// bit（Four）走单 bit 读，地址 = 字节 point、位 bitpoint（0~7），结果为 bool；
        /// 其余类型按 length 字节整块读回后用 <see cref="PLCParentServer.ByteConvertS7String(byte[])"/>（S7-string）、
        /// ByteConvertString（裸 ASCII string）、Conversion（大端 int）、bs[0]==1（bool 占 1 字节）转换。
        /// </para>
        /// <para>
        /// 失败语义：系统正在退出（isClosing=false）、连接刚重建、或抛异常时，result 为 null 或提示文本，返回 false；
        /// 正常读完则把 value 与 result 转字符串忽略大小写比较，相等才返回 true。
        /// </para>
        /// </summary>
        /// <param name="item">点位配置（DB 号、字节偏移、长度、数据类型、位号）</param>
        /// <param name="value">调用方期望值，用于比较</param>
        /// <param name="result">读回值；失败时为 null 或重连提示</param>
        /// <returns>true 表示读取成功且读回值等于期望值</returns>
        public override bool ReadValue(HardwarePointInfo item, object value, out object result)
        {
            // 同一台 PLC 串行化，避免多线程同时收发导致报文错配
            lock (lockobj)
            {
                bool b =false;
                result = null;
                try
                {
                    // 系统已请求退出（isClosing=false）时不再发起通讯，直接返回失败
                    if (!GlobalValues.isClosing) return b;
                    if (plc?.IsConnected != true)
                    {
                        // 未连接/连接已断：先释放旧对象，再用配置重建连接（机架号、槽号决定 ISO-TCP 握手寻址的 CPU）
                        Close();
                        result = "进行尝试重连！";
                        plc = new Plc((CpuType)hardwarePLCInfo.s7plctype, hardwarePLCInfo.plcip, (short)hardwarePLCInfo.rack, (short)hardwarePLCInfo.slot);
                        // 读写超时各 500ms，避免单次通讯长时间阻塞调度线程
                        plc.ReadTimeout = PineMath.MidTime;
                        plc.WriteTimeout = PineMath.MidTime;
                        plc.Open();
                        return b;
                    }
                    if (item.datatype == (int)PLCDataType.Four)
                    {
                        // bit 类型：读 DB 块中第 point 字节的第 bitpoint 位（S7 的位寻址），单 bit 读取
                        var b1 = plc.Read((DataType)item.dbdatatype, item.dborarea,
                            item.point, VarType.Bit, 1, (byte)item.bitpoint);
                        result = (bool)b1;
                    }
                    else
                    {
                        // 其他类型：一次性读回 length 个字节，再按数据类型本地解析
                        var bs = plc.ReadBytes((DataType)item.dbdatatype, item.dborarea,
                                 item.point, item.length);
                        switch (item.datatype)
                        {
                            case (int)PLCDataType.One:
                                // S7-string：带 2 字节头（最大长度/实际长度）的字符串
                                result = ByteConvertS7String(bs);
                                break;
                            case (int)PLCDataType.Two:
                                // string：裸 ASCII 字节，无头部
                                result = ByteConvertString(bs);
                                break;
                            case (int)PLCDataType.Three:
                                // int：S7 为大端 2 字节整数
                                result = Conversion(bs);
                                break;
                            case (int)PLCDataType.Five:
                                // bool：只读 1 字节，值为 1 视为 true
                                result = bs[0] == 1;
                                break;
                            default:
                                break;
                        }
                    }
                }
                catch (Exception ex)
                {
                    // 任何异常都判定连接已坏，关闭连接等待下次调用重连
                    LogClass.Push($"方法ReadValue读取值-{value} 报错：{ex.Message}");
                    Close();
                    return b;
                }
                // 核心语义：返回值表示“读回值是否等于期望值”，而非通讯是否成功
                var result1 = $"{value}";
                var result2 = $"{result}";
                b = result1.ToLower() == result2.ToLower();
                // 最小 10ms 间隔，降低对 PLC 的请求频率，防止通讯口拥塞
                Task.Delay(PineMath.MinMinTime).Wait();
                return b;
            }
        }
        /// <summary>
        /// 查询 S7 连接状态。
        /// </summary>
        /// <returns>true 表示 Plc 对象存在且 IsConnected 为真</returns>
        public override bool Connected()
        {
            return plc?.IsConnected == true ? true : false;
        }
        /// <summary>
        /// 关闭 S7 连接并置空对象，使下一次读写必然走重连分支。
        /// </summary>
        public override void Close()
        {
            plc?.Close();
            plc = null;
        }
        /// <summary>
        /// 向一个点位写入值。
        /// <para>
        /// 写区域与读一致：DataType（dbdatatype）+ DB 号（dborarea）+ 字节偏移（point）。
        /// 按数据类型分支：S7-string 用 2 字节头 + ASCII 正文整块写；string 写裸 ASCII；
        /// int 校验为整数后写大端 2 字节；bit 用 WriteBit 写单个位；bool 写 1 个字节（0/1）。
        /// 值转换失败（如 int 点位传了非数字）时静默跳过，不写 PLC。
        /// </para>
        /// <para>
        /// 失败语义：方法无返回值，异常只记日志并关闭连接，由下一次调用重连；连接刚重建的本次写入被丢弃。
        /// </para>
        /// </summary>
        /// <param name="hardwarePointInfo">点位配置</param>
        /// <param name="objvalue">待写入的值，内部统一转字符串后按类型解析</param>
        public override void WriteValue(HardwarePointInfo hardwarePointInfo, object objvalue)
        {
            // 写同样需要与读串行，保证报文不会交叉
            lock (lockobj)
            {
                string value = $"{objvalue}";
                try
                {
                    if (!GlobalValues.isClosing) return;
                    if (plc?.IsConnected != true)
                    {

                        // 未连接则先建连，本次写入放弃，等下一轮业务重试
                        Close();
                        LogClass.Push($"进行尝试重连！");
                        plc = new Plc((CpuType)hardwarePLCInfo.s7plctype, hardwarePLCInfo.plcip, (short)hardwarePLCInfo.rack, (short)hardwarePLCInfo.slot);
                        plc.Open();
                        return;
                    }
                    switch (hardwarePointInfo.datatype)
                    {
                        case (int)PLCDataType.One:
                            // S7-string：整块覆盖写，长度按点位配置，未用到的字符补 0
                            var bs1 = WriteS7String(value, hardwarePointInfo.length);
                            plc.WriteBytes((DataType)hardwarePointInfo.dbdatatype, hardwarePointInfo.dborarea, hardwarePointInfo.point, bs1);
                            break;
                        case (int)PLCDataType.Two:
                            // string：裸 ASCII 写入，字节数由字符串长度决定
                            var bs2 = WriteString(value);
                            plc.WriteBytes((DataType)hardwarePointInfo.dbdatatype, hardwarePointInfo.dborarea, hardwarePointInfo.point, bs2);
                            break;
                        case (int)PLCDataType.Three:
                            // int：解析失败则不写，避免把 0 覆盖到现场数据上
                            if (int.TryParse(value, out int ivalue))
                            {
                                var bs3 = WriteInt(ivalue);
                                plc.WriteBytes((DataType)hardwarePointInfo.dbdatatype, hardwarePointInfo.dborarea, hardwarePointInfo.point, bs3);
                            }
                            break;
                        case (int)PLCDataType.Four:
                            // bit：只改指定的那一位，不影响同字节的其他位（由 S7 协议保证）
                            if (bool.TryParse(value, out bool bvalue))
                            {
                                plc.WriteBit((DataType)hardwarePointInfo.dbdatatype, hardwarePointInfo.dborarea, hardwarePointInfo.point,
                                    hardwarePointInfo.bitpoint, bvalue);
                            }
                            break;
                        case (int)PLCDataType.Five:
                            // bool：占 1 字节，true=1 / false=0
                            if (Byte.TryParse(value, out byte byvalue))
                            {
                                var bs5 = new byte[] { byvalue };
                                plc.WriteBytes((DataType)hardwarePointInfo.dbdatatype, hardwarePointInfo.dborarea, hardwarePointInfo.point, bs5);
                            }
                            break;
                        default:
                            break;
                    }
                }
                catch (Exception ex)
                {
                    LogClass.Push($"方法WriteValue写入值-{value} 报错：{ex.Message}");
                    Close();
                }
                // 写入后固定等待 10ms，给 PLC 扫描周期留出反映时间，也限制写入频率
                Task.Delay(PineMath.MinMinTime).Wait();
                return;
            }
        }
    }
}
