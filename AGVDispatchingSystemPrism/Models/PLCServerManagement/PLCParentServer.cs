using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Model
{
    /// <summary>
    /// PLC 通讯抽象基类：统一所有现场 PLC 协议的读写入口，并沉淀各协议共用的字节/位转换工具。
    /// <para>
    /// 在系统中的位置：<see cref="PLCServerModel"/> 启动时按 HardwarePLCInfo（PLC 配置表，含 IP、端口、协议类型等）
    /// 为每台启用的 PLC 创建一个本类子类实例（S7 / ModbusTcp / 三菱 MC / 基恩士 MC / 欧姆龙 FINS），
    /// 存入 PLCServerModel.pLCParentServers。业务层通过 GlobalValues.ProcessPoint(pointid, ...) 按“点位号”
    /// 间接调用：先查 HardwarePointInfo（点位配置表），再按点位上的 hardwareplcinfoid 找到对应的本类实例，
    /// 最后调用子类实现的 ReadValue / WriteValue 完成对输送线、电梯、自动门、缓存架等设备信号的读写。
    /// </para>
    /// <para>
    /// 约定：ReadValue 的返回值不是“通讯是否成功”，而是“读到的值是否等于调用方期望值 value”
    /// （内部把 value 与 result 都转成字符串做忽略大小写比较），因此业务侧可以直接用它做“等待某信号置位”的判断。
    /// </para>
    /// </summary>
    public class PLCParentServer
    {
        /// <summary>
        /// 连接级互斥锁对象。同一台 PLC 的读、写、重连必须串行，避免 TCP 报文交错导致应答错乱。
        /// 取值固定为 "设备编号-配置主键"，每台 PLC 唯一。
        /// </summary>
        public string lockobj { get; set; }
        /// <summary>
        /// 该连接对应的 PLC 配置实体（IP、端口、协议类型、机架号/槽号、Modbus 从站号、MC 帧类型等均来自这里）。
        /// </summary>
        public HardwarePLCInfo hardwarePLCInfo { get; set; }
        /// <summary>
        /// 该台 PLC 专属的按设备分文件的日志记录器，通讯异常、重连、格式转换失败都记录到 "PLC-设备号" 日志中。
        /// </summary>
        public LogClass LogClass { get; set; }
        /// <summary>
        /// 构造函数：仅保存配置并创建日志器，不做任何网络连接；
        /// 真正的建连是惰性的——由子类在首次 ReadValue/WriteValue 发现未连接时再建立（重连策略统一为“用则连”）。
        /// </summary>
        /// <param name="list">该 PLC 的配置实体，来自 HardwarePLCInfo 表</param>
        public PLCParentServer(HardwarePLCInfo list)
        {
            lockobj = $"{list.devid}-{list.id}";
            hardwarePLCInfo = list;
            LogClass = new LogClass($"PLC-{hardwarePLCInfo.devid}-日志记录");

        }
        /// <summary>
        /// 查询当前连接是否可用。基类默认返回 false（未实现），由各协议子类重写。
        /// </summary>
        /// <returns>true 表示已连接且可通讯</returns>
        public virtual bool Connected()
        {
            return false;
        }
        /// <summary>
        /// 关闭并释放底层连接。基类默认空实现，由各协议子类重写；
        /// 子类通常在通讯异常后调用本方法，把连接对象置空，迫使下次读写重新建连。
        /// </summary>
        public virtual void Close()
        {

        }
        /// <summary>
        /// 读取一个点位并与期望值比较。基类默认不通讯，直接返回 false。
        /// </summary>
        /// <param name="hardwarePointInfo">点位配置（区域、地址、长度、数据类型、位号等）</param>
        /// <param name="value">调用方期望的值，用于和实际读回值做字符串比较</param>
        /// <param name="result">读回的实际值；通讯失败或异常时为 null，重连过程中会被置为提示文本</param>
        /// <returns>true 表示读取成功且读回值等于期望值 value；连接失败、通讯异常、值不匹配均为 false</returns>
        public virtual bool ReadValue(HardwarePointInfo hardwarePointInfo, object value, out object result)
        {
            result = null;
            return false;
        }
        /// <summary>
        /// 向一个点位写入值。基类默认不通讯，直接返回（fire-and-forget 风格，不返回写入结果）。
        /// </summary>
        /// <param name="hardwarePointInfo">点位配置（区域、地址、长度、数据类型、位号等）</param>
        /// <param name="value">待写入的值，子类内部会统一转成字符串再按数据类型解析</param>
        public virtual void WriteValue(HardwarePointInfo hardwarePointInfo, object value)
        {

        }
        /// <summary>
        /// 用 ICMP Ping 探测 PLC 的 IP 是否可达，作为建立 TCP 连接前的快速前置判断（Ping 不通就不再尝试 Connect，节省超时等待）。
        /// </summary>
        /// <returns>true 表示网络层可达；Ping 超时或目标不可达返回 false</returns>
        public bool IsPing()
        {
            using (var ping = new Ping())
            {
                var reply = ping.Send(hardwarePLCInfo.plcip);
                return reply.Status == IPStatus.Success;
            }
        }

        /// <summary>
        /// 截断字符串：从首次出现字符 c 的位置开始，把该位置及其后的内容全部丢弃。
        /// 用于清理 PLC 字符串区里残留的 '\0'、回车、空格等填充字符（见 ByteModbusStringOne/Two）。
        /// </summary>
        /// <param name="c">截断标记字符，例如 '\0'、'\r'、' '</param>
        /// <param name="result">原始字符串</param>
        /// <returns>截断后的字符串；若不含该字符则原样返回</returns>
        public string RetCode(char c, string result)
        {
            int index = result.IndexOf(c);
            if (index >= 0)
            {
                result = result.Remove(index);

            }
            return result;
        }

        /// <summary>
        /// 把 16 位字（ushort）中指定的一个位改成 writevalue，并输出修改后的整字值。
        /// 典型用途：Modbus 4x 保持寄存器里按“位”表示设备信号时，需要读-改-写整个寄存器（本方法只做数值运算，不通讯）。
        /// <para>
        /// 位序：bitpoint 采用“位 0 = 最低位（LSB）”的编号。实现上先把结果转成 16 位定长二进制字符串，
        /// 第 bitpoint 位对应字符串下标 15-bitpoint；改完后反转再反转回来恢复原字节序，最后按二进制串解析回整数。
        /// 注意：仅处理低 16 位，超出 0~15 的位号会越界（由调用方保证）。
        /// </para>
        /// </summary>
        /// <param name="result">寄存器当前值</param>
        /// <param name="bitpoint">要修改的位号，0~15，0 为最低位</param>
        /// <param name="writevalue">该位要写入的值，true 写 1，false 写 0</param>
        /// <param name="wresult">输出：修改后的整字数值（其余位保持不变）</param>
        /// <returns>恒返回 true，表示位运算已完成（不代表任何通讯结果）</returns>
        public bool SystemBinary(ushort result, int bitpoint, bool writevalue, out int wresult)
        {
            bool b = false;
            wresult = result;
            char wv = writevalue ? '1' : '0';
            string binaryString = Convert.ToString(result, 2);
            int length = binaryString.Length;
            for (int i = 0; i < 16 - length; i++)
            {
                binaryString = '0' + binaryString;
            }
            var lists = binaryString.ToList();
            lists[15 - bitpoint] = wv;
            string str = null;
            lists.Reverse();
            foreach (var list in lists)
            {
                str = list + str;
            }
            wresult = Convert.ToInt32(str, 2);
            b = true;
            return b;
        }



        /// <summary>
        /// 读取 16 位字（ushort，即一个 Modbus 保持寄存器）中指定的一位，用于把“寄存器按位表达信号”的设备点位还原成 bool。
        /// <para>
        /// 位序：bitpoint 0 表示最低位（LSB），对应 16 位定长二进制字符串的下标 15-bitpoint。
        /// 与 <see cref="SystemBinary"/> 的位编号规则保持一致，区别只在于本方法只读不改。
        /// </para>
        /// </summary>
        /// <param name="result">寄存器当前值</param>
        /// <param name="bitpoint">要读取的位号，0~15，0 为最低位</param>
        /// <returns>该位为 1 返回 true，为 0 返回 false</returns>
        public bool BinarySystem(ushort result, int bitpoint)
        {
            bool b = false;
            string binaryString = Convert.ToString(result, 2);
            int length = binaryString.Length;
            for (int i = 0; i < 16 - length; i++)
            {
                binaryString = '0' + binaryString;
            }
            char c = binaryString[15 - bitpoint];
            b = c == '1';
            return b;
        }

        /// <summary>
        /// 把字节数组的前两字节按“大端”解析成 int（高字节在前）：num = bs[0]*256 + bs[1]。
        /// 西门子 S7 的 INT 使用大端序，因此直接读回的字节数组需要本方法转换，不能走 BitConverter（小端）。
        /// </summary>
        /// <param name="bs">PLC 读回的字节数组，至少包含 2 个有效字节</param>
        /// <returns>解析出的有符号整型值（调用方按 int 使用）</returns>
        public int Conversion(byte[] bs)
        {
            int num = 256 * bs[0] + bs[1];
            return num;
        }
        /// <summary>
        /// 把 S7 String 格式的字节数组转成字符串。
        /// <para>
        /// S7 String 结构：bs[0] = 最大字符数，bs[1] = 实际字符数，从 bs[2] 开始才是字符内容（ASCII）。
        /// 本重载允许指定正文起点 startlength，用于兼容不同起始偏移的点位。
        /// </para>
        /// </summary>
        /// <param name="bs">PLC 读回的原始字节</param>
        /// <param name="startlength">字符串正文起始下标（通常传 2）</param>
        /// <returns>解析出的字符串；数组为空、长度不足或长度为 0 时返回空串，异常时返回 null</returns>
        public string ByteConvertS7String(byte[] bs, int startlength)
        {
            try
            {
                string message = "";
                if (bs == null || bs.Count() < startlength) return message;
                int length = bs[1];
                if (length == 0) return message;
                message = Encoding.ASCII.GetString(bs, startlength, length);
                return message;
            }
            catch (Exception ex)
            {
                LogClass.Push($"字节数组转S7字符串出现问题：{ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 把字节数组按 ASCII 直接转成字符串（不做 S7 String 头解析），用于“裸字节即字符串”的点位。
        /// 注意：不会去除 '\0' 等填充字符，若 PLC 侧按定长填充，结果可能带尾部空字符。
        /// </summary>
        /// <param name="bs">PLC 读回的原始字节</param>
        /// <returns>ASCII 字符串；bs 为 null 时返回空串，异常时返回 null</returns>
        public string ByteConvertString(byte[] bs)
        {
            try
            {
                string message = "";
                if (bs == null) return message;
                message = Encoding.ASCII.GetString(bs);
                return message;
            }
            catch (Exception ex)
            {
                LogClass.Push($"字节数组转字符串出现问题：{ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 把字符串编码成 S7 String 格式的字节数组，供写入 DB 块中的 S7 String 点位使用。
        /// <para>
        /// 结构：bs[0] = length-2（该点位的最大字符数），bs[1] = 实际字符数，正文从下标 2 开始（ASCII）。
        /// 数组总长固定为配置的 length，正文不足部分保持 0，即 PLC 侧读到的剩余字符为空。
        /// </para>
        /// </summary>
        /// <param name="value">要写入的字符串</param>
        /// <param name="length">该点位在 PLC 中占用的总字节数（含 2 字节头信息）</param>
        /// <returns>可直接写入 PLC 的字节数组</returns>
        public byte[] WriteS7String(string value, int length)
        {
            byte[] bs = new byte[length];
            var temp = Encoding.ASCII.GetBytes(value);
            temp.CopyTo(bs, 2);
            bs[0] = (byte)(length - 2);
            bs[1] = (byte)(temp.Length);
            return bs;
        }

        /// <summary>
        /// 把字符串按 ASCII 直接转成字节数组（不加 S7 String 头），用于“裸字节即字符串”的点位写入。
        /// </summary>
        /// <param name="value">要写入的字符串</param>
        /// <returns>ASCII 字节数组</returns>
        public byte[] WriteString(string value)
        {
            var bytes = Encoding.ASCII.GetBytes(value);
            return bytes;
        }

        /// <summary>
        /// 把 int 按大端序拆成 2 字节（高字节在前），对应西门子 S7 的 INT 存储格式。
        /// PLC 侧先收到高字节再收到低字节，与 Conversion 的解析方式互为逆运算。
        /// </summary>
        /// <param name="value">待写入的整数</param>
        /// <returns>长度为 2 的字节数组：[0]=高字节，[1]=低字节</returns>
        public byte[] WriteInt(int value)
        {
            byte[] bytes = new byte[2];
            bytes[0] = (byte)(value / 256);
            bytes[1] = (byte)(value % 256);
            return bytes;
        }

        /// <summary>
        /// 把 S7 String 格式的字节数组转成字符串（正文固定从下标 2 开始），是 <see cref="ByteConvertS7String(byte[], int)"/> 的常用简化重载。
        /// </summary>
        /// <param name="bs">PLC 读回的原始字节</param>
        /// <returns>解析出的字符串；数组为空、长度不足 2 或字符数为 0 时返回空串，异常时返回 null</returns>
        public string ByteConvertS7String(byte[] bs)
        {
            try
            {
                string message = "";
                if (bs == null || bs.Count() < 2) return message;
                int length = bs[1];
                if (length == 0) return message;
                message = Encoding.ASCII.GetString(bs, 2, length);
                return message;
            }
            catch (Exception ex)
            {
                LogClass.Push($"字节数组转S7字符串出现问题：{ex.Message}");
                return null;
            }
        }


        /// <summary>
        /// 把 Modbus 保持寄存器的 ushort 数组拼成字符串（字节序：低字节在前，即 BitConverter 的默认小端顺序）。
        /// <para>
        /// 处理规则：值为 0 的寄存器视为空/未使用，直接跳过，不贡献字节；
        /// 全部寄存器都为 0 时返回空串；最后依次去掉 '\0'、'\r'、' ' 及其后的内容，清理定长填充残留。
        /// </para>
        /// </summary>
        /// <param name="data">从 4x 保持寄存器读回的寄存器数组</param>
        /// <returns>拼接并清理后的 ASCII 字符串</returns>
        public string ByteModbusStringOne(ushort[] data)
        {
            bool iszero = true;
            List<byte> bs = new List<byte>();
            foreach (var d in data)
            {
                var b = BitConverter.GetBytes(d);
                if (d != 0)
                {
                    bs.AddRange(b.ToList());
                }
                if (d != 0 && iszero)
                {
                    iszero = false;
                }
            }
            string result = iszero ? string.Empty : Encoding.ASCII.GetString(bs.ToArray()); //strData;
            result = RetCode('\0', result);
            result = RetCode('\r', result);
            result = RetCode(' ', result);
            return result;
        }

        /// <summary>
        /// 把 Modbus 保持寄存器的 ushort 数组拼成字符串（字节序：高字节在前）。
        /// <para>
        /// 与 <see cref="ByteModbusStringOne"/> 的唯一区别是先把每个寄存器的高低字节交换再取字节，
        /// 用于现场 PLC 把字符串按“高字节在前”写入寄存器的场景（即大端字序）。
        /// 处理规则相同：值为 0 的寄存器跳过，全 0 返回空串，末尾再清理 '\0'、'\r'、' ' 残留。
        /// </para>
        /// </summary>
        /// <param name="data">从 4x 保持寄存器读回的寄存器数组</param>
        /// <returns>拼接并清理后的 ASCII 字符串</returns>
        public string ByteModbusStringTwo(ushort[] data)
        {
            bool iszero = true;
            List<byte> bs = new List<byte>();
            foreach (var d in data)
            {
                ushort swappedValue = (ushort)(((d & 0xFF) << 8) | ((d & 0xFF00) >> 8));
                var b = BitConverter.GetBytes(swappedValue);
                if (d != 0)
                {
                    bs.AddRange(b.ToList());
                }
                if (d != 0 && iszero)
                {
                    iszero = false;
                }
            }
            string result = iszero ? string.Empty : Encoding.ASCII.GetString(bs.ToArray()); //strData;
            result = RetCode('\0', result);
            result = RetCode('\r', result);
            result = RetCode(' ', result);
            return result;
        }
    }
}
