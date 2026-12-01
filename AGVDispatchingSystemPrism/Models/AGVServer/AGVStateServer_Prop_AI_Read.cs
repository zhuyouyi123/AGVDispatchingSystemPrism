using AGVDispatchingSystemEFModel;
using Modbus.Utility;
using System;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    /// <summary>
    /// AI（模拟量输入）只读属性表（分部类），数据来自 Modbus 输入寄存器区（3x，从 0 号地址起连续 100 个）。
    /// 与 AGVStateServer.cs 的关系：ReadFun 里的 ReadInputRegisters 读出整块 ushort 数组后，
    /// 交给本文件的 Decode_ReadOnlyRegister 按 ADD_AI 中的地址表逐项解码到这里的属性。
    /// 解码规则：单寄存器为无符号 16 位整数（站点号、电量、错误码等）；
    /// 浮点量为连续两个寄存器拼成 IEEE754 单精度（高字在前、低字在后，由 ModbusUtility.GetSingle 完成）；
    /// 角度寄存器存的是弧度，需乘 rad2Degree 换算成度。
    /// </summary>
    public partial class AGVStateServer
    {
        /// <summary>车体实时 X 坐标（m），由 0、1 两个寄存器拼成 float</summary>
        public float AGVCoord_X { get; set; }
        /// <summary>车体实时 Y 坐标（m），由 2、3 两个寄存器拼成 float</summary>
        public float AGVCoord_Y { get; set; }
        /// <summary>车体姿态角（度），寄存器存弧度，解码时乘 180/π</summary>
        public float AGVCoord_A { get; set; }
        /// <summary>车体当前正在导航去往的站点号</summary>
        public ushort AGVNavigatingStation { get; set; }
        /// <summary>定位状态（0 失败 / 1 定位正确 / 2 重定位中 / 3 定位完成）</summary>
        public AGVLocateStateEnum AGVLocatingState { get; set; }
        /// <summary>导航状态（0 无任务 / 1 等待执行 / 2 行驶中 / 3 暂停 / 4 已到达 / 5 失败 / 6 取消 / 7 超时）</summary>
        public AGVNavigateStateEnum AGVNavigatingState { get; set; }
        /// <summary>导航模式（自由导航、路径导航、钻货架、跟随、磁导航等）</summary>
        public AGVNavigateModeEnum AGVNavigatingMode { get; set; }
        /// <summary>定位可信度（0~1 的浮点，越大越可信）</summary>
        public float AGVLocatingConfidence { get; set; }
       
        /// <summary>电池剩余电量（%，整数）</summary>
        public ushort BatteryPower { get; set; }
        
        /// <summary>电池温度（℃）</summary>
        public float BatteryTemperature { get; set; }
        /// <summary>电池电压（V）</summary>
        public float BatteryVoltage { get; set; }
        /// <summary>电池电流（A）</summary>
        public float BatteryCurrent { get; set; }
        /// <summary>控制器环境湿度（%RH）</summary>
        public float ControllerHumidity { get; set; }
        /// <summary>控制器温度（℃）</summary>
        public float ControllerTemperature { get; set; }
        /// <summary>控制器供电电压（V）</summary>
        public float ControllerVoltage { get; set; }
        /// <summary>累计总里程（m）</summary>
        public float TotalMileage { get; set; }
        /// <summary>累计运行时间（小时，界面显示时再换算成“天/时/分/秒”）</summary>
        public float TotalOperationHours { get; set; }
        /// <summary>致命故障码（Fatal，出现即严重故障）</summary>
        public ushort FatalErrorCode { get; set; }
        /// <summary>一般故障码（Error）</summary>
        public ushort ErrorCode { get; set; }
        /// <summary>警告码（Warning，不影响运行）</summary>
        public ushort WarningCode { get; set; }
        /// <summary>上一轮轮询的致命故障码，用于 MessagePush 判断报警是否新发生/已解除</summary>
        public ushort OldFatalErrorCode { get; set; }
        /// <summary>上一轮轮询的一般故障码，用于报警变化判断</summary>
        public ushort OldErrorCode { get; set; }
        /// <summary>上一轮轮询的警告码，用于报警变化判断</summary>
        public ushort OldWarningCode { get; set; }
        //public bool Flag_SendNextSt { get; set; }
        /// <summary>当前站点号的内部存储值</summary>
        private ushort _agvCurrentStation;
        /// <summary>
        /// 车体当前所在站点号。setter 里做了“变化才处理”的过滤：
        /// 仅当站点号变化且不为 0 时，才驱动行走模型出队（WalkingModel.Dequeue）并在地图上标记路径已过（Path_Passed），
        /// 避免同一站点重复触发业务逻辑；处理异常只记日志不抛出，保证轮询线程不中断。
        /// </summary>
        public ushort AGVCurrentStation
        {
            get => _agvCurrentStation;
            set
            {
                if (_agvCurrentStation != value && value != 0)
                {
                    try
                    {
                        Model.WalkingModel.Dequeue(value);
                        Model.PathViewModel.Path_Passed(value);
                        _agvCurrentStation = value;
                    }
                    catch (Exception ex)
                    {
                        Model.logclass.Push($"更新当前站点出错：{ex.Message}!");
                    }
                }
                //if (value == 0)
                //{
                //    _agvCurrentStation = AGVPreviousStation;
                //}
                //else
                //{
                //    _agvCurrentStation = value;
                //}
            }
        }

        /// <summary>车体真实上报的当前站点号（未经变化过滤的原始值）</summary>
        public ushort RealAGVCurrentStation { get; set; }

        /// <summary>上一个经过的站点号</summary>
        public ushort AGVPreviousStation { get; set; }
        /// <summary>调度系统给车体下发的目标站点号</summary>
        public ushort AGVCNavTargetStation { get; set; }
        /// <summary>车体软件主版本号</summary>
        public ushort MajorVersion { get; set; }
        /// <summary>车体软件次版本号</summary>
        public ushort MinVersion { get; set; }
        /// <summary>车体软件补丁版本号</summary>
        public ushort PatchVerion { get; set; }
        /// <summary>车体软件发行版本号</summary>
        public ushort RedistributeVersion { get; set; }
        /// <summary>当前加载的地图编号/名称代号</summary>
        public ushort CurrentMapName { get; set; }
        /// <summary>地图载入状态（0 载入失败 / 1 载入成功 / 2 载入中）</summary>
        public AGVMapLoadStateEnum AGVMapLoadState { get; set; }
        /// <summary>车体调度状态（0 单机模式 / 1 调度模式 / 2 调度模式但已失联）</summary>
        public AGVDispatchingStateEnum AGVDispatchingState { get; set; }
        /// <summary>当前阻挡车体的传感器类型（超声、激光、防跌落、碰撞、红外等）</summary>
        public AGVObstacleEnum AGVBlockeSensor { get; set; }
        /// <summary>产生阻挡的超声波传感器编号</summary>
        public ushort Blocker_Ultra_ID { get; set; }
        /// <summary>产生阻挡的 DI 数字量输入点编号</summary>
        public ushort Blocker_DI_ID { get; set; }
        /// <summary>阻挡物所在的 X 坐标（m）</summary>
        public float Blocker_Coord_X { get; set; }
        /// <summary>阻挡物所在的 Y 坐标（m）</summary>
        public float Blocker_Coord_Y { get; set; }
        /// <summary>车体 X 方向速度（m/s，带正负号）</summary>
        public float AGV_Speed_VX { get; set; }
        /// <summary>车体 Y 方向速度（m/s，带正负号）</summary>
        public float AGV_Speed_VY { get; set; }
        /// <summary>车体角速度（rad/s 或 deg/s，按车体协议）</summary>
        public float AGV_Speed_Angle { get; set; }
        /// <summary>
        /// 叉齿高度
        /// </summary>
        public float ForkHeight { get; set; }
        /// <summary>舵轮转角（度）</summary>
        public float AGVRudder_Angle { get; set; }
        /// <summary>顶升机构状态（上升中/上升完成/下降中/下降完成/停止/失败）</summary>
        public JackingStateEnum JackingState { get; set; }
        /// <summary>辊道（皮带）状态（等待/执行中/完成/失败）</summary>
        public RollerStateEnum RollerState { get; set; }
        /// <summary>
        /// 背负车高度
        /// </summary>
        public ushort JackingHeight_Realtime { get; set; }
        /// <summary>顶升机构故障码</summary>
        public ushort JackingErrorCode { get; set; }
        /// <summary>辊道（皮带）故障码</summary>
        public ushort RollerErrorCode { get; set; }
        /// <summary>读到的 RFID 标签编号</summary>
        public ushort RFID_ID { get; set; }
        /// <summary>车体 IP 第 1 段（如 192.x.x.x 中的 192）</summary>
        public ushort IP1 { get; set; }
        /// <summary>车体 IP 第 2 段</summary>
        public ushort IP2 { get; set; }
        /// <summary>车体 IP 第 3 段</summary>
        public ushort IP3 { get; set; }
        /// <summary>车体 IP 第 4 段</summary>
        public ushort IP4 { get; set; }
        /// <summary>今日累计里程（m）</summary>
        public float TotalMileage_Today { get; set; }
        /// <summary>当前 SRC 运行模式（控制模式/监控模式）</summary>
        public SRC_ModeEnum SRC_Mode_Current { get; set; }
        /// <summary>车体减速的原因（对应被触发的避障传感器类型）</summary>
        public AGVObstacleEnum AGVSlowDown_Reason { get; set; }
        /// <summary>舵角信息（扩展字段）</summary>
        public float RudderInfo { get; set; }
        /// <summary>弧度转角度的系数 180/π，用于把寄存器里的弧度角换算成度</summary>
        private readonly float rad2Degree = (float)(180 / 3.1415);
        /// <summary>
        /// 把 AI 输入寄存器区（3x，从 0 号地址读到的一整块 ushort 数组）解码成业务属性。
        /// 单字量直接取下标；浮点量用 (高位寄存器, 低位寄存器) 调 ModbusUtility.GetSingle 拼成 float；
        /// 状态量强转为对应枚举。数组为空或长度不足 100 时返回 false，本轮数据视为无效。
        /// </summary>
        /// <param name="arr">ReadInputRegisters 读出的原始寄存器数组（长度应 ≥ readLenght=100）</param>
        /// <returns>解码成功返回 true，数据无效返回 false</returns>
        private bool Decode_ReadOnlyRegister(ushort[] arr)
        {
            // 长度校验：必须读满整块 100 个寄存器，否则说明通讯被截断，直接判失败
            if (arr == null || arr.Length < readLenght) { return false; }
            AGVCoord_X = ModbusUtility.GetSingle(arr[ADD_AI.AGVCoord_X + 1], arr[ADD_AI.AGVCoord_X]);
            AGVCoord_Y = ModbusUtility.GetSingle(arr[ADD_AI.AGVCoord_Y + 1], arr[ADD_AI.AGVCoord_Y]);
            AGVCoord_A = ModbusUtility.GetSingle(arr[ADD_AI.AGVCoord_A + 1], arr[ADD_AI.AGVCoord_A]) * rad2Degree;
            AGVNavigatingStation = arr[ADD_AI.AGVNavigatingStation];
            AGVLocatingState = (AGVLocateStateEnum)arr[ADD_AI.AGVLocatingState];
            AGVNavigatingState = (AGVNavigateStateEnum)arr[ADD_AI.AGVNavigatingState];
            AGVNavigatingMode = (AGVNavigateModeEnum)arr[ADD_AI.AGVNavigatingMode];
            AGVLocatingConfidence = ModbusUtility.GetSingle(arr[ADD_AI.AGVLocatingConfidence + 1], arr[ADD_AI.AGVLocatingConfidence]);
            BatteryPower = arr[ADD_AI.BatteryPower];
            BatteryTemperature = ModbusUtility.GetSingle(arr[ADD_AI.BatteryTemperature + 1], arr[ADD_AI.BatteryTemperature]);
            BatteryVoltage = ModbusUtility.GetSingle(arr[ADD_AI.BatteryVoltage + 1], arr[ADD_AI.BatteryVoltage]);
            BatteryCurrent = ModbusUtility.GetSingle(arr[ADD_AI.BatteryCurrent + 1], arr[ADD_AI.BatteryCurrent]);
            ControllerHumidity = ModbusUtility.GetSingle(arr[ADD_AI.ControllerHumidity + 1], arr[ADD_AI.ControllerHumidity]);
            ControllerTemperature = ModbusUtility.GetSingle(arr[ADD_AI.ControllerTemperature + 1], arr[ADD_AI.ControllerTemperature]);
            ControllerVoltage = ModbusUtility.GetSingle(arr[ADD_AI.ControllerVoltage + 1], arr[ADD_AI.ControllerVoltage]);
            TotalMileage = ModbusUtility.GetSingle(arr[ADD_AI.TotalMileage + 1], arr[ADD_AI.TotalMileage]);
            TotalOperationHours = ModbusUtility.GetSingle(arr[ADD_AI.TotalOperationHours + 1], arr[ADD_AI.TotalOperationHours]);
            FatalErrorCode = arr[ADD_AI.FatalErrorCode];
            ErrorCode = arr[ADD_AI.ErrorCode];
            WarningCode = arr[ADD_AI.WarningCode];
            AGVCurrentStation = arr[ADD_AI.AGVCurrentStation];
            AGVPreviousStation = arr[ADD_AI.AGVPreviousStation];
            AGVCNavTargetStation = arr[ADD_AI.AGVCNavTargetStation];
            MajorVersion = arr[ADD_AI.MajorVersion];
            MinVersion = arr[ADD_AI.MinVersion];
            PatchVerion = arr[ADD_AI.PatchVerion];
            RedistributeVersion = arr[ADD_AI.RedistributeVersion];
            CurrentMapName = arr[ADD_AI.CurrentMapName];
            AGVMapLoadState = (AGVMapLoadStateEnum)arr[ADD_AI.AGVMapLoadState];
            AGVDispatchingState = (AGVDispatchingStateEnum)arr[ADD_AI.AGVDispatchingState];
            AGVBlockeSensor = (AGVObstacleEnum)arr[ADD_AI.AGVBlockeSensor];
            Blocker_Ultra_ID = arr[ADD_AI.Blocker_Ultra_ID];
            Blocker_DI_ID = arr[ADD_AI.Blocker_DI_ID];
            Blocker_Coord_X = ModbusUtility.GetSingle(arr[ADD_AI.Blocker_Coord_X + 1], arr[ADD_AI.Blocker_Coord_X]);
            Blocker_Coord_Y = ModbusUtility.GetSingle(arr[ADD_AI.Blocker_Coord_Y + 1], arr[ADD_AI.Blocker_Coord_Y]);
            AGV_Speed_VX = ModbusUtility.GetSingle(arr[ADD_AI.AGV_Speed_VX + 1], arr[ADD_AI.AGV_Speed_VX]);
            AGV_Speed_VY = ModbusUtility.GetSingle(arr[ADD_AI.AGV_Speed_VY + 1], arr[ADD_AI.AGV_Speed_VY]);
            AGV_Speed_Angle = ModbusUtility.GetSingle(arr[ADD_AI.AGV_Speed_Angle + 1], arr[ADD_AI.AGV_Speed_Angle]);
            ForkHeight = ModbusUtility.GetSingle(arr[ADD_AI.ForkHeight + 1], arr[ADD_AI.ForkHeight]);//堆垛叉齿高度

          

            AGVRudder_Angle = ModbusUtility.GetSingle(arr[ADD_AI.AGVRudder_Angle + 1], arr[ADD_AI.AGVRudder_Angle]);
            JackingState = (JackingStateEnum)arr[ADD_AI.JackingState];
            RollerState = (RollerStateEnum)arr[ADD_AI.RollerState];
            JackingHeight_Realtime = arr[ADD_AI.JackingHeight_Realtime];//背负车高度
            JackingErrorCode = arr[ADD_AI.JackingErrorCode];
            RollerErrorCode = arr[ADD_AI.RollerErrorCode];
            RFID_ID = arr[ADD_AI.RFID_ID];
            IP1 = arr[ADD_AI.IP1];
            IP2 = arr[ADD_AI.IP2];
            IP3 = arr[ADD_AI.IP3];
            IP4 = arr[ADD_AI.IP4];
            TotalMileage_Today = ModbusUtility.GetSingle(arr[ADD_AI.TotalMileage_Today + 1], arr[ADD_AI.TotalMileage_Today]);
            SRC_Mode_Current = (SRC_ModeEnum)arr[ADD_AI.SRC_Mode_Current];
            AGVSlowDown_Reason = (AGVObstacleEnum)arr[ADD_AI.AGVSlowDown_Reason];
            return true;
        }
        /// <summary>
        /// 把当前 AI 只读属性拼成一段带中文标签的多行文本，供界面状态面板和日志一次性展示。
        /// 仅拼接常用字段（坐标、站点、定位/导航状态、电量、里程、运行时长、错误码、阻挡信息、速度、叉高、舵角），
        /// 被注释掉的字段是暂不展示的扩展项，不影响逻辑。
        /// </summary>
        /// <returns>按“字段名 : 值”逐行排列的中文状态文本</returns>
        public string ToString_AI_ReadOnly_WithCN()
        {
            StringBuilder sb = new StringBuilder();

            sb.AppendLine($"机器人X/Y/A坐标 : {AGVCoord_X:f3}, {AGVCoord_Y:f3}, {AGVCoord_A:f3}");
            sb.AppendLine($"机器人当前导航站点 : {AGVNavigatingStation}");
            sb.AppendLine($"机器人定位状态 : {AGVLocatingState}");
            sb.AppendLine($"机器人当前导航状态 : {AGVNavigatingState}");
            sb.AppendLine($"机器人当前导航类型 : {AGVNavigatingMode}");
            sb.AppendLine($"机器人定位置信度 : {AGVLocatingConfidence:f3}");
            sb.AppendLine($"电池电量 : {BatteryPower}%");
            //sb.AppendLine($"电池温度 : {BatteryTemperature:f3}");
            //sb.AppendLine($"电池电压 : {BatteryVoltage:f3}");
            //sb.AppendLine($"电池电流 : {BatteryCurrent:f3}");
            //sb.AppendLine($"控制器温度 : {ControllerHumidity:f3}");
            //sb.AppendLine($"控制器湿度 : {ControllerTemperature:f3}");
            //sb.AppendLine($"控制器电压 : {ControllerVoltage:f3}");
            sb.AppendLine($"总里程 : {TotalMileage:f3}");
            TimeSpan ts = TimeSpan.FromHours(TotalOperationHours);
            sb.AppendLine($"累计运行时间 : {ts.Days}天 {ts.Hours}小时 {ts.Minutes}分钟 {ts.Seconds}秒");
            sb.AppendLine($"Fatal错误码 : {FatalErrorCode}");
            sb.AppendLine($"Error错误码 : {ErrorCode}");
            sb.AppendLine($"Warning错误码 : {WarningCode}");
            sb.AppendLine($"机器人当前所在站点 : {AGVCurrentStation}");
            sb.AppendLine($"机器人上一个所在站点 : {AGVPreviousStation}");
            sb.AppendLine($"机器人调度系统目标站 : {AGVCNavTargetStation}");
            //sb.AppendLine($"Major版本号 : {MajorVersion}");
            //sb.AppendLine($"Minor版本号 : {MinVersion}");
            //sb.AppendLine($"Patch版本号 : {PatchVerion}");
            //sb.AppendLine($"Redistribute版本号 : {RedistributeVersion}");
            //sb.AppendLine($"当前地图名 : {CurrentMapName}");
            sb.AppendLine($"机器人地图载入状态 : {AGVMapLoadState}");
            sb.AppendLine($"机器人调度状态 : {AGVDispatchingState}");
            sb.AppendLine($"被阻挡的原因 : {AGVBlockeSensor}");
            sb.AppendLine($"发生阻挡的超声ID号 : {Blocker_Ultra_ID}");
            sb.AppendLine($"发生阻挡的DI的ID : {Blocker_DI_ID}");
            sb.AppendLine($"阻挡位置的X/Y坐标 : {Blocker_Coord_X:f3},{Blocker_Coord_Y:f3}");
            sb.AppendLine($"机器人VX/VY速度/角速度 : {AGV_Speed_VX:f3}, {AGV_Speed_VY:f3}，{AGV_Speed_Angle:f3}");
            //sb.AppendLine($"机器人角速度 : ");
            sb.AppendLine($"货叉高度 : {ForkHeight}");
            sb.AppendLine($"机器人舵角 : {AGVRudder_Angle}");
            //sb.AppendLine($"顶升机构状态 : {JackingState}");
            //sb.AppendLine($"辊筒(皮带)状态 : {RollerState}");
            //sb.AppendLine($"顶升机构实时高度 : {JackingHeight_Realtime}");
            //sb.AppendLine($"顶升机构错误码 : {JackingErrorCode}");
            //sb.AppendLine($"辊筒(皮带)错误码 : {RollerErrorCode}");
            //sb.AppendLine($"RFIDid : {RFID_ID}");
            //sb.AppendLine($"IP地址 : {IP1}:{IP2}:{IP3}:{IP4}");
            //sb.AppendLine($"今日总里程 : {TotalMileage_Today}");
            //sb.AppendLine($"当前SRC模式 : {SRC_Mode_Current}");
            //sb.AppendLine($"机器人减速原因 : {AGVSlowDown_Reason}");
            //sb.AppendLine($"舵角信息 : {RudderInfo}");
            return sb.ToString();
        }

        /// <summary>
        /// AI 输入寄存器区的地址表（相对地址，实际读取时从 startAddress=0 开始整块读满 100 个）。
        /// 每个常量就是该信号在输入寄存器数组（3x 区）中的下标；浮点量占两个连续地址（低字在下标 i，高字在 i+1）。
        /// 修改车体协议或增减点位时只需改这里，Decode_ReadOnlyRegister 按表取值。
        /// </summary>
        public class ADD_AI
        {
            /// <summary>车体 X 坐标（float，占 0~1）</summary>
            public static readonly ushort AGVCoord_X = 0;
            /// <summary>车体 Y 坐标（float，占 2~3）</summary>
            public static readonly ushort AGVCoord_Y = 2;
            /// <summary>车体姿态角（float，弧度，占 4~5）</summary>
            public static readonly ushort AGVCoord_A = 4;
            /// <summary>当前导航站点号（ushort，6）</summary>
            public static readonly ushort AGVNavigatingStation = 6;
            /// <summary>定位状态（枚举，7）</summary>
            public static readonly ushort AGVLocatingState = 7;
            /// <summary>导航状态（枚举，8）</summary>
            public static readonly ushort AGVNavigatingState = 8;
            /// <summary>导航模式（枚举，9）</summary>
            public static readonly ushort AGVNavigatingMode = 9;
            /// <summary>定位置信度（float，占 10~11）</summary>
            public static readonly ushort AGVLocatingConfidence = 10;
            /// <summary>电池电量 %（12）</summary>
            public static readonly ushort BatteryPower = 12;
            /// <summary>电池温度 ℃（float，占 14~15）</summary>
            public static readonly ushort BatteryTemperature = 14;
            /// <summary>电池电压 V（float，占 16~17）</summary>
            public static readonly ushort BatteryVoltage = 16;
            /// <summary>电池电流 A（float，占 18~19）</summary>
            public static readonly ushort BatteryCurrent = 18;
            /// <summary>控制器湿度 %RH（float，占 20~21）</summary>
            public static readonly ushort ControllerHumidity = 20;
            /// <summary>控制器温度 ℃（float，占 22~23）</summary>
            public static readonly ushort ControllerTemperature = 22;
            /// <summary>控制器电压 V（float，占 24~25）</summary>
            public static readonly ushort ControllerVoltage = 24;
            /// <summary>累计总里程 m（float，占 26~27）</summary>
            public static readonly ushort TotalMileage = 26;
            /// <summary>累计运行时间 小时（float，占 28~29）</summary>
            public static readonly ushort TotalOperationHours = 28;
            /// <summary>致命故障码（30）</summary>
            public static readonly ushort FatalErrorCode = 30;
            /// <summary>一般故障码（31）</summary>
            public static readonly ushort ErrorCode = 31;
            /// <summary>警告码（32）</summary>
            public static readonly ushort WarningCode = 32;
            /// <summary>当前所在站点号（33）</summary>
            public static readonly ushort AGVCurrentStation = 33;
            /// <summary>上一个站点号（34）</summary>
            public static readonly ushort AGVPreviousStation = 34;
            /// <summary>调度下发的目标站点号（35）</summary>
            public static readonly ushort AGVCNavTargetStation = 35;
            /// <summary>主版本号（36）</summary>
            public static readonly ushort MajorVersion = 36;
            /// <summary>次版本号（37）</summary>
            public static readonly ushort MinVersion = 37;
            /// <summary>补丁版本号（38）</summary>
            public static readonly ushort PatchVerion = 38;
            /// <summary>发行版本号（39）</summary>
            public static readonly ushort RedistributeVersion = 39;
            /// <summary>当前地图名/编号（40）</summary>
            public static readonly ushort CurrentMapName = 40;
            /// <summary>地图载入状态（枚举，41）</summary>
            public static readonly ushort AGVMapLoadState = 41;
            /// <summary>车体调度状态（枚举，42）</summary>
            public static readonly ushort AGVDispatchingState = 42;
            /// <summary>阻挡传感器类型（枚举，43）</summary>
            public static readonly ushort AGVBlockeSensor = 43;
            /// <summary>阻挡超声传感器编号（44）</summary>
            public static readonly ushort Blocker_Ultra_ID = 44;
            /// <summary>阻挡 DI 点编号（45）</summary>
            public static readonly ushort Blocker_DI_ID = 45;
            /// <summary>阻挡物 X 坐标（float，占 46~47）</summary>
            public static readonly ushort Blocker_Coord_X = 46;
            /// <summary>阻挡物 Y 坐标（float，占 48~49）</summary>
            public static readonly ushort Blocker_Coord_Y = 48;
            /// <summary>X 方向速度（float，占 50~51）</summary>
            public static readonly ushort AGV_Speed_VX = 50;
            /// <summary>Y 方向速度（float，占 52~53）</summary>
            public static readonly ushort AGV_Speed_VY = 52;
            /// <summary>角速度（float，占 54~55）</summary>
            public static readonly ushort AGV_Speed_Angle = 54;
            /// <summary>叉齿高度（float，占 56~57）</summary>
            public static readonly ushort ForkHeight = 56;//叉齿高度
            /// <summary>舵轮转角（float，占 58~59）</summary>
            public static readonly ushort AGVRudder_Angle = 58;
            /// <summary>顶升机构状态（枚举，60）</summary>
            public static readonly ushort JackingState = 60;
            /// <summary>辊道/皮带状态（枚举，61）</summary>
            public static readonly ushort RollerState = 61;
            /// <summary>背负车实时高度（63）</summary>
            public static readonly ushort JackingHeight_Realtime = 63;//背负车高度
            /// <summary>顶升机构故障码（64）</summary>
            public static readonly ushort JackingErrorCode = 64;
            /// <summary>辊道/皮带故障码（65）</summary>
            public static readonly ushort RollerErrorCode = 65;
            /// <summary>RFID 标签编号（68）</summary>
            public static readonly ushort RFID_ID = 68;
            /// <summary>车体 IP 第 1 段（69）</summary>
            public static readonly ushort IP1 = 69;
            /// <summary>车体 IP 第 2 段（70）</summary>
            public static readonly ushort IP2 = 70;
            /// <summary>车体 IP 第 3 段（71）</summary>
            public static readonly ushort IP3 = 71;
            /// <summary>车体 IP 第 4 段（72）</summary>
            public static readonly ushort IP4 = 72;
            /// <summary>今日里程（float，占 80~81）</summary>
            public static readonly ushort TotalMileage_Today = 80;
            /// <summary>当前 SRC 模式（枚举，82）</summary>
            public static readonly ushort SRC_Mode_Current = 82;
            /// <summary>减速原因（枚举，83）</summary>
            public static readonly ushort AGVSlowDown_Reason = 83;
            /// <summary>舵角信息（float，占 90~91）</summary>
            public static readonly ushort RudderInfo = 90;

        }
    }
}