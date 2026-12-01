using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using S7.Net.Types;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static MCProtocol.Mitsubishi;

namespace AGVDispatchingSystemPrism.Model
{
    /// <summary>
    /// MC 协议实现之一（CommunicationType.Three）。与 <see cref="PLCJMCServer"/> 共用 MCProtocol 库的
    /// <see cref="McProtocolTcp"/>，帧类型同样由 hardwarePLCInfo.mctype 决定。
    /// <para>
    /// 与配置表的关系：IP / 端口 / MC 帧类型取自 HardwarePLCInfo；软元件类型取 HardwarePointInfo.mcarea
    /// （MCDeviceType：M=内部继电器 144、L 数据寄存器 146、D 数据寄存器 168），起始软元件号取 point，
    /// 数量取 length，数据类型取 datatype，位号取 bitpoint。
    /// </para>
    /// <para>
    /// 与 PLCJMCServer 的关键差异：本类直接把 point 当作协议中的连续软元件号，不做“/100*16”的十进制转 16 进位换算，
    /// 适用于软元件号本身就按协议连续编号的 PLC。
    /// </para>
    /// </summary>
    public class PLCSMCServer : PLCParentServer
    {
        /// <summary>
        /// S7 String 头部固定占 2 字节，字符串编解码约定与其它协议保持一致。
        /// </summary>
        private const int StartLength = 2;
        /// <summary>
        /// MC TCP 客户端；为 null 或 Connected=false 时需要重建。
        /// </summary>
        McProtocolTcp mcProtocolTcp { get; set; }
        /// <summary>
        /// 构造函数：只透传配置给基类，不建立连接。
        /// </summary>
        /// <param name="list">该 PLC 的配置实体</param>
        public PLCSMCServer(HardwarePLCInfo list) : base(list)
        {

        }

        /// <summary>
        /// 读取一个点位并与期望值比较。
        /// <para>
        /// 读区域：按 mcarea 指定软元件类型，起始软元件号直接取 point，数量取 length。
        /// 先用 ReadDeviceBlock 按“字”批量读，再按 datatype 转换：S7-string/string 走字节数组转字符串；
        /// int 取 bs[0]；bit 取第 bitpoint 个字是否非 0；bool 用 GetBitDevice 按“位”读取后判断第 0 位是否为 1。
        /// </para>
        /// <para>
        /// 失败语义：系统退出中、连接刚重建、或异常时 result 为 null/提示文本并返回 false；
        /// 正常读完把 value 与 result 转字符串忽略大小写比较，相等返回 true。
        /// </para>
        /// </summary>
        /// <param name="item">点位配置（软元件类型、起始号、数量、数据类型、位号）</param>
        /// <param name="value">调用方期望值</param>
        /// <param name="result">读回值；失败时为 null 或重连提示</param>
        /// <returns>true 表示读取成功且读回值等于期望值</returns>
        public override bool ReadValue(HardwarePointInfo item, object value, out object result)
        {
            // 同一台 PLC 串行收发，避免 MC 报文应答错配
            lock (lockobj)
            {
                bool b = false;
                result = null;
                try
                {
                    // 系统已请求退出时不再通讯
                    if (!GlobalValues.isClosing) return b;
                    if (!Connected())
                    {
                        // 重连当次不读数据，返回失败交由下一轮业务重试
                        Close();
                        result = "进行尝试重连！";
                        mcProtocolTcp = new McProtocolTcp(hardwarePLCInfo.plcip, hardwarePLCInfo.plcport, (McFrame)hardwarePLCInfo.mctype);
                        mcProtocolTcp.Open().GetAwaiter().GetResult();
                        return b;
                    }
                    // oData 接收按字读回的数据；bs 接收同一批数据的字节视图
                    int[] oData = new int[item.length];
                    var bs = mcProtocolTcp.ReadDeviceBlock((PlcDeviceType)item.mcarea, item.point, item.length, oData).GetAwaiter().GetResult();
                    switch (item.datatype)
                    {
                        case (int)PLCDataType.One:
                            // S7-string：带 2 字节头（最大长度/实际长度）
                            result = ByteConvertS7String(bs);
                            break;
                        case (int)PLCDataType.Two:
                            // string：裸 ASCII 字节
                            result = ByteConvertString(bs);
                            break;
                        case (int)PLCDataType.Three:
                            // int：取第一个字的低字节
                            result = bs[0];
                            break;
                        case (int)PLCDataType.Four:
                            // bit：按字取位，oData[bitpoint] 非 0 即视为 true
                            result = oData[item.bitpoint] > 0;
                            break;
                        case (int)PLCDataType.Five:
                            // bool：改用按位读取（GetBitDevice），取第 0 位，1 为 true
                            mcProtocolTcp.GetBitDevice((PlcDeviceType)item.mcarea, item.point, item.length, oData).GetAwaiter().GetResult();
                            result = oData[0] == 1;
                            break;
                        default:
                            break;
                    }
                }
                catch (Exception ex)
                {
                    // 异常视为连接失效，关闭等待下次重建
                    LogClass.Push($"方法ReadValue读取值-{value} 报错：{ex.Message}");
                    Close();
                    return b;
                }
                // 返回值语义：读回值是否等于期望值
                var result1 = $"{value}";
                var result2 = $"{result}";
                b = result1.ToLower() == result2.ToLower();
                // 10ms 节流，控制对 PLC 的请求频率
                Task.Delay(PineMath.MinMinTime).Wait();
                return b;
            }
        }
        /// <summary>
        /// 查询 MC TCP 连接状态。
        /// </summary>
        /// <returns>true 表示客户端存在且 Connected 为真</returns>
        public override bool Connected()
        {
            return mcProtocolTcp?.Connected == true ? true : false;
        }
        /// <summary>
        /// 关闭并释放 MC TCP 客户端，置空引用，使下一次读写触发重连。
        /// </summary>
        public override async void Close()
        {
            try
            {
                mcProtocolTcp?.Close();
                mcProtocolTcp?.Dispose();
                mcProtocolTcp = null;
            }
            catch (Exception ex)
            {
                LogClass.Push($"关闭报错：{ex.Message}!");
            }
        }
        /// <summary>
        /// 向一个点位写入值。
        /// <para>
        /// 写区域：mcarea 指定软元件类型，起始软元件号直接取 point（基恩士无需三菱的十六进位换算）。
        /// 按 datatype 分支：S7-string 写带 2 字节头的定长 ASCII；string 写裸 ASCII；int 写 1 个字；
        /// bit 把 true/false 转 1/0 后按字写入；bool 用 SetBitDevice 按“位”写入（第 0 位生效）。
        /// 值解析失败时静默跳过，不写 PLC。
        /// </para>
        /// <para>
        /// 失败语义：方法无返回值；连接刚重建时本次写入被丢弃，异常只记日志并关闭连接。
        /// </para>
        /// </summary>
        /// <param name="hardwarePointInfo">点位配置</param>
        /// <param name="objvalue">待写入的值</param>
        public override void WriteValue(HardwarePointInfo hardwarePointInfo, object objvalue)
        {
            lock (lockobj)
            {
                string value = $"{objvalue}";
                try
                {
                    // 系统已请求退出时不再通讯
                    if (!GlobalValues.isClosing) return;
                    if (!Connected())
                    {
                        // 重连当次放弃写入，交由下一轮业务重试
                        Close();
                        LogClass.Push($"进行尝试重连！");
                        mcProtocolTcp = new McProtocolTcp(hardwarePLCInfo.plcip, hardwarePLCInfo.plcport, (McFrame)hardwarePLCInfo.mctype);
                        mcProtocolTcp.Open().GetAwaiter().GetResult();
                        return;
                    }
                    switch (hardwarePointInfo.datatype)
                    {
                        case (int)PLCDataType.One:
                            // S7-string：整块覆盖写 length 个字，尾部补 0
                            var bs1 = WriteS7String(value, hardwarePointInfo.length);
                            mcProtocolTcp.WriteDeviceBlock((PlcDeviceType)hardwarePointInfo.mcarea, hardwarePointInfo.point,
                                   hardwarePointInfo.length, bs1).GetAwaiter().GetResult();
                            break;
                        case (int)PLCDataType.Two:
                            // string：裸 ASCII 写入
                            var bs2 = WriteString(value);
                            mcProtocolTcp.WriteDeviceBlock((PlcDeviceType)hardwarePointInfo.mcarea, hardwarePointInfo.point,
                                    hardwarePointInfo.length, bs2).GetAwaiter().GetResult();
                            break;
                        case (int)PLCDataType.Three:
                            // int：写 1 个字，长度按点位配置
                            if (int.TryParse(value, out int ivalue))
                            {
                                int[] bs3 = new int[1] { ivalue };
                                mcProtocolTcp.WriteDeviceBlock((PlcDeviceType)hardwarePointInfo.mcarea, hardwarePointInfo.point,
                                    hardwarePointInfo.length, bs3).GetAwaiter().GetResult();
                            }
                            break;
                        case (int)PLCDataType.Four:
                            // bit：按字写 1/0，表示该软元件字的位状态
                            if (bool.TryParse(value, out bool bvalue))
                            {
                                int intvalue = bvalue ? 1 : 0;
                                int[] bs4 = new int[1] { intvalue };
                                mcProtocolTcp.WriteDeviceBlock((PlcDeviceType)hardwarePointInfo.mcarea, hardwarePointInfo.point,
                                     hardwarePointInfo.length, bs4).GetAwaiter().GetResult();
                            }
                            break;
                        case (int)PLCDataType.Five:
                            // bool：按位写（SetBitDevice），只影响该软元件的位状态
                            if (bool.TryParse(value, out bool byvalue))
                            {
                                int intvalue = byvalue ? 1 : 0;
                                int[] oData = new int[1] { intvalue };//这里根据要区分int[] 和 byte[] 目前使用byte[]会报错
                                mcProtocolTcp.SetBitDevice((PlcDeviceType)hardwarePointInfo.mcarea, hardwarePointInfo.point,
                                     hardwarePointInfo.length, oData).GetAwaiter().GetResult();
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
                // 写入后固定 10ms 间隔，给 PLC 扫描周期留出反映时间
                Task.Delay(PineMath.MinMinTime).Wait();
                return;
            }
        }
    }
}
