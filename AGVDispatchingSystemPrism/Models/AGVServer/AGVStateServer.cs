using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Model;
using AGVDispatchingSystemPrism.Properties;
using DryIoc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Shapes;

namespace AGVDispatchingSystemPrism.Models
{
    public partial class AGVStateServer
    {
        private const byte slaveID = 1;
        private const ushort readLenght = 100;
        private const ushort startAddress = 0;
        public AGVModel Model { get; set; }
        /// <summary>
        /// AGV IP地址
        /// </summary>
        private string ip { get; set; }
        /// <summary>
        /// AGV 客户端
        /// </summary>
        private int port { get; set; }
        /// <summary>
        /// 是否启用
        /// </summary>
        private bool isstart { get; set; }
        public ModbusPine ModbusPine { get; set; }
        public AGVWebAPI AGVWebAPI { get; set; }
        /// <summary>
        /// 报警开始时间
        /// </summary>
        public DateTime AlarmTime { get; set; }
        public AGVStateServer(AGVModel model) 
        {
            Model = model;
            ModbusPine = new ModbusPine();
            AGVWebAPI=new AGVWebAPI();
        }

        public void StartService()
        {
            if (!LoadDelayed()) return;
            if (isstart) return;
            isstart = true;
            ip = Model.agvinfo.agvip;
            port = Model.agvinfo.agvport;
            ModbusPine.InitObj(ip, port);
            AGVWebAPI.InitObj(ip, Model.agvinfo.controlapi, Model.agvinfo.navigationapi, Model.logclass, Model.agvinfo.otherapi);  //20240910
            Task.Factory.StartNew(() => { ReadFun(); });
            Model.AGVViewModel.Connected = ModbusPine?.IsConnnect() == true ? true : false;
        }


        public void StopService()
        {
            if (!isstart) return;
            isstart = false;
            ModbusPine?.Close();
            AGVWebAPI?.Close();
            Model.AGVViewModel.Connected = false;
        }

        /// <summary>
        /// 读取PLC数据
        /// </summary>
        public void ReadFun()
        {
            while (isstart)
            {
                try
                {
                    //连接
                    Connected = ModbusPine?.IsConnnect() == true ? true : false;
                    if (ModbusPine?.IsConnnect() != true)
                    {
                        if (!isstart) return;
                        ModbusPine?.InitObj(ip, port);
                        Task.Delay(PineMath.MaxTime).Wait();
                        continue;
                    }
                    Task.Delay(PineMath.MinTime).Wait();
                    var bArr_R = ModbusPine.master.ReadInputs(slaveID, startAddress, readLenght);
                    Task.Delay(PineMath.MinTime).Wait();
                    var arrRegister_R = ModbusPine.master.ReadInputRegisters(slaveID, startAddress, readLenght);
                    var bDecode = Decode_ReadOnlyState(bArr_R);
                    bDecode &= Decode_ReadOnlyRegister(arrRegister_R);
                    AGVState_DI_ReadOnly = ToString_ReadOnlyState_WithCN();
                    AGVState_AI_ReadOnly = ToString_AI_ReadOnly_WithCN();
                    Task.Delay(PineMath.MinTime).Wait();
                    var bArr_WR= ModbusPine.master.ReadCoils(slaveID, 109, 20);
                    BReadOnly109 = bArr_WR[0];

                    BReadOnly110 = bArr_WR[1];
                    BReadOnly111 = bArr_WR[2];

                    BReadOnly112 = bArr_WR[3];
                    BReadOnly113 = bArr_WR[4];

                    BReadOnly114 = bArr_WR[5];
                    BReadOnly115 = bArr_WR[6];

                    BReadOnly116 = bArr_WR[7];
                    BReadOnly117 = bArr_WR[8];

                    BReadOnly118 = bArr_WR[9];//心跳

                    BReadOnly119 = bArr_WR[10];
                    BReadOnly120 = bArr_WR[11];

                    BReadOnly121 = bArr_WR[12];
                    BReadOnly122 = bArr_WR[13];

                    BReadOnly123 = bArr_WR[14];
                    BReadOnly124 = bArr_WR[15];

                    BReadOnly125 = bArr_WR[16];
                    BReadOnly126 = bArr_WR[17];
                    Task.Delay(PineMath.MinTime).Wait();

                    var bRegister_WR = ModbusPine.master.ReadHoldingRegisters(slaveID, 109, 15);
                    ReadWrite109 = bRegister_WR[0];
                    ReadWrite110 = bRegister_WR[1];
                    ReadWrite111 = bRegister_WR[2];
                    ReadWrite112 = bRegister_WR[3];
                    ReadWrite113 = bRegister_WR[4];
                    ReadWrite114 = bRegister_WR[5];

                    ReadWrite115 = bRegister_WR[6];
                    ReadWrite115_bit1 = (ushort)(BinarySystem(ReadWrite115, 0) == true ? 1 : 0);
                    ReadWrite115_bit2 = (ushort)(BinarySystem(ReadWrite115, 1) == true ? 1 : 0);
                    ReadWrite115_bit3 = (ushort)(BinarySystem(ReadWrite115, 2) == true ? 1 : 0);
                    ReadWrite115_bit4 = (ushort)(BinarySystem(ReadWrite115, 3) == true ? 1 : 0);
                    ReadWrite115_bit5 = (ushort)(BinarySystem(ReadWrite115, 4) == true ? 1 : 0);
                    ReadWrite115_bit6 = (ushort)(BinarySystem(ReadWrite115, 5) == true ? 1 : 0);
                    ReadWrite115_bit7 = (ushort)(BinarySystem(ReadWrite115, 6) == true ? 1 : 0);
                    ReadWrite115_bit8 = (ushort)(BinarySystem(ReadWrite115, 7) == true ? 1 : 0);
                    ReadWrite115_bit9 = (ushort)(BinarySystem(ReadWrite115, 8) == true ? 1 : 0);
                    ReadWrite115_bit10 = (ushort)(BinarySystem(ReadWrite115, 9) == true ? 1 : 0);
                    ReadWrite115_bit11 = (ushort)(BinarySystem(ReadWrite115, 10) == true ? 1 : 0);
                    ReadWrite115_bit12 = (ushort)(BinarySystem(ReadWrite115, 11) == true ? 1 : 0);
                    ReadWrite115_bit13 = (ushort)(BinarySystem(ReadWrite115, 12) == true ? 1 : 0);
                    ReadWrite115_bit14 = (ushort)(BinarySystem(ReadWrite115, 13) == true ? 1 : 0);
                    ReadWrite115_bit15 = (ushort)(BinarySystem(ReadWrite115, 14) == true ? 1 : 0);
                    ReadWrite115_bit16 = (ushort)(BinarySystem(ReadWrite115, 15) == true ? 1 : 0);

                    //ReadWrite116 = bRegister_WR[7];
                    //ReadWrite117 = bRegister_WR[8];
                    //ReadWrite118 = bRegister_WR[9];

                    ReadWrite119 = bRegister_WR[10];
                    ReadWrite120 = bRegister_WR[11];
                    ReadWrite121 = bRegister_WR[12];
                    ReadWrite122 = bRegister_WR[13];
                    ReadWrite123 = bRegister_WR[14];
                    //ReadWrite124 = bRegister_WR[14];

 
                    //界面坐标更新
                    Coord_X = Math.Abs((AGVCoord_X + GlobalValues.GetSetting().OffsetX) * GlobalValues.GetSetting().StationProportionX);
                    Coord_Y = Math.Abs((AGVCoord_Y - GlobalValues.GetSetting().OffsetY) * GlobalValues.GetSetting().StationProportionY);
                    //置信度
                    Confidence = AGVLocatingConfidence;
                    //低电量
                    LowBattery = BatteryPower <= GlobalValues.GetSetting().Lowbatteryvalve ? true : false;
                    //速度显示
                    AGVSpeed = Math.Abs(AGV_Speed_VX) + Math.Abs(AGV_Speed_VY);
                    //AGV本身报警
                    if (BFatalError == false && Berror == false)//plc是3，那就不报警&& ReadWrite110 == (int)PLCStateEnum.Three
                    {
                        Alarm = false;
                    }
                    else
                    {
                        Alarm = true;
                    }
                    MessagePush();

                    //20240514,配合agv看板使用
                    var agvinfo = GlobalValues.GetData().FirstOrDefault<AgvInfo>(x => x.agvip == ip);
                    if (agvinfo != null)
                    {
                        AGVNewClass aGVNewClass = new AGVNewClass()
                        {
                            Connected_Info = Connected == true ? true : false,//20240822
                            AGVSpeed = AGVSpeed,
                            BatteryPower = BatteryPower,
                            X = AGVCoord_X,
                            Y = AGVCoord_Y,
                            Angle = AGVCoord_A,
                            Alarm = Alarm,
                        };
                        string value = Newtonsoft.Json.JsonConvert.SerializeObject(aGVNewClass);
                        if (agvinfo.remark != value)
                        {
                            agvinfo.remark = value;
                            GlobalValues.GetData().UpdateEntityField<AgvInfo>(agvinfo, "remark");
                        }
                    }
                }
                catch (Exception ex)
                {
                    //Model.logclass.Push($"AGV连接出现异常：{ex.Message}");
                    ModbusPine.Close();
                    Task.Delay(PineMath.MaxTime).Wait();
                }
            }
        }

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
        /// 报警信息推送 20240830
        /// </summary>
        private void MessagePush()
        {
            bool isalarm = OldFatalErrorCode == 0 & OldErrorCode == 0 & OldWarningCode == 0;
            bool isagvalarm = FatalErrorCode == 0 & ErrorCode == 0 & WarningCode == 0;
            if (isagvalarm != isalarm)
            {
                string message = null;
                if (isagvalarm)
                {
                    AgvAlarmRecordInfo agvAlarmRecordInfo = new AgvAlarmRecordInfo()
                    {
                        devid = Model.agvinfo.devid,
                        agvip = Model.agvinfo.agvip,
                        systemtype = (int)SystemType.One,
                        isnormal = true,
                        createtime = StringProcess.NowTime,
                    };
                    GlobalValues.GetData().Insert<AgvAlarmRecordInfo>(agvAlarmRecordInfo);
                }
                else
                {
                    message = $"异常报警:";
                    var ts = DateTime.Now - AlarmTime;
                    int alarmtime = ts.Minutes * 60 + ts.Seconds;
                    if (GlobalValues.GetSetting().AlarmTime >= alarmtime)
                    {
                        return;
                    }
                    var lists = GlobalValues.GetData().Query<AgvAlarmInfo>(x => x.alarmcode == FatalErrorCode || x.alarmcode == ErrorCode || x.alarmcode == WarningCode);
                    if (lists.Count == 0)
                    {
                        return;
                    }
                    foreach (var list in lists)
                    {
                        message = message + $"[{list.remark}]";
                    }
                    AgvAlarmRecordInfo agvAlarmRecordInfo = new AgvAlarmRecordInfo()
                    {
                        devid = Model.agvinfo.devid,
                        agvip = Model.agvinfo.agvip,
                        systemtype = (int)SystemType.One,
                        isnormal = false,
                        msg = message,
                        createtime = StringProcess.NowTime,
                    };
                    GlobalValues.GetData().Insert<AgvAlarmRecordInfo>(agvAlarmRecordInfo);
                }
            }
            AlarmTime = DateTime.Now;
            OldFatalErrorCode = FatalErrorCode;
            OldErrorCode = ErrorCode;
            OldWarningCode = WarningCode;
        }


        /// <summary>
        /// 检查网络是否通讯正常
        /// </summary>
        /// <returns></returns>
        private bool LoadDelayed()
        {
            bool b = false;
            try
            {
                Ping ping = new Ping();
                PingOptions options = new PingOptions
                {
                    DontFragment = true
                };
                //测试数据
                string data = Model.agvinfo.agvip;
                byte[] buffer = Encoding.ASCII.GetBytes(data);
                //设置超时时间
                int timeout = 3000;
                //调用同步 send 方法发送数据,将返回结果保存至PingReply实例
                PingReply reply = null;
                reply = ping.Send(data, timeout, buffer, options);
                if (reply.Status == IPStatus.Success)
                {
                    b = true;
                }
            }
            catch (Exception ex)
            {

            }
            return b;
        }

        /// <summary>
        ///重定位
        /// </summary>
        /// <returns></returns>
        public bool QueHome()
        {
            return AGVWebAPI.QueHome();
        }




    }
}
