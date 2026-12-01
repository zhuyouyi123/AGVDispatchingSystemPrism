using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using ImTools;
using Modbus.Device;
using Modbus.Extensions.Enron;
using OmronFinsTCP.Net;
using S7.Net.Types;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Xaml.Schema;

namespace AGVDispatchingSystemPrism.Model
{
    /// <summary>
    /// 欧姆龙 FINS TCP 协议实现（CommunicationType.Five）。基于 OmronFinsTCP 库的 <see cref="EtherNetPLC"/>，
    /// 通过 FINS 命令帧（默认 9600 端口）读写 PLC 的 DM/CIO 等数据区。
    /// <para>
    /// 与配置表的关系：IP 取 HardwarePLCInfo.plcip，端口取 plcport；本协议不使用数字地址，改用“软元件字符串地址”，
    /// 即 HardwarePointInfo.spoint（例如 "D100"、"W1.02"、带区号前缀的地址），长度取 length，数据类型取 datatype。
    /// </para>
    /// <para>
    /// 连接策略：以字段 connect 作为连接句柄，-1 表示未连接。每次读写先检查 connect 是否小于 0，
    /// 未连接则 Link 建连（超时 5 秒）；建连当次不读写数据，等下一次业务轮询重试。
    /// 与其它协议不同：通讯异常时本类只把 connect 重置为 -1，不立即 Close，旧通讯对象留到下次重建时被覆盖。
    /// </para>
    /// </summary>
    public class PLCFINSServer : PLCParentServer
    {
        /// <summary>
        /// FINS TCP 通讯对象；为 null 时表示尚未建连或已关闭。
        /// </summary>
        private EtherNetPLC etherNetPLC { get; set; }
        /// <summary>
        /// 连接句柄：&gt;=0 表示已连接，-1 表示未连接（初值 -1，保证首次读写必定走建连分支）。
        /// </summary>
        private short connect { get; set; } = -1;
        /// <summary>
        /// 构造函数：只透传配置给基类，不建立连接。
        /// </summary>
        /// <param name="list">该 PLC 的配置实体</param>
        public PLCFINSServer(HardwarePLCInfo list) : base(list)
        {
        }
        /// <summary>
        /// 读取一个点位并与期望值比较。
        /// <para>
        /// 读区域：由点位配置的 spoint（软元件字符串地址，如 "D100"）直接指定，长度 length 个该类型单元。
        /// 按 datatype 分支（用泛型 GetDatas 指定读取单元类型）：
        /// int 读 int；bool 读 bool；uint 读 Int16，均只取返回数组的第 1 个元素。
        /// string/bit 等类型在本协议下未实现，result 保持 null。
        /// </para>
        /// <para>
        /// 失败语义：系统退出中、未连接（本次仅建连）、spoint 为空、或异常时 result 为 null/提示文本并返回 false；
        /// 异常时额外把 connect 置 -1 强制下次重连。正常读完把 value 与 result 转字符串忽略大小写比较，相等返回 true。
        /// </para>
        /// </summary>
        /// <param name="item">点位配置（spoint 软元件地址、长度、数据类型）</param>
        /// <param name="value">调用方期望值</param>
        /// <param name="result">读回值；失败时为 null 或重连提示</param>
        /// <returns>true 表示读取成功且读回值等于期望值</returns>
        public override bool ReadValue(HardwarePointInfo item, object value, out object result)
        {
            // FINS 请求同样需要串行，避免同一连接上的应答串包
            lock (lockobj)
            {
                bool b = false;
                result = null;
                try
                {
                    // 系统已请求退出时不再通讯
                    if (!GlobalValues.isClosing) return b;
                    if (connect < 0)
                    {
                        // 未连接：重建通讯对象并 Link（超时用 5 秒 MaxMaxTime），本次读取放弃
                        Close();
                        result = "进行尝试重连！";
                        etherNetPLC = new EtherNetPLC();
                        connect = etherNetPLC.Link(hardwarePLCInfo.plcip, (short)hardwarePLCInfo.plcport, (short)PineMath.MaxMaxTime);
                        return b;
                    }
                    // 本协议只支持按字符串软元件地址读写，地址为空视为未配置
                    if (!string.IsNullOrEmpty(item.spoint))
                    {
                        switch (item.datatype)
                        {
                            case (int)PLCDataType.Three:
                                // int：按 int 型读，取首个元素的数值
                                result = etherNetPLC.GetDatas<int>(item.spoint, (short)item.length)[0];
                                break;
                            case (int)PLCDataType.Five:
                                // bool：按位读，取首个元素的开关状态
                                result = etherNetPLC.GetDatas<bool>(item.spoint, (short)item.length)[0];
                                break;
                            case (int)PLCDataType.Six:
                                // uint：按 Int16 有符号字读取（现场点位量程在 short 范围内）
                                result = etherNetPLC.GetDatas<Int16>(item.spoint, (short)item.length)[0];
                                break;
                            default:
                                break;
                        }
                    }
                }
                catch (Exception ex)
                {
                    // 异常直接把连接标记为断开，下次调用重新 Link
                    connect = -1;
                    LogClass.Push($"方法ReadValue读取值-{value} 报错：{ex.Message}");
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
        /// 查询 FINS 连接状态。
        /// </summary>
        /// <returns>connect &gt;= 0 返回 true；-1（未连接）返回 false</returns>
        public override bool Connected()
        {
            return connect < 0 == true ? false : true;
        }
        /// <summary>
        /// 关闭 FINS 连接并置空通讯对象；注意这里不会把 connect 置 -1，连接句柄由调用方或异常分支维护。
        /// </summary>
        public override async void Close()
        {
            try
            {
                etherNetPLC?.Close();
                etherNetPLC = null;
            }
            catch (Exception ex)
            {
                LogClass.Push($"关闭报错：【{ex.Message}】!");
            }
        }
        /// <summary>
        /// 向一个点位写入值。
        /// <para>
        /// 写区域：由 spoint（软元件字符串地址）指定，不涉及数字偏移计算。
        /// 按 datatype 分支（用泛型 SetData 指定写入单元类型）：int 写 int；bool 写 bool；uint 写 Int16。
        /// 要求写入值非空且 spoint 非空；string/bit 类型在本协议下未实现，静默跳过。
        /// </para>
        /// <para>
        /// 失败语义：方法无返回值；未连接时仅建连不写入（本次写入丢弃），异常时把 connect 置 -1 强制下次重连。
        /// </para>
        /// </summary>
        /// <param name="hardwarePointInfo">点位配置（spoint 软元件地址、数据类型）</param>
        /// <param name="objvalue">待写入的值，内部统一转字符串后按类型解析</param>
        public override void WriteValue(HardwarePointInfo hardwarePointInfo, object objvalue)
        {
            lock (lockobj)
            {
                string value = $"{objvalue}";
                try
                {
                    // 系统已请求退出时不再通讯
                    if(!GlobalValues.isClosing) return;
                    if (connect < 0)
                    {
                        // 未连接：重建并 Link，本次写入放弃，交由下一轮业务重试
                        Close();
                        LogClass.Push($"进行尝试重连！");
                        etherNetPLC = new EtherNetPLC();
                        connect = etherNetPLC.Link(hardwarePLCInfo.plcip, (short)hardwarePLCInfo.plcport, (short)PineMath.MaxMaxTime);
                        return;
                    }
                    // 值为空或点位未配置软元件地址时不做任何写入
                    if (!string.IsNullOrEmpty(value) && !string.IsNullOrEmpty(hardwarePointInfo.spoint))
                    {

                        switch (hardwarePointInfo.datatype)
                        {
                            case (int)PLCDataType.Three:
                                // int：按 int 型写入该软元件
                                if (int.TryParse(value, out int result1))
                                {
                                    etherNetPLC.SetData(hardwarePointInfo.spoint, result1);
                                }
                                break;
                            case (int)PLCDataType.Five:
                                // bool：按位写入该软元件
                                if (bool.TryParse(value, out bool result2))
                                {
                                    etherNetPLC.SetData(hardwarePointInfo.spoint, result2);
                                }
                                break;
                            case (int)PLCDataType.Six:
                                // uint：按 Int16 有符号字写入
                                if (Int16.TryParse(value, out Int16 result3))
                                {
                                    etherNetPLC.SetData(hardwarePointInfo.spoint, result3);
                                }
                                break;
                            default:
                                break;
                        }
                    }

                }
                catch (Exception ex)
                {
                    // 异常直接把连接标记为断开，下次调用重新 Link
                    connect = -1;
                    LogClass.Push($"方法WriteValue写入值-【{value}】 报错：【{ex.Message}】");
                }
                return;
            }
        }
    }
}
