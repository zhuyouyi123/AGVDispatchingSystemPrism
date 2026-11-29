using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using ImTools;
using S7.Net;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    public class PLCS7Server : PLCParentServer
    {
        private const int StartLength = 2;
        private Plc plc { get; set; }
        public PLCS7Server(HardwarePLCInfo list) : base(list)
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
                    if (plc?.IsConnected != true)
                    {
                        Close();
                        result = "进行尝试重连！";
                        var b1 = IsPing();
                        if (!b1) return b;
                        plc = new Plc((CpuType)hardwarePLCInfo.s7plctype, hardwarePLCInfo.plcip, (short)hardwarePLCInfo.rack, (short)hardwarePLCInfo.slot);
                        plc.ReadTimeout = PineMath.MidTime;
                        plc.WriteTimeout = PineMath.MidTime;
                        plc.Open();
                        return b;
                    }
                    if (item.datatype == (int)PLCDataType.Four)
                    {
                        var b1 = plc.Read((DataType)item.dbdatatype, item.dborarea,
                            item.point, VarType.Bit, 1, (byte)item.bitpoint);
                        result = (bool)b1;
                    }
                    else
                    {
                        var bs = plc.ReadBytes((DataType)item.dbdatatype, item.dborarea,
                                 item.point, item.length);
                        switch (item.datatype)
                        {
                            case (int)PLCDataType.One:
                                result = ByteConvertS7String(bs);
                                break;
                            case (int)PLCDataType.Two:
                                result = ByteConvertString(bs);
                                break;
                            case (int)PLCDataType.Three:
                                result = Conversion(bs);
                                break;
                            case (int)PLCDataType.Five:
                                result = bs[0] == 1;
                                break;
                            default:
                                break;
                        }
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
        public override bool Connected()
        {
            return plc?.IsConnected == true ? true : false;
        }
        public override void Close()
        {
            plc?.Close();
            plc = null;
        }
        public override void WriteValue(HardwarePointInfo hardwarePointInfo, object objvalue)
        {
            lock (lockobj)
            {
                string value = $"{objvalue}";
                try
                {
                    if (!GlobalValues.isClosing) return;
                    if (plc?.IsConnected != true)
                    {

                        Close();
                        LogClass.Push($"进行尝试重连！");
                        var b1 = IsPing();
                        if (!b1) return ;
                        plc = new Plc((CpuType)hardwarePLCInfo.s7plctype, hardwarePLCInfo.plcip, (short)hardwarePLCInfo.rack, (short)hardwarePLCInfo.slot);
                        plc.Open();
                        return;
                    }
                    switch (hardwarePointInfo.datatype)
                    {
                        case (int)PLCDataType.One:
                            var bs1 = WriteS7String(value, hardwarePointInfo.length);
                            plc.WriteBytes((DataType)hardwarePointInfo.dbdatatype, hardwarePointInfo.dborarea, hardwarePointInfo.point, bs1);
                            break;
                        case (int)PLCDataType.Two:
                            var bs2 = WriteString(value);
                            plc.WriteBytes((DataType)hardwarePointInfo.dbdatatype, hardwarePointInfo.dborarea, hardwarePointInfo.point, bs2);
                            break;
                        case (int)PLCDataType.Three:
                            if (int.TryParse(value, out int ivalue))
                            {
                                var bs3 = WriteInt(ivalue);
                                plc.WriteBytes((DataType)hardwarePointInfo.dbdatatype, hardwarePointInfo.dborarea, hardwarePointInfo.point, bs3);
                            }
                            break;
                        case (int)PLCDataType.Four:
                            if (bool.TryParse(value, out bool bvalue))
                            {
                                plc.WriteBit((DataType)hardwarePointInfo.dbdatatype, hardwarePointInfo.dborarea, hardwarePointInfo.point,
                                    hardwarePointInfo.bitpoint, bvalue);
                            }
                            break;
                        case (int)PLCDataType.Five:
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
                Task.Delay(PineMath.MinMinTime).Wait();
                return;
            }
        }
    }
}
