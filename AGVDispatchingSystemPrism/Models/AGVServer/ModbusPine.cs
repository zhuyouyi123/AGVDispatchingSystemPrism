using AGVDispatchingSystemEFModel;
using Modbus.Device;
using Modbus.Utility;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    /// <summary>
    /// Modbus TCP 通讯底层封装（每台 AGV 一个实例，被 AGVStateServer 持有）。
    /// 负责：建立/断开到车体 PLC 的 TCP 连接（<see cref="TcpClient"/>）、
    /// 通过 NModbus 的 <see cref="ModbusIpMaster"/> 读写四类寄存器区——
    /// 输入寄存器 3x（AI 只读）、保持寄存器 4x（读写）、离散输入 1x（DI 只读）、线圈 0x（DO 读写）。
    /// 从站号固定为 1；float 由连续两个寄存器拆/拼（高字在前、低字在后）。
    /// 所有写方法内部捕获异常并返回 false，读方法不捕获（异常由上层 ReadFun 统一处理以触发重连）。
    /// </summary>
    public class ModbusPine
    {
        /// <summary>底层 TCP 连接，InitObj 时创建，Close 时释放</summary>
        private TcpClient client;

        /// <summary>NModbus 的 IP 主站对象，所有寄存器读写都通过它发起</summary>
        public ModbusIpMaster master;
        /// <summary>构造函数：仅创建空对象，实际连接在 InitObj 中建立。</summary>
        public ModbusPine()
        {
            
        }

        /// <summary>
        /// 建立到车体 PLC 的 Modbus TCP 连接：先关掉旧连接，再新建 TcpClient 并连接，最后创建 Modbus 主站。
        /// 收发超时都设为 1000ms（注释说明 500ms 有时写不进去）。连接失败会先关闭客户端再返回 false。
        /// </summary>
        /// <param name="ip">车体 PLC 的 IP 地址</param>
        /// <param name="port">车体 Modbus TCP 端口</param>
        /// <returns>连接并创建主站成功返回 true；异常返回 false</returns>
        public bool InitObj(string ip, int port)
        {
            try
            {
                if (client != null && client.Connected)
                {
                    client.Close();
                }
                client = new TcpClient
                {
                    SendTimeout = 1000,
                    //设置500毫秒有的时候写不进去
                    ReceiveTimeout = 1000
                };
                var ipaddress = IPAddress.Parse(ip);
                client.Connect(ipaddress, port);
                master = ModbusIpMaster.CreateIp(client);
            }
            catch (Exception e)
            {
                Close();
                return false;
            }
            return true;
        }
        #region 备用
        // 以下是早期用原始 TCP 直接发字符串（"a1"/"a3" 等）控制信号灯的写法，已被 Modbus 方案取代，
        // 仅保留作参考，不要直接调用。
        //public void InitObjOpenRed(string ip, int port)
        //{
        //    try
        //    {
        //        if (client1!= null)
        //        {
        //            client1.Close();
        //            client1.Dispose();
        //            client1 = null;
        //        }
        //        client1 = new TcpClient
        //        {
        //            SendTimeout = 1000,                 
        //            ReceiveTimeout = 1000
        //        };
        //        var ipaddress = IPAddress.Parse(ip);
        //        client1.Connect(ipaddress, port);
        //        using (NetworkStream stream = client1.GetStream())
        //        {
        //            string msg = "a1";
        //            byte[] sendBytes = Encoding.UTF8.GetBytes(msg);
        //            stream.Write(sendBytes, 0, sendBytes.Length);                  
        //        }
        //        client1.Close();
        //        client1.Dispose();
        //        client1 = null;
        //    }
        //    catch (Exception e)
        //    {
              
        //    }      
        //}
        //public void InitObjOpenGreen(string ip, int port)
        //{
        //    try
        //    {
        //        if (client2 != null)
        //        {
        //            client2.Close();
        //            client2.Dispose();
        //            client2 = null;
        //        }
        //        client2 = new TcpClient
        //        {
        //            SendTimeout = 1000,
        //            //设置500毫秒有的时候写不进去
        //            ReceiveTimeout = 1000
        //        };
        //        var ipaddress = IPAddress.Parse(ip);
        //        client2.Connect(ipaddress, port);
        //        using (NetworkStream stream = client2.GetStream())
        //        {
        //            string msg = "a3";
        //            byte[] sendBytes = Encoding.UTF8.GetBytes(msg);
        //            stream.Write(sendBytes, 0, sendBytes.Length);                 
        //        }
        //        client2.Close();
        //        client2.Dispose();
        //        client2 = null;
        //    }
        //    catch (Exception e)
        //    {
              
        //    }

        //}
        //public void InitObjCloseRed(string ip, int port)
        //{
        //    try
        //    {
        //        if (client3 != null)
        //        {
        //            client3.Close();
        //            client3.Dispose();
        //            client3 = null;
        //        }
        //        client3 = new TcpClient
        //        {
        //            SendTimeout = 1000,
        //            //设置500毫秒有的时候写不进去
        //            ReceiveTimeout = 1000
        //        };
        //        var ipaddress = IPAddress.Parse(ip);
        //        client3.Connect(ipaddress, port);
        //        using (NetworkStream stream = client3.GetStream())
        //        {
        //            string msg = "qg";
        //            byte[] sendBytes = Encoding.UTF8.GetBytes(msg);
        //            stream.Write(sendBytes, 0, sendBytes.Length);                   
        //        }
        //        client3.Close();
        //        client3.Dispose();
        //        client3 = null;
        //    }
        //    catch (Exception e)
        //    {
               
        //    }
        //}
        //public void InitObjCloseGreen(string ip, int port)
        //{
        //    try
        //    {
        //        if (client4 != null)
        //        {
        //            client4.Close();
        //            client4.Dispose();
        //            client4 = null;
        //        }
        //        client4 = new TcpClient
        //        {
        //            SendTimeout = 1000,
        //            //设置500毫秒有的时候写不进去
        //            ReceiveTimeout = 1000
        //        };
        //        var ipaddress = IPAddress.Parse(ip);
        //        client4.Connect(ipaddress, port);
        //        using (NetworkStream stream = client4.GetStream())
        //        {
        //            string msg = "qg";
        //            byte[] sendBytes = Encoding.UTF8.GetBytes(msg);
        //            stream.Write(sendBytes, 0, sendBytes.Length);                   
        //        }
        //        client4.Close();
        //        client4.Dispose();
        //        client4 = null;
        //    }
        //    catch (Exception e)
        //    {
                
        //    }

        //}
        #endregion

        /// <summary>
        /// 关闭并释放 TCP 连接，把 client 置空（下次 InitObj 会重新创建）。异常被忽略，保证关闭不影响主流程。
        /// </summary>
        public void Close()
        {
            try
            {
                client?.Close();
                client?.Dispose();
                client = null;
            }
            catch (Exception e)
            {

            }
        }
     
        /// <summary>
        /// 读输入寄存器（3x 区，AI 模拟量输入，只读）。
        /// </summary>
        /// <param name="ushortAdd">起始寄存器地址（相对地址，如 0 表示 AI 区首地址）</param>
        /// <param name="length">读取的寄存器个数</param>
        /// <returns>读到的原始 ushort 数组；通讯失败会抛异常，由上层捕获后重连</returns>
        public ushort[] ReadUshort_ReadOnly(ushort ushortAdd, ushort length)
        {
            //return master.ReadInputRegisters(ushortAdd, length);
            return master.ReadInputRegisters(1, ushortAdd, length);
        }
        /// <summary>
        /// 读保持寄存器（4x 区，读写区），例如 109 号起的握手区。
        /// </summary>
        /// <param name="ushortAdd">起始寄存器地址</param>
        /// <param name="length">读取的寄存器个数</param>
        /// <returns>读到的原始 ushort 数组</returns>
        public ushort[] ReadUshort_RW(ushort ushortAdd, ushort length)
        {
            return master.ReadHoldingRegisters(1, ushortAdd, length);
        }
        /// <summary>
        /// 读输入寄存器并拼成 float 数组（每个 float 占两个寄存器）。
        /// 实际读取 length*2 个寄存器，然后每两个（i, i+1）用 ModbusUtility.GetSingle 还原一个单精度浮点。
        /// </summary>
        /// <param name="floatAdd">起始寄存器地址</param>
        /// <param name="length">要读取的 float 个数（不是寄存器个数）</param>
        /// <returns>解析后的 float 数组，长度为 length</returns>
        public float[] ReadFloat_ReadOnly(ushort floatAdd, ushort length)
        {
            var arr = master.ReadInputRegisters(1, floatAdd, (ushort)(length * 2));
            List<float> list = new List<float>();
            for (int i = 0; i < arr.Length; i += 2)
            {
                var f = ModbusUtility.GetSingle(arr[i], arr[i + 1]);
                list.Add(f);
            }
            return list.ToArray();
        }
        /// <summary>
        /// 读保持寄存器并拼成 float 数组（每个 float 占两个寄存器），用法同 ReadFloat_ReadOnly，只是换到 4x 区。
        /// </summary>
        /// <param name="floatAdd">起始寄存器地址</param>
        /// <param name="length">要读取的 float 个数</param>
        /// <returns>解析后的 float 数组</returns>
        public float[] ReadFloat_RW(ushort floatAdd, ushort length)
        {
            var arr = master.ReadHoldingRegisters(1, floatAdd, (ushort)(length * 2));
            List<float> list = new List<float>();
            for (int i = 0; i < arr.Length; i += 2)
            {
                var f = ModbusUtility.GetSingle(arr[i], arr[i + 1]);
                list.Add(f);
            }
            return list.ToArray();
        }
        /// <summary>
        /// 向保持寄存器（4x 区）批量写 ushort 数组（功能码 0x10 写多寄存器）。
        /// </summary>
        /// <param name="add">起始寄存器地址</param>
        /// <param name="data">要写入的数据，从 add 起依次写入</param>
        /// <returns>写成功返回 true；发生异常返回 false</returns>
        public bool WriteUshort(ushort add, ushort[] data)
        {
            try
            {
                master.WriteMultipleRegisters(1, add, data);
            }
            catch (Exception e)
            {
                return false;
            }
            return true;
        }

        /// <summary>
        /// 向保持寄存器批量写 float 数组：每个 float 拆成低字在前、高字在后（lower, upper）写入。
        /// 注意部分车体点位的字节序相反，需改用 <see cref="WriteFloat01"/>。
        /// </summary>
        /// <param name="add">起始寄存器地址</param>
        /// <param name="fdata">要写入的 float 数组</param>
        /// <returns>写成功返回 true；发生异常返回 false</returns>
        public bool WriteFloat(ushort add, float[] fdata)
        {
            List<ushort> list = new List<ushort>();
            try
            {
                foreach (var item in fdata)
                {
                    byte[] bytes = BitConverter.GetBytes(item);
                    ushort upper = (ushort)BitConverter.ToInt16(bytes, 0);
                    ushort lower = (ushort)BitConverter.ToInt16(bytes, 2);
                    // 本方法按“低字在前、高字在后”的顺序排布（WriteFloat01 则相反）
                    list.Add(lower);
                    list.Add(upper);
                }
                master.WriteMultipleRegisters(1, add, list.ToArray());
            }
            catch (Exception e)
            {

                return false;
            }
            return true;
        }
        /// <summary>
        /// 写入货叉高度，需要写入13，14点位，按照WriteFloat方法发现写入数据写反了，需要upper在前，lower在后才是正确写入数据
        /// </summary>
        /// <param name="add">起始寄存器地址</param>
        /// <param name="fdata">要写入的 float 数组</param>
        /// <returns>写成功返回 true；发生异常返回 false</returns>
        public bool WriteFloat01(ushort add, float[] fdata)
        {
            List<ushort> list = new List<ushort>();
            try
            {
                foreach (var item in fdata)
                {
                    byte[] bytes = BitConverter.GetBytes(item);
                    ushort upper = (ushort)BitConverter.ToInt16(bytes, 0);
                    ushort lower = (ushort)BitConverter.ToInt16(bytes, 2);
                    //原先是lower在前，现该upper在前
                    list.Add(upper);
                    list.Add(lower);
                }
                master.WriteMultipleRegisters(1, add, list.ToArray());
            }
            catch (Exception ex)
            {

                return false;
            }
            return true;
        }
        /// <summary>
        /// 向线圈（0x 区）写单个位（功能码 0x05），用于开关量命令下发。
        /// </summary>
        /// <param name="add">线圈地址</param>
        /// <param name="value">true 为置位（ON），false 为复位（OFF）</param>
        /// <returns>写成功返回 true；发生异常返回 false</returns>
        public bool WriteSingleCoil(ushort add, bool value)
        {
            try
            {
                master.WriteSingleCoil(1, add, value);
            }
            catch (Exception ex)
            {

                return false;
            }
            return true;
        }
        /// <summary>
        /// 异步写多个线圈（功能码 0x0F）：从 add 起写两个位，第 1 位为给定值、第 2 位固定 false。
        /// 注意调用的是 Async 版本但未 await，发出即返回，不等 PLC 应答。
        /// </summary>
        /// <param name="add">起始线圈地址</param>
        /// <param name="value">第 1 个线圈的值</param>
        /// <returns>未抛异常即返回 true；异常返回 false</returns>
        public bool WriteMultipleCoilsAsync(ushort add, bool value)
        {
            try
            {
                master.WriteMultipleCoilsAsync(1, add, new bool[] { value, false });
            }
            catch (Exception ex)
            {

                return false;
            }
            return true;
        }
        /// <summary>
        /// 判断当前是否已连接车体（直接看 TcpClient.Connected，client 为空时视为未连接）。
        /// 注意该属性只反映最近一次收发时的状态，网络中途断开可能滞后。
        /// </summary>
        /// <returns>已连接返回 true，否则返回 false</returns>
        public bool IsConnnect()
        {
            try
            {
                return (client?.Connected) ?? false;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

      


    }
}
