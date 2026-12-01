using AGVDispatchingSystemEFModel;
using System;
using System.Windows;

namespace AGVDispatchingSystemPrism.Models
{
    /// <summary>
    /// AGV 状态服务的“业务属性层”（分部类）。
    /// 这里的属性不直接对应寄存器地址，而是 <see cref="AGVStateServer.ReadFun"/> 解码后的中间结果；
    /// 每个属性的 setter 除了保存值，还会顺带把变化推送到 AGVViewModel，供界面实时刷新（坐标点、速度、在线灯、报警灯等）。
    /// 原始寄存器 → AI/DI 属性（_Prop_AI_Read.cs、_Prop_DI_ReadOnly.cs）→ 本文件的业务属性，是本层的数据流向。
    /// </summary>
    public partial class AGVStateServer
    {

        /// <summary>界面坐标 X 的原始存储值（已按比例换算，单位：界面像素）</summary>
        public float _coord_X { get; set; }
        /// <summary>界面坐标 Y 的原始存储值（已按比例换算，单位：界面像素）</summary>
        public float _coord_Y { get; set; }

        /// <summary>
        /// 界面坐标 X。赋值时会同时更新 AGVViewModel.Location，使地图上的车标移动到新位置。
        /// </summary>
        public float Coord_X
        {
            get=> _coord_X;
            set
            {
                _coord_X = value;
                Model.AGVViewModel.Location = new Point((int)_coord_X,(int) _coord_Y);
            }
        }
        /// <summary>
        /// 界面坐标 Y。赋值时与 Coord_X 一起重设 AGVViewModel.Location（X 取当前已存的 _coord_X）。
        /// </summary>
        public float Coord_Y
        {
            get => _coord_Y;
            set
            {
                _coord_Y = value;
                Model.AGVViewModel.Location = new Point((int)_coord_X, (int)_coord_Y);
            }
        }
        /// <summary>定位置信度原始存储值（0~1 之间的小数）</summary>
        private float confidence { get; set; }
        /// <summary>
        /// 定位置信度。赋新值时同步刷新界面，按两位小数显示。
        /// </summary>
        public float Confidence
        {
            get => confidence;
            set
            {
                confidence = value;
                Model.AGVViewModel.Confidence =confidence.ToString("f2");
            }
        }
        /// <summary>报警标志的原始存储值</summary>
        private bool _alarm;
        /// <summary>
        /// 是否报警（由 Fatal/Error 错误位综合得出）。赋值时同步点亮/熄灭界面上的 AGV 报警标识。
        /// </summary>
        public bool Alarm
        {
            get => _alarm;
            set
            {
                _alarm = value;
                Model.AGVViewModel.AGVAlarm = value;
            }
        }
        /// <summary>合成速度的原始存储值</summary>
        private float _aGVSpeed;
        /// <summary>
        /// AGV 当前速度（由 X/Y 分速度绝对值相加得到）。赋值时同步刷新界面速度值，
        /// 并按是否为 0 切换行驶状态文字（0 显示停止，非 0 显示行驶）。
        /// </summary>
        public float AGVSpeed
        {
            get => _aGVSpeed;
            set
            {
                _aGVSpeed = value;
                Model.AGVViewModel.AGVSpeed = Double.Parse(_aGVSpeed.ToString());
                Model.AGVViewModel.DrivingStatus = _aGVSpeed == 0 ? StringProcess.STOPSTR : StringProcess.DOWNWARDSTR;

            }
        }
        /// <summary>低电量标志的原始存储值</summary>
        private bool _lowBattery;
        /// <summary>
        /// 是否低电量（电量 ≤ 设定的低电量阈值）。赋值时同步刷新界面的低电量提示。
        /// </summary>
        public bool LowBattery
        {
            get => _lowBattery;
            set
            {
                _lowBattery = value;
                Model.AGVViewModel.LowBattery = value;
            }
        }
        /// <summary>在线状态的原始存储值</summary>
        private bool _connected;
        /// <summary>
        /// 与车体的 Modbus 链路是否连通。赋值时同步刷新界面的在线状态指示。
        /// </summary>
        public bool Connected
        {
            get => _connected;
            set
            {
                _connected = value;
                Model.AGVViewModel.Connected = _connected;
            }
        }
        /// <summary>车体姿态角（弧度换算后的度），用于界面车标朝向</summary>
        public float Angle { get; set; }
        /// <summary>当前导航目标站点号（调度下发的目标站）</summary>
        public int CurrentNavigateStation { get; set; }
        /// <summary>当前定位状态（失败/定位正确/重定位中/定位完成）</summary>
        public AGVLocateStateEnum LocateState { get; set; }

        //开环下发机器人 VX 速度
        /// <summary>开环控制时下发给车体的 VX 方向速度（m/s）</summary>
        public float AGV_VX { get; set; }

        /// <summary>DI 只读状态的整段中文快照文本，供界面/日志一次性展示</summary>
        public string AGVState_DI_ReadOnly { get; set; }
        /// <summary>AI 只读状态的整段中文快照文本，供界面/日志一次性展示</summary>
        public string AGVState_AI_ReadOnly { get; set; }

        /// <summary>急停标志的原始存储值</summary>
        public bool bemergencyStop { get; set; }
        /// <summary>
        /// 当AGV被拍急停的时候 把执行下发路径规划停掉 等急停扭开重新执行路径规划
        /// </summary>
        public bool bEmergencyStop
        {
            get { return bemergencyStop; }
            set
            {
                bemergencyStop = value;
            }
        }

    }
}