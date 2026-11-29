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

namespace AGVDispatchingSystemPrism.Models
{
    public class PLCFINSServer : PLCParentServer
    {
        private EtherNetPLC etherNetPLC { get; set; }
        private short connect { get; set; } = -1;
        public PLCFINSServer(HardwarePLCInfo list) : base(list)
        {
        }
        public override bool? ReadValue(HardwarePointInfo item, object value, out object result)
        {
            lock (lockobj)
            {
                bool? b = null;
                result = null;
                try
                {
                    if (!GlobalValues.isClosing) return b;
                    if (connect < 0)
                    {
                        Close();
                        result = "进行尝试重连！";
                        var b1 = IsPing();
                        if (!b1) return b;
                        etherNetPLC = new EtherNetPLC();
                        connect = etherNetPLC.Link(hardwarePLCInfo.plcip, (short)hardwarePLCInfo.plcport, (short)PineMath.MaxMaxTime);
                        return b;
                    }
                    if (!string.IsNullOrEmpty(item.spoint))
                    {
                        switch (item.datatype)
                        {
                            case (int)PLCDataType.Two:
                                var data= etherNetPLC.GetDatas<int>(item.spoint, (short)item.length);
                                result = ByteModbusStringOne(data);
                                break;
                            case (int)PLCDataType.Three:
                                result = etherNetPLC.GetDatas<int>(item.spoint, (short)item.length)[0];
                                break;
                            case (int)PLCDataType.Five:
                                result = etherNetPLC.GetDatas<bool>(item.spoint, (short)item.length)[0];
                                break;
                            case (int)PLCDataType.Six:
                                result = etherNetPLC.GetDatas<Int16>(item.spoint, (short)item.length)[0];
                                break;
                            default:
                                break;
                        }
                    }
                }
                catch (Exception ex)
                {
                    connect = -1;
                    LogClass.Push($"方法ReadValue读取值-{value} 报错：{ex.Message}");
                    return b;
                }
                var result1 = $"{value}";
                var result2 = $"{result}";
                b = result1.ToLower() == result2.ToLower();
                Task.Delay(PineMath.MinMinTime).Wait();
                return b;
            }
        }

        public override bool Connected()
        {
            return connect < 0 == true ? false : true;
        }
        public override void Close()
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
        public override void WriteValue(HardwarePointInfo hardwarePointInfo, object objvalue)
        {
            lock (lockobj)
            {
                string value = $"{objvalue}";
                try
                {
                    if(!GlobalValues.isClosing) return;
                    if (connect < 0)
                    {
                        Close();
                        LogClass.Push($"进行尝试重连！");
                        var b1 = IsPing();
                        if (!b1) return ;
                        etherNetPLC = new EtherNetPLC();
                        connect = etherNetPLC.Link(hardwarePLCInfo.plcip, (short)hardwarePLCInfo.plcport, (short)PineMath.MaxMaxTime);
                        return;
                    }
                    if (!string.IsNullOrEmpty(value) && !string.IsNullOrEmpty(hardwarePointInfo.spoint))
                    {

                        switch (hardwarePointInfo.datatype)
                        {
                            case (int)PLCDataType.Two:
                                break;
                            case (int)PLCDataType.Three:
                                if (int.TryParse(value, out int result1))
                                {
                                    etherNetPLC.SetData(hardwarePointInfo.spoint, result1);
                                }
                                break;
                            case (int)PLCDataType.Five:
                                if (bool.TryParse(value, out bool result2))
                                {
                                    etherNetPLC.SetData(hardwarePointInfo.spoint, result2);
                                }
                                break;
                            case (int)PLCDataType.Six:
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
                    connect = -1;
                    LogClass.Push($"方法WriteValue写入值-【{value}】 报错：【{ex.Message}】");
                }
                return;
            }
        }
    }
}
