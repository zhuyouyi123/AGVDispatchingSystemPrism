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
    public class PLCModbusServer : PLCParentServer
    {
        private TcpClient client { get; set; }
        private ModbusIpMaster master { get; set; }

        public PLCModbusServer(HardwarePLCInfo list) : base(list)
        {

        }

        public override bool ReadValue(HardwarePointInfo item, object value, out object result)
        {
            lock (lockobj)
            {
                bool b = false;
                result = null;
                try
                {
                    if (!GlobalValues.isClosing) return b;
                    if (!Connected())
                    {
                        Close();
                        result = "进行尝试重连！";
                        InitObj(hardwarePLCInfo.plcip, hardwarePLCInfo.plcport);
                        return b;
                    }
                    switch (item.modbusarea)
                    {
                        case (int)ModbusAreaType.One:
                            result = master.ReadCoils((byte)hardwarePLCInfo.mdslave, (ushort)item.point, (ushort)item.length)[0];
                            break;
                        case (int)ModbusAreaType.Two:
                            result = master.ReadInputs((byte)hardwarePLCInfo.mdslave, (ushort)item.point, (ushort)item.length)[0];
                            break;
                        case (int)ModbusAreaType.Three:
                            result = master.ReadInputRegisters((byte)hardwarePLCInfo.mdslave, (ushort)item.point, (ushort)item.length)[0];
                            break;
                        case (int)ModbusAreaType.Four:
                            var data = master.ReadHoldingRegisters((byte)hardwarePLCInfo.mdslave, (ushort)item.point, (ushort)item.length);
                            if (item.datatype == (int)PLCDataType.Three)
                            {
                                result = data[0];
                            }
                            if (item.datatype == (int)PLCDataType.Two)
                            {
                                result = ByteModbusStringOne(data);
                            }
                            if (item.datatype == (int)PLCDataType.Six)
                            {
                                result = ByteModbusStringTwo(data);
                            }
                            if (item.datatype == (int)PLCDataType.Five)
                            {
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
                    LogClass.Push($"方法ReadValue读取值-{value} 报错：{ex.Message}");
                    Close();
                    return b;
                }
                var result1 = $"{value}";
                var result2 = $"{result}";
                b = result1.ToLower() == result2.ToLower();
                Task.Delay(PineMath.MinMinTime).Wait();
                return b;
            }

        }

        public override void WriteValue(HardwarePointInfo hardwarePointInfo, object objvalue)
        {
            lock (lockobj)
            {
                string value = $"{objvalue}";
                try
                {
                    if (!GlobalValues.isClosing) return ;
                    if (!Connected())
                    {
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
                    switch (hardwarePointInfo.modbusarea)
                    {
                        case (int)ModbusAreaType.One:
                            if (bool.TryParse(value, out bool result1))
                            {
                                master.WriteSingleCoil((byte)hardwarePLCInfo.mdslave, (ushort)hardwarePointInfo.point, result1);
                            }
                            break;
                        case (int)ModbusAreaType.Four:
                            if (hardwarePointInfo.datatype == (int)PLCDataType.Three)
                            {
                                if (int.TryParse(value, out int result2))
                                {
                                    master.WriteSingleRegister((byte)hardwarePLCInfo.mdslave, (ushort)hardwarePointInfo.point, (ushort)result2);
                                }
                            }
                            if (hardwarePointInfo.datatype == (int)PLCDataType.Two)
                            {
                                if (string.IsNullOrEmpty(value))
                                {
                                    ushort[] outShort = new ushort[hardwarePointInfo.length];
                                    master.WriteMultipleRegisters((byte)hardwarePLCInfo.mdslave, (ushort)hardwarePointInfo.point, outShort);
                                }
                                else
                                {
                                    var bytes = WriteString(value);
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
                                        var ushrt = BitConverter.ToUInt16(bytes, i * 2);
                                        outShort.Add(ushrt);
                                    }
                                    ushort[] outShorts = new ushort[hardwarePointInfo.length];
                                    if (outShort.Count() <= hardwarePointInfo.length)
                                    {
                                        for (int i = 0; i < outShort.Count(); i++)
                                        {
                                            outShorts[i] = outShort[i];
                                        }
                                        master.WriteMultipleRegisters((byte)hardwarePLCInfo.mdslave, (ushort)hardwarePointInfo.point, outShorts);
                                    }
                                }
                            }
                            if (hardwarePointInfo.datatype == (int)PLCDataType.Five)
                            {
                                if (bool.TryParse(value, out bool result3))
                                {
                                    var data = master.ReadHoldingRegisters((byte)hardwarePLCInfo.mdslave, (ushort)hardwarePointInfo.point, (ushort)hardwarePointInfo.length);
                                    var d = data[0];
                                    bool b = SystemBinary(d, hardwarePointInfo.bitpoint, result3, out int wresult);
                                    if (b)
                                    {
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
                Task.Delay(PineMath.MinMinTime).Wait();
                return;
            }
        }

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


        public override bool Connected()
        {
            return client?.Connected == true ? true : false;
        }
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
