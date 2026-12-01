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
    /// <summary>
    /// AGV 车体通讯状态服务（分部类的主文件）。
    /// 每台 AGV 由 <see cref="AGVModel"/> 持有一个实例，本类负责三件事：
    /// 1）通过 Modbus TCP（<see cref="ModbusPine"/>）连接车体 PLC，在后台线程里周期性轮询整车寄存器区；
    /// 2）把读到的原始寄存器值解码为业务状态：坐标、电量、温度、当前站点、定位/导航状态、报警码等；
    /// 3）通过车体自带 HTTP 接口（<see cref="AGVWebAPI"/>）下发导航、重定位、语音等命令。
    /// 其余分部文件按寄存器类型拆开：_Prop.cs（公共/读写属性）、_Prop_AI_Read.cs（AI 模拟量输入）、
    /// _Prop_DI_ReadOnly.cs（DI 数字量输入）、_Prop_DO_RW.cs（DO 数字量输出）、_Prop_ToWrite.cs（0x/4x 区 109 起的握手镜像）。
    /// </summary>
    public partial class AGVStateServer
    {
        /// <summary>Modbus 从站号，车体 PLC 固定为 1。</summary>
        private const byte slaveID = 1;
        /// <summary>单次批量读取的长度（从 startAddress 起连续读 100 个寄存器/线圈）。</summary>
        private const ushort readLenght = 100;
        /// <summary>批量读取的起始地址，AI 模拟量输入区从 0 号地址开始。</summary>
        private const ushort startAddress = 0;
        /// <summary>所属的 AGV 业务模型，解码出的状态最终都回写到它（界面显示、路径、日志）。</summary>
        public AGVModel Model { get; set; }
        /// <summary>
        /// AGV IP地址
        /// </summary>
        private string ip { get; set; }
        /// <summary>
        /// AGV 车体 Modbus TCP 端口（取 agvinfo.agvport）
        /// </summary>
        private int port { get; set; }
        /// <summary>
        /// 轮询服务是否已启动，是 ReadFun 后台循环 while(isstart) 的运行开关
        /// </summary>
        private bool isstart { get; set; }
        /// <summary>Modbus TCP 通讯底层，负责寄存器/线圈的读写与重连。</summary>
        public ModbusPine ModbusPine { get; set; }
        /// <summary>车体自带 HTTP 接口封装，负责导航下发、重定位、播放语音等业务命令。</summary>
        public AGVWebAPI AGVWebAPI { get; set; }
        /// <summary>
        /// 报警开始时间
        /// </summary>
        public DateTime AlarmTime { get; set; }
        /// <summary>
        /// 构造函数：绑定所属 AGV 模型，同时创建底层通讯对象（尚未连接车体）。
        /// </summary>
        /// <param name="model">拥有本实例的 AGV 业务模型</param>
        public AGVStateServer(AGVModel model) 
        {
            Model = model;
            ModbusPine = new ModbusPine();
            AGVWebAPI=new AGVWebAPI();
        }

        /// <summary>
        /// 启动车体通讯服务：先 ping 一次车体确认网络通，再建立 Modbus 与 HTTP 连接，
        /// 最后开一个后台任务执行 ReadFun 轮询循环。重复调用会被 isstart 拦住，不会起第二个线程。
        /// </summary>
        public void StartService()
        {
            // 网络不通（ping 失败）就不启动，避免后台线程空转刷日志
            if (!LoadDelayed()) return;
            // 已经启动过则直接返回，保证只有一个轮询线程
            if (isstart) return;
            isstart = true;
            // 连接参数统一从数据库中该车的配置读取
            ip = Model.agvinfo.agvip;
            port = Model.agvinfo.agvport;
            ModbusPine.InitObj(ip, port);
            // HTTP 接口分控制/导航/其他三路端口，20240910 新增 otherAPI（语音等）
            AGVWebAPI.InitObj(ip, Model.agvinfo.controlapi, Model.agvinfo.navigationapi, Model.logclass, Model.agvinfo.otherapi);  //20240910
            // 轮询放到线程池任务里跑，不阻塞调用方（界面线程）
            Task.Factory.StartNew(() => { ReadFun(); });
            Model.AGVViewModel.Connected = ModbusPine?.IsConnnect() == true ? true : false;
        }


        /// <summary>
        /// 停止通讯服务：关闭 isstart 让轮询线程自然退出，并断开 Modbus 与 HTTP 连接。
        /// </summary>
        public void StopService()
        {
            if (!isstart) return;
            isstart = false;
            ModbusPine?.Close();
            AGVWebAPI?.Close();
            Model.AGVViewModel.Connected = false;
        }

        /// <summary>
        /// 车体状态轮询主循环（运行在 StartService 开出的后台线程中）。
        /// 每一轮按“DI 数字量输入 → AI 模拟量输入 → 线圈（109 起 20 个）→ 保持寄存器（109 起 15 个）”的顺序
        /// 整块读取车体寄存器区，解码为业务属性后刷新界面/路径/报警，并把状态序列化给 AGV 看板。
        /// 断线时重连并等待 MaxTime(1 秒)，任何异常都会关闭连接后重试，循环不会退出除非 isstart 置 false。
        /// </summary>
        public void ReadFun()
        {
            while (isstart)
            {
                try
                {
                    //连接
                    // 先用 IsConnnect 判断链路状态；连接类属性 Connected 会级联刷新界面上的在线灯
                    Connected = ModbusPine?.IsConnnect() == true ? true : false;
                    if (ModbusPine?.IsConnnect() != true)
                    {
                        // 断线：重建 TcpClient 等 1 秒后进入下一轮，避免高频重连打爆车体
                        if (!isstart) return;
                        ModbusPine?.InitObj(ip, port);
                        Task.Delay(PineMath.MaxTime).Wait();
                        continue;
                    }
                    // 两次读取之间留 100ms 间隔，给车体 PLC 处理时间，防止响应超时
                    Task.Delay(PineMath.MinTime).Wait();
                    // DI 数字量输入区：从 0 号地址连续读 100 个离散输入（bool 数组）
                    var bArr_R = ModbusPine.master.ReadInputs(slaveID, startAddress, readLenght);
                    Task.Delay(PineMath.MinTime).Wait();
                    // AI 模拟量输入区：从 0 号地址连续读 100 个输入寄存器（ushort 数组，含浮点拆分的高低字）
                    var arrRegister_R = ModbusPine.master.ReadInputRegisters(slaveID, startAddress, readLenght);
                    // 两块区都解码成功才算本轮有效（&= 保证任一失败即整体失败）
                    var bDecode = Decode_ReadOnlyState(bArr_R);
                    bDecode &= Decode_ReadOnlyRegister(arrRegister_R);
                    // 生成给界面/日志看的中文状态文本快照
                    AGVState_DI_ReadOnly = ToString_ReadOnlyState_WithCN();
                    AGVState_AI_ReadOnly = ToString_AI_ReadOnly_WithCN();
                    Task.Delay(PineMath.MinTime).Wait();
                    // 线圈区：109 号起 20 个，对应中转输送线对接信号与左右辊道进/出料信号
                    var bArr_WR= ModbusPine.master.ReadCoils(slaveID, 109, 20);
                    // 线圈数组中下标 0 对应 109 号线圈，依次对应一一赋值到 BReadOnly109~126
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

                    // 保持寄存器区：109 号起 15 个，既有只读反馈（定位完成、PLC 状态等）也有调度下发的命令镜像
                    var bRegister_WR = ModbusPine.master.ReadHoldingRegisters(slaveID, 109, 15);
                    ReadWrite109 = bRegister_WR[0];
                    ReadWrite110 = bRegister_WR[1];
                    ReadWrite111 = bRegister_WR[2];
                    ReadWrite112 = bRegister_WR[3];
                    ReadWrite113 = bRegister_WR[4];
                    ReadWrite114 = bRegister_WR[5];

                    ReadWrite115 = bRegister_WR[6];
                    // 115 号寄存器是一个“位打包”字的各传感器状态，按 bit0~bit15 拆成独立属性便于界面绑定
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
                    // 车体坐标 → 界面坐标：先按 OffsetX/OffsetY 平移，再乘 StationProportionX/Y 比例缩放，取绝对值防止负值越界
                    Coord_X = Math.Abs((AGVCoord_X + GlobalValues.GetSetting().OffsetX) * GlobalValues.GetSetting().StationProportionX);
                    Coord_Y = Math.Abs((AGVCoord_Y - GlobalValues.GetSetting().OffsetY) * GlobalValues.GetSetting().StationProportionY);
                    //置信度
                    Confidence = AGVLocatingConfidence;
                    //低电量
                    // 电量低于设置的低电量阈值即标记低电量，供任务分配时避开该车
                    LowBattery = BatteryPower <= GlobalValues.GetSetting().Lowbatteryvalve ? true : false;
                    //速度显示
                    // 合成速度为 X/Y 两方向速度绝对值之和（车体只给分速度，没有直接给合速度）
                    AGVSpeed = Math.Abs(AGV_Speed_VX) + Math.Abs(AGV_Speed_VY);
                    //AGV本身报警
                    // 只要 Fatal 或 Error 任一存在就算报警（Warning 不计入）
                    if (BFatalError == false && Berror == false)//plc是3，那就不报警&& ReadWrite110 == (int)PLCStateEnum.Three
                    {
                        Alarm = false;
                    }
                    else
                    {
                        Alarm = true;
                    }
                    // 有新报警/报警解除时写一条报警记录（内部做了去重与最短间隔判断）
                    MessagePush();

                    //20240514,配合agv看板使用
                    // 按 IP 找到数据库里该车的 AgvInfo，把最新状态序列化进 remark 字段供看板读取；
                    // 只有内容变化时才更新，避免每轮轮询都写库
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
                    // 任意通讯异常：直接关连接，1 秒后由循环开头重新 InitObj 重连
                    //Model.logclass.Push($"AGV连接出现异常：{ex.Message}");
                    ModbusPine.Close();
                    Task.Delay(PineMath.MaxTime).Wait();
                }
            }
        }

        /// <summary>
        /// 取一个 16 位无符号整数的某一位（bitpoint 从 0 开始，0 为最低位）。
        /// 先把数值转成二进制字符串并左补 0 到 16 位，再取第 (15 - bitpoint) 个字符，
        /// 用于把“位打包”的寄存器字（如 115 号各传感器状态）拆成单个 bool 信号。
        /// </summary>
        /// <param name="result">待拆位的 16 位寄存器原始值</param>
        /// <param name="bitpoint">位序号，0 表示最低位（bit0）</param>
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
        /// 报警信息推送 20240830。
        /// 比较本轮与上一轮的 Fatal/Error/Warning 三个错误码组合是否发生变化：
        /// 由“有报警”变为“无报警”时补一条恢复正常记录；由“无报警”变为“有报警”时，
        /// 查报警码表拼出中文报警内容并写一条异常记录（距上次报警不足设定间隔则跳过，做去抖）。
        /// 每轮结束都会刷新 Old* 三个旧码，作为下一轮的比较基准。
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
        /// 检查网络是否通讯正常。
        /// 用 Ping 向车体 IP 发送一次带数据的 ICMP 请求（超时 3 秒），
        /// 只有返回 IPStatus.Success 才认为网络可达；任何异常都按不可达处理。
        /// </summary>
        /// <returns>车体 IP 可达返回 true，不可达或 ping 异常返回 false</returns>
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
        /// 重定位
        /// </summary>
        /// <returns>车体应答正常返回 true；接口未连接或应答异常返回 false</returns>
        public bool QueHome()
        {
            // 转调车体 HTTP 接口的控制通道 API 2003，让车体确认当前定位
            return AGVWebAPI.QueHome();
        }




    }
}
