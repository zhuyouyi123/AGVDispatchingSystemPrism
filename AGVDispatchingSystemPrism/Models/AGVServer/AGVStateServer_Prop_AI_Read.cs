using AGVDispatchingSystemEFModel;
using Modbus.Utility;
using System;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    public partial class AGVStateServer
    {
        public float AGVCoord_X { get; set; }
        public float AGVCoord_Y { get; set; }
        public float AGVCoord_A { get; set; }
        public ushort AGVNavigatingStation { get; set; }
        public AGVLocateStateEnum AGVLocatingState { get; set; }
        public AGVNavigateStateEnum AGVNavigatingState { get; set; }
        public AGVNavigateModeEnum AGVNavigatingMode { get; set; }
        public float AGVLocatingConfidence { get; set; }
       
        public ushort BatteryPower { get; set; }
        
        public float BatteryTemperature { get; set; }
        public float BatteryVoltage { get; set; }
        public float BatteryCurrent { get; set; }
        public float ControllerHumidity { get; set; }
        public float ControllerTemperature { get; set; }
        public float ControllerVoltage { get; set; }
        public float TotalMileage { get; set; }
        public float TotalOperationHours { get; set; }
        public ushort FatalErrorCode { get; set; }
        public ushort ErrorCode { get; set; }
        public ushort WarningCode { get; set; }
        public ushort OldFatalErrorCode { get; set; }
        public ushort OldErrorCode { get; set; }
        public ushort OldWarningCode { get; set; }
        //public bool Flag_SendNextSt { get; set; }
        private ushort _agvCurrentStation;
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

        public ushort RealAGVCurrentStation { get; set; }

        public ushort AGVPreviousStation { get; set; }
        public ushort AGVCNavTargetStation { get; set; }
        public ushort MajorVersion { get; set; }
        public ushort MinVersion { get; set; }
        public ushort PatchVerion { get; set; }
        public ushort RedistributeVersion { get; set; }
        public ushort CurrentMapName { get; set; }
        public AGVMapLoadStateEnum AGVMapLoadState { get; set; }
        public AGVDispatchingStateEnum AGVDispatchingState { get; set; }
        public AGVObstacleEnum AGVBlockeSensor { get; set; }
        public ushort Blocker_Ultra_ID { get; set; }
        public ushort Blocker_DI_ID { get; set; }
        public float Blocker_Coord_X { get; set; }
        public float Blocker_Coord_Y { get; set; }
        public float AGV_Speed_VX { get; set; }
        public float AGV_Speed_VY { get; set; }
        public float AGV_Speed_Angle { get; set; }
        /// <summary>
        /// 叉齿高度
        /// </summary>
        public float ForkHeight { get; set; }
        public float AGVRudder_Angle { get; set; }
        public JackingStateEnum JackingState { get; set; }
        public RollerStateEnum RollerState { get; set; }
        /// <summary>
        /// 背负车高度
        /// </summary>
        public ushort JackingHeight_Realtime { get; set; }
        public ushort JackingErrorCode { get; set; }
        public ushort RollerErrorCode { get; set; }
        public ushort RFID_ID { get; set; }
        public ushort IP1 { get; set; }
        public ushort IP2 { get; set; }
        public ushort IP3 { get; set; }
        public ushort IP4 { get; set; }
        public float TotalMileage_Today { get; set; }
        public SRC_ModeEnum SRC_Mode_Current { get; set; }
        public AGVObstacleEnum AGVSlowDown_Reason { get; set; }
        public float RudderInfo { get; set; }
        private readonly float rad2Degree = (float)(180 / 3.1415);
        private bool Decode_ReadOnlyRegister(ushort[] arr)
        {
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

        public class ADD_AI
        {
            public static readonly ushort AGVCoord_X = 0;
            public static readonly ushort AGVCoord_Y = 2;
            public static readonly ushort AGVCoord_A = 4;
            public static readonly ushort AGVNavigatingStation = 6;
            public static readonly ushort AGVLocatingState = 7;
            public static readonly ushort AGVNavigatingState = 8;
            public static readonly ushort AGVNavigatingMode = 9;
            public static readonly ushort AGVLocatingConfidence = 10;
            public static readonly ushort BatteryPower = 12;
            public static readonly ushort BatteryTemperature = 14;
            public static readonly ushort BatteryVoltage = 16;
            public static readonly ushort BatteryCurrent = 18;
            public static readonly ushort ControllerHumidity = 20;
            public static readonly ushort ControllerTemperature = 22;
            public static readonly ushort ControllerVoltage = 24;
            public static readonly ushort TotalMileage = 26;
            public static readonly ushort TotalOperationHours = 28;
            public static readonly ushort FatalErrorCode = 30;
            public static readonly ushort ErrorCode = 31;
            public static readonly ushort WarningCode = 32;
            public static readonly ushort AGVCurrentStation = 33;
            public static readonly ushort AGVPreviousStation = 34;
            public static readonly ushort AGVCNavTargetStation = 35;
            public static readonly ushort MajorVersion = 36;
            public static readonly ushort MinVersion = 37;
            public static readonly ushort PatchVerion = 38;
            public static readonly ushort RedistributeVersion = 39;
            public static readonly ushort CurrentMapName = 40;
            public static readonly ushort AGVMapLoadState = 41;
            public static readonly ushort AGVDispatchingState = 42;
            public static readonly ushort AGVBlockeSensor = 43;
            public static readonly ushort Blocker_Ultra_ID = 44;
            public static readonly ushort Blocker_DI_ID = 45;
            public static readonly ushort Blocker_Coord_X = 46;
            public static readonly ushort Blocker_Coord_Y = 48;
            public static readonly ushort AGV_Speed_VX = 50;
            public static readonly ushort AGV_Speed_VY = 52;
            public static readonly ushort AGV_Speed_Angle = 54;
            public static readonly ushort ForkHeight = 56;//叉齿高度
            public static readonly ushort AGVRudder_Angle = 58;
            public static readonly ushort JackingState = 60;
            public static readonly ushort RollerState = 61;
            public static readonly ushort JackingHeight_Realtime = 63;//背负车高度
            public static readonly ushort JackingErrorCode = 64;
            public static readonly ushort RollerErrorCode = 65;
            public static readonly ushort RFID_ID = 68;
            public static readonly ushort IP1 = 69;
            public static readonly ushort IP2 = 70;
            public static readonly ushort IP3 = 71;
            public static readonly ushort IP4 = 72;
            public static readonly ushort TotalMileage_Today = 80;
            public static readonly ushort SRC_Mode_Current = 82;
            public static readonly ushort AGVSlowDown_Reason = 83;
            public static readonly ushort RudderInfo = 90;

        }
    }
}