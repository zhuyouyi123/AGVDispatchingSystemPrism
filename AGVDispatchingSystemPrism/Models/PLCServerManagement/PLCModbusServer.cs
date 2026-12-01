using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using ImTools;
using Modbus.Device;
using Modbus.Extensions.Enron;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Model
{
    /// <summary>
    /// Modbus TCP 协议实现（CommunicationType.Two）。基于 NModbus 的 <see cref="ModbusIpMaster"/>，走 MBAP 报文（默认 502 端口）。
    /// <para>
    /// 与配置表的关系：IP / 端口取自 HardwarePLCInfo；从站号（Unit Id）取 hardwarePLCInfo.mdslave；
    /// 寄存器区域取 HardwarePointInfo.modbusarea（1=0x 线圈、2=1x 输入位、3=3x 输入寄存器、4=4x 保持寄存器），
    /// 起始地址取 point，数量取 length，数据类型取 datatype，位号取 bitpoint。
    /// </para>
    /// <para>
    /// 连接策略：惰性连接。每次读写先判断 TcpClient 是否 Connected，断开则重建（Ping 通才 Connect）；
    /// 建连当次调用不读写数据，返回失败，交由下一次业务轮询重试。
    /// </para>
    /// </summary>
    public class PLCModbusServer : PLCParentServer
    {
        /// <summary>
        /// 底层 TCP 连接；Connected 属性即本类的连接判断依据。
        /// </summary>
        private TcpClient client { get; set; }
        /// <summary>
        /// NModbus 主站对象，封装功能码 01/02/03/04/05/16 等请求的组包与解析。
        /// </summary>
        private ModbusIpMaster master { get; set; }

        /// <summary>
        /// 构造函数：只透传配置给基类，不建立连接。
        /// </summary>
        /// <param name="list">该 PLC 的配置实体</param>
        public PLCModbusServer(HardwarePLCInfo list) : base(list)
        {

        }

        /// <summary>
        /// 读取一个点位并与期望值比较。
        /// <para>
        /// 按 modbusarea 分支（每个功能码对应一类区域）：
        /// 1（0x 线圈）→ ReadCoils，功能码 01，结果取第 1 个 bool；
        /// 2（1x 输入位）→ ReadInputs，功能码 02；
        /// 3（3x 输入寄存器）→ ReadInputRegisters，功能码 04；
        /// 4（4x 保持寄存器）→ ReadHoldingRegisters，功能码 03，再按 datatype 解析
        /// （int 取 data[0]；string 按低字节在前拼接；uint 按高字节在前拼接；bool 取 data[0] 的第 bitpoint 位）。
        /// </para>
        /// <para>
        /// 失败语义：系统退出中、连接刚重建、或异常时 result 为 null/提示文本并返回 false；
        /// 正常读完把 value 与 result 转字符串忽略大小写比较，相等返回 true。
        /// </para>
        /// </summary>
        /// <param name="item">点位配置（区域、起始地址、数量、数据类型、位号）</param>
        /// <param name="value">调用方期望值</param>
        /// <param name="result">读回值；失败时为 null 或重连提示</param>
        /// <returns>true 表示读取成功且读回值等于期望值</returns>
        public override bool ReadValue(HardwarePointInfo item, object value, out object result)
        {
            // 同一台 PLC 的读写必须串行，Modbus TCP 是请求-应答模型，交错会串包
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
                        // 未连接则重建，本次读取放弃
                        Close();
                        result = "进行尝试重连！";
                        InitObj(hardwarePLCInfo.plcip, hardwarePLCInfo.plcport);
                        return b;
                    }
                    switch (item.modbusarea)
                    {
                        case (int)ModbusAreaType.One:
                            // 0x 线圈：功能码 01，读 length 个位，只取第一个作为点位值
                            result = master.ReadCoils((byte)hardwarePLCInfo.mdslave, (ushort)item.point, (ushort)item.length)[0];
                            break;
                        case (int)ModbusAreaType.Two:
                            // 1x 输入位：功能码 02，只读离散输入
                            result = master.ReadInputs((byte)hardwarePLCInfo.mdslave, (ushort)item.point, (ushort)item.length)[0];
                            break;
                        case (int)ModbusAreaType.Three:
                            // 3x 输入寄存器：功能码 04，只读寄存器
                            result = master.ReadInputRegisters((byte)hardwarePLCInfo.mdslave, (ushort)item.point, (ushort)item.length)[0];
                            break;
                        case (int)ModbusAreaType.Four:
                            // 4x 保持寄存器：功能码 03，可读可写，按数据类型再解析
                            var data = master.ReadHoldingRegisters((byte)hardwarePLCInfo.mdslave, (ushort)item.point, (ushort)item.length);
                            if (item.datatype == (int)PLCDataType.Three)
                            {
                                // int：单个寄存器，直接返回 ushort 数值
                                result = data[0];
                            }
                            if (item.datatype == (int)PLCDataType.Two)
                            {
                                // string：多寄存器拼字符串，低字节在前
                                result = ByteModbusStringOne(data);
                            }
                            if (item.datatype == (int)PLCDataType.Six)
                            {
                                // uint：多寄存器拼字符串，高字节在前（现场设备按大端字序写的场景）
                                result = ByteModbusStringTwo(data);
                            }
                            if (item.datatype == (int)PLCDataType.Five)
                            {
                                // bool：寄存器按位表达，取 data[0] 的第 bitpoint 位（0 为最低位）
                                var d = data[0];
                                result = BinarySystem(d, item.bitpoint);
                            }
                            break;
                        default:
                            break;
                    }
                }
                catch (Exception ex)
                {
                    // 通讯异常视为连接失效，关闭后等待下次重建
                    LogClass.Push($"方法ReadValue读取值-{value} 报错：{ex.Message}");
                    Close();
                    return b;
                }
                // 阈值比较：读回值与期望值一致才算成功
                var result1 = $"{value}";
                var result2 = $"{result}";
                b = result1.ToLower() == result2.ToLower();
                // 10ms 节流，避免高频轮询压垮 PLC 通讯口
                Task.Delay(PineMath.MinMinTime).Wait();
                return b;
            }

        }

        /// <summary>
        /// 向一个点位写入值。
        /// <para>
        /// 按 modbusarea 分支：
        /// 1（0x 线圈）→ WriteSingleCoil（功能码 05），值需能解析成 bool；
        /// 4（4x 保持寄存器）→ 按 datatype：int 用 WriteSingleRegister（功能码 06）写单寄存器；
        /// string 把 ASCII 字节两两打包成寄存器数组后用 WriteMultipleRegisters（功能码 16）整块写，
        /// 字符数为奇数时补 0 对齐，空串则写全 0 清空；bool 先读回寄存器（功能码 03），
        /// 用 <see cref="PLCParentServer.SystemBinary"/> 做读-改-写，保证只翻转 bitpoint 那一位、不覆盖同寄存器其他位。
        /// </para>
        /// <para>
        /// 失败语义：方法无返回值；连接刚重建或值解析失败时本次写入被跳过，异常只记日志并关闭连接。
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
                    if (!GlobalValues.isClosing) return ;
                    if (!Connected())
                    {
                        // 重连当次放弃写入，交由下一轮业务重试
                        Close();
                        LogClass.Push($"进行尝试重连！");
                        InitObj(hardwarePLCInfo.plcip, hardwarePLCInfo.plcport);
                        return ;
                    }
                    #region MyRegion

                    //switch (hardwarePointInfo.modbusarea)
                    //{
                    //    case (int)ModbusAreaType.One:
                    //        if (bool.TryParse(value, out bool result1))
                    //        {
                    //            master.WriteSingleCoil((byte)hardwarePLCInfo.mdslave, (ushort)hardwarePointInfo.point, result1);
                    //        }
                    //        break;
                    //    case (int)ModbusAreaType.Four:
                    //        if (hardwarePointInfo.datatype == (int)PLCDataType.Three)
                    //        {
                    //            if (int.TryParse(value, out int result2))
                    //            {
                    //                master.WriteSingleRegister((byte)hardwarePLCInfo.mdslave, (ushort)hardwarePointInfo.point, (ushort)result2);
                    //            }
                    //        }
                    //        if (hardwarePointInfo.datatype == (int)PLCDataType.Two)
                    //        {
                    //            if (string.IsNullOrEmpty(value))
                    //            {
                    //                ushort[] outShort = new ushort[hardwarePointInfo.length];
                    //                master.WriteMultipleRegisters((byte)hardwarePLCInfo.mdslave, (ushort)hardwarePointInfo.point, outShort);
                    //            }
                    //            else
                    //            {
                    //                var bytes = WriteString(value);
                    //                int index = bytes.Length % 2;
                    //                if (index > 0)
                    //                {
                    //                    var lbs = bytes.ToList();
                    //                    lbs.Add(0);
                    //                    bytes = lbs.ToArray();
                    //                }
                    //                int length = bytes.Length / 2 + bytes.Length % 2;
                    //                List<ushort> outShort = new List<ushort>(hardwarePointInfo.length);
                    //                for (int i = 0; i < length; i++)
                    //                {
                    //                    var ushrt = BitConverter.ToUInt16(bytes, i * 2);
                    //                    outShort.Add(ushrt);
                    //                }
                    //                ushort[] outShorts = new ushort[hardwarePointInfo.length];
                    //                if (outShort.Count() <= hardwarePointInfo.length)
                    //                {
                    //                    for (int i = 0; i < outShort.Count(); i++)
                    //                    {
                    //                        outShorts[i] = outShort[i];
                    //                    }
                    //                    master.WriteMultipleRegisters((byte)hardwarePLCInfo.mdslave, (ushort)hardwarePointInfo.point, outShorts);
                    //                }
                    //            }
                    //        }
                    //        break;
                    //    default:
                    //        break;
                    //}

                    #endregion
                    // 按区域写：0x 写线圈（功能码 05），4x 写保持寄存器（功能码 06/16 或读-改-写）
                    switch (hardwarePointInfo.modbusarea)
                    {
                        case (int)ModbusAreaType.One:
                            // 线圈写入：功能码 05，单点置位/复位
                            if (bool.TryParse(value, out bool result1))
                            {
                                master.WriteSingleCoil((byte)hardwarePLCInfo.mdslave, (ushort)hardwarePointInfo.point, result1);
                            }
                            break;
                        case (int)ModbusAreaType.Four:
                            if (hardwarePointInfo.datatype == (int)PLCDataType.Three)
                            {
                                // int：功能码 06，写单个保持寄存器（由 NModbus 负责拆分高低字节）
                                if (int.TryParse(value, out int result2))
                                {
                                    master.WriteSingleRegister((byte)hardwarePLCInfo.mdslave, (ushort)hardwarePointInfo.point, (ushort)result2);
                                }
                            }
                            if (hardwarePointInfo.datatype == (int)PLCDataType.Two)
                            {
                                // 字符串点位：空串表示清空，直接写全 0 的寄存器块
                                if (string.IsNullOrEmpty(value))
                                {
                                    ushort[] outShort = new ushort[hardwarePointInfo.length];
                                    master.WriteMultipleRegisters((byte)hardwarePLCInfo.mdslave, (ushort)hardwarePointInfo.point, outShort);
                                }
                                else
                                {
                                    // 非空串：ASCII 字节按两字节一组打包成寄存器
                                    var bytes = WriteString(value);
                                    // 字符数为奇数时补 0，保证能整除成完整寄存器
                                    int index = bytes.Length % 2;
                                    if (index > 0)
                                    {
                                        var lbs = bytes.ToList();
                                        lbs.Add(0);
                                        bytes = lbs.ToArray();
                                    }
                                    int length = bytes.Length / 2 + bytes.Length % 2;
                                    List<ushort> outShort = new List<ushort>(hardwarePointInfo.length);
                                    for (int i = 0; i < length; i++)
                                    {
                                        // 每 2 字节组装成 1 个寄存器（低字节在前，与 ByteModbusStringOne 的解析顺序对应）
                                        var ushrt = BitConverter.ToUInt16(bytes, i * 2);
                                        outShort.Add(ushrt);
                                    }
                                    // 补齐到点位配置的寄存器数量后整块写入，未用寄存器保持 0
                                    ushort[] outShorts = new ushort[hardwarePointInfo.length];
                                    if (outShort.Count() <= hardwarePointInfo.length)
                                    {
                                        for (int i = 0; i < outShort.Count(); i++)
                                        {
                                            outShorts[i] = outShort[i];
                                        }
                                        // 功能码 16，一次写多个连续保持寄存器
                                        master.WriteMultipleRegisters((byte)hardwarePLCInfo.mdslave, (ushort)hardwarePointInfo.point, outShorts);
                                    }
                                }
                            }
                            if (hardwarePointInfo.datatype == (int)PLCDataType.Five)
                            {
                                // bool 点位：寄存器内按位表达，必须“先读整字 → 改组位 → 再写回”，否则会冲掉同寄存器其他信号
                                if (bool.TryParse(value, out bool result3))
                                {
                                    // 功能码 03 读回当前寄存器值
                                    var data = master.ReadHoldingRegisters((byte)hardwarePLCInfo.mdslave, (ushort)hardwarePointInfo.point, (ushort)hardwarePointInfo.length);
                                    var d = data[0];
                                    // 把第 bitpoint 位改成目标值，得到新整字
                                    bool b = SystemBinary(d, hardwarePointInfo.bitpoint, result3, out int wresult);
                                    if (b)
                                    {
                                        // 功能码 06 写回修改后的整字
                                        master.WriteSingleRegister((byte)hardwarePLCInfo.mdslave, (ushort)hardwarePointInfo.point, (ushort)wresult);
                                    }
                                }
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

        /// <summary>
        /// 建立 Modbus TCP 连接：先用 ICMP Ping 做前置可达性判断，再创建 TcpClient 连接并包装成 Modbus 主站。
        /// <para>
        /// 超时设置：收发超时均为 2 秒（TwoTime）。早期设为 500ms 时现场出现过写不进去的情况，
        /// 故放宽到 2 秒，兼顾响应速度与弱网下的可靠性。
        /// </para>
        /// </summary>
        /// <param name="ip">PLC 的 IP 地址（来自 HardwarePLCInfo.plcip）</param>
        /// <param name="port">Modbus TCP 端口（来自 HardwarePLCInfo.plcport，默认 502）</param>
        /// <returns>true 表示建连成功；Ping 不通或连接异常返回 false（异常仅记日志）</returns>
        private bool InitObj(string ip, int port)
        {
            try
            {
                bool b = IsPing();
                if (!b) return false;
                client = new TcpClient
                {
                    //SendTimeout = PineMath.MidTime,
                    SendTimeout = PineMath.TwoTime,//20260719

                    //设置500毫秒有的时候写不进去
                    //ReceiveTimeout = PineMath.TwoTime
                    ReceiveTimeout = PineMath.TwoTime//20260719
                };
                var ipaddress = IPAddress.Parse(ip);
                client.Connect(ipaddress, port);
                master = ModbusIpMaster.CreateIp(client);
            }
            catch (Exception ex)
            {
                LogClass.Push($"建立PLC通讯连接报错：{ex.Message}!");
                return false;
            }
            return true;
        }

        // 旧版建连实现（已停用，仅留作回溯）：与上面版本的区别是内部额外加锁、收发超时放宽到 5 秒。
        //private bool InitObj(string ip, int port)
        //{
        //    lock (lockobj)//20260719加锁
        //    {
        //        try
        //        {
        //            bool b = IsPing();
        //            if (!b) return false;
        //            client = new TcpClient
        //            {
        //                //SendTimeout = PineMath.MidTime,//0.5秒
        //                SendTimeout = PineMath.MaxMaxTime,//5秒

        //                //设置500毫秒有的时候写不进去
        //                //ReceiveTimeout = PineMath.MidTime
        //                ReceiveTimeout = PineMath.MaxMaxTime//5秒
        //            };
        //            var ipaddress = IPAddress.Parse(ip);
        //            client.Connect(ipaddress, port);
        //            master = ModbusIpMaster.CreateIp(client);
        //        }
        //        catch (Exception ex)
        //        {
        //            LogClass.Push($"建立PLC通讯连接报错：{ex.Message}!");
        //            return false;
        //        }
        //        return true;
        //    }
        //}


        /// <summary>
        /// 查询 Modbus TCP 连接状态。
        /// </summary>
        /// <returns>true 表示 TcpClient 存在且 Connected 为真</returns>
        public override bool Connected()
        {
            return client?.Connected == true ? true : false;
        }
        /// <summary>
        /// 关闭并释放 TCP 连接，置空引用，使下一次读写触发重连。
        /// </summary>
        public override async void Close()
        {
            try
            {
                client?.Close();
                client?.Dispose();
                client = null;
            }
            catch (Exception ex)
            {
                LogClass.Push($"关闭报错：{ex.Message}!");
            }
        }
    }
}
