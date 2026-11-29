using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using S7.Net.Types;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static MCProtocol.Mitsubishi;

namespace AGVDispatchingSystemPrism.Models
{
    public class PLCSMCServer : PLCParentServer
    {
        private const int StartLength = 2;
        McProtocolTcp mcProtocolTcp { get; set; }
        public PLCSMCServer(HardwarePLCInfo list) : base(list)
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
                    if (!Connected())
                    {
                        Close();
                        result = "进行尝试重连！";
                        var b1 = IsPing();
                        if (!b1) return b;
                        mcProtocolTcp = new McProtocolTcp(hardwarePLCInfo.plcip, hardwarePLCInfo.plcport, (McFrame)hardwarePLCInfo.mctype);
                        mcProtocolTcp.Open().GetAwaiter().GetResult();
                        return b;
                    }
                    int[] oData = new int[item.length];
                    byte[] bs = null;
                    if(string.IsNullOrEmpty(item.spoint))
                    {
                        bs = mcProtocolTcp.ReadDeviceBlock((PlcDeviceType)item.mcarea, item.point, item.length, oData).GetAwaiter().GetResult();
                    }
                    else
                    {
                        bs = mcProtocolTcp.ReadDeviceBlock(item.spoint, item.length, oData).GetAwaiter().GetResult();
                    }
                    switch (item.datatype)
                    {
                        case (int)PLCDataType.One:
                            result = ByteConvertS7String(bs);
                            break;
                        case (int)PLCDataType.Two:
                            result = ByteConvertString(bs);
                            break;
                        case (int)PLCDataType.Three:
                            result = oData[0];
                            break;
                        case (int)PLCDataType.Four:
                            result = oData[item.bitpoint] > 0;
                            break;
                        case (int)PLCDataType.Five:
                            var readvalue = mcProtocolTcp.GetBitDevice((PlcDeviceType)item.mcarea, item.point, item.length, oData).GetAwaiter().GetResult();
                            result = oData[0] == 1;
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
        public override bool Connected()
        {
            return mcProtocolTcp?.Connected == true ? true : false;
        }
        public override void Close()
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
        public override void WriteValue(HardwarePointInfo hardwarePointInfo, object objvalue)
        {
            lock (lockobj)
            {
                string value = $"{objvalue}";
                try
                {
                    if (!GlobalValues.isClosing) return;
                    if (!Connected())
                    {
                        Close();
                        LogClass.Push($"进行尝试重连！");
                        var b1 = IsPing();
                        if (!b1) return ;
                        mcProtocolTcp = new McProtocolTcp(hardwarePLCInfo.plcip, hardwarePLCInfo.plcport, (McFrame)hardwarePLCInfo.mctype);
                        mcProtocolTcp.Open().GetAwaiter().GetResult();
                        return;
                    }
                    switch (hardwarePointInfo.datatype)
                    {
                        case (int)PLCDataType.One:
                            var bs1 = WriteS7String(value, hardwarePointInfo.length);
                            mcProtocolTcp.WriteDeviceBlock((PlcDeviceType)hardwarePointInfo.mcarea, hardwarePointInfo.point,
                                   hardwarePointInfo.length, bs1).GetAwaiter().GetResult();
                            break;
                        case (int)PLCDataType.Two:
                            var bs2 = WriteString(value);
                            mcProtocolTcp.WriteDeviceBlock((PlcDeviceType)hardwarePointInfo.mcarea, hardwarePointInfo.point,
                                    hardwarePointInfo.length, bs2).GetAwaiter().GetResult();
                            break;
                        case (int)PLCDataType.Three:
                            if (int.TryParse(value, out int ivalue))
                            {
                                int[] bs3 = new int[1] { ivalue };
                                mcProtocolTcp.WriteDeviceBlock((PlcDeviceType)hardwarePointInfo.mcarea, hardwarePointInfo.point,
                                    hardwarePointInfo.length, bs3).GetAwaiter().GetResult();
                            }
                            break;
                        case (int)PLCDataType.Four:
                            if (bool.TryParse(value, out bool bvalue))
                            {
                                int intvalue = bvalue ? 1 : 0;
                                int[] bs4 = new int[1] { intvalue };
                                mcProtocolTcp.WriteDeviceBlock((PlcDeviceType)hardwarePointInfo.mcarea, hardwarePointInfo.point,
                                     hardwarePointInfo.length, bs4).GetAwaiter().GetResult();
                            }
                            break;
                        case (int)PLCDataType.Five:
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
                Task.Delay(PineMath.MinMinTime).Wait();
                return;
            }
        }
    }
}
