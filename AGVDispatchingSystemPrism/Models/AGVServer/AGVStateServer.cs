using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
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
        /// 新增高度
        /// </summary>
        private int height { get; set; }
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
            AGVWebAPI = new AGVWebAPI();
        }

        public void StartService()
        {
            height = Model.agvinfo.ismapheight ? GlobalValues.GetSetting().MapNameHeight : 0;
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
                    var bArr_WR = ModbusPine.master.ReadCoils(slaveID, 111, 15);
                    BReadOnly112 = bArr_WR[0];
                    BReadOnly113 = bArr_WR[1];
                    BReadOnly114 = bArr_WR[2];
                    BReadOnly115 = bArr_WR[3];
                    BReadOnly122 = bArr_WR[10];
                    BReadOnly123 = bArr_WR[11];
                    Task.Delay(PineMath.MinTime).Wait();
                    var bRegister_WR = ModbusPine.master.ReadHoldingRegisters(slaveID, 109, 15);
                    ReadWrite110 = bRegister_WR[0];
                    ReadWrite111 = bRegister_WR[1];
                    ReadWrite112 = bRegister_WR[2];
                    ReadWrite114 = bRegister_WR[4];
                    ReadWrite115 = bRegister_WR[5];
                    ReadWrite116 = bRegister_WR[6];
                    ReadWrite119 = bRegister_WR[9];
                    ReadWrite120 = bRegister_WR[10];
                    ReadWrite121 = bRegister_WR[11];
                    ReadWrite122 = bRegister_WR[12];
                    ReadWrite123 = bRegister_WR[13];
                    ReadWrite124 = bRegister_WR[14];

                    //界面坐标更新
                    Coord_X = Math.Abs((AGVCoord_X + GlobalValues.GetSetting().OffsetX) * GlobalValues.GetSetting().StationProportionX);
                    Coord_Y = Math.Abs((AGVCoord_Y - GlobalValues.GetSetting().OffsetY) * GlobalValues.GetSetting().StationProportionY) + height;
                    //置信度
                    Confidence = AGVLocatingConfidence;
                    //低电量
                    LowBattery = BatteryPower <= GlobalValues.GetSetting().Lowbatteryvalve ? true : false;
                    //速度显示
                    AGVSpeed = Math.Abs(AGV_Speed_VX) + Math.Abs(AGV_Speed_VY);
                    //AGV本身报警
                    if (BFatalError == false && Berror == false)
                    {
                        Alarm = false;
                    }
                    else
                    {
                        Alarm = true;
                    }
                    MessagePush();
                }
                catch (Exception ex)
                {
                    //Model.logclass.Push($"AGV连接出现异常：{ex.Message}");
                    ModbusPine.Close();
                    Task.Delay(PineMath.MaxTime).Wait();
                }
            }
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
