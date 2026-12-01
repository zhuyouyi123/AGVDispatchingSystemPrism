using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common; 
using AGVDispatchingSystemPrism.Properties;
using AGVDispatchingSystemPrism.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace AGVDispatchingSystemPrism.Models
{
    /// <summary>
    /// 一台 AGV 小车的运行时模型（分部类：字段在此文件，时钟与自检在 AGVModelOne，
    /// 找活/行走/站点动作在 AGVModelTwo）。它是"车"在调度内核里的唯一入口：
    ///  - agvinfo 是数据库里的车辆档案（编号、IP、地图、区域等）；
    ///  - AGVStateServer 负责与车体通讯（Modbus/WebAPI：电量、温度、定位、导航状态、IO）；
    ///  - agvsuperclass 是具体车型的动作实现（举升、辊筒、开关门等）；
    ///  - WalkingModel 负责路径规划、站点下发、排队与避让；
    ///  - TaskProcessModel / TaskInfo 负责任务流转与"当前任务"；
    ///  - AGVViewModel 是地图上那个会动的图标，DeviceModel 记录充电桩/休息位被谁占用。
    /// 每台车对应一个长驻线程 AGVTimerFun，每个周期先 Exception() 自检，再调用 ExecuteAction；
    /// 通过不断改写 ExecuteAction 的指向，形成"空闲找活 -> 行走执行 -> 收尾"的调度状态机。
    /// </summary>
    public partial class AGVModel
    {
        /// <summary>
        /// 全场所有已创建的 AGV 运行时模型（静态集合，构造时自动登记）。
        /// 派任务、充电桩抢占等需要横向比较其他车辆的逻辑都遍历这里。
        /// </summary>
        public static List<AGVModel> AGVModels = new List<AGVModel>();
        /// <summary>
        /// 车辆档案（数据库 AgvInfo 实体）：编号 devid、IP、地图类型 maptype、区域 areatype、车型 agvtype 等，
        /// 派任务时的车型/区域匹配都以这里的字段为准。
        /// </summary>
        public AgvInfo agvinfo { get; set; }
        /// <summary>
        /// 本车的日志输出通道（Log4net 封装），所有调度过程都写到这里以便现场排查。
        /// </summary>
        public LogClass logclass { get; set; }
        /// <summary>
        /// 具体车型的动作实现（基类为 AGVSuperClass，叉车/辊筒车等各有子类如 LiftClass/RollerClass），
        /// 负责举升、取放货、开关门、充电推杆等车体动作。
        /// 为空表示该车还没绑定车型，自检会直接告警停机。
        /// </summary>
        public AGVSuperClass agvsuperclass { get; set; }
        /// <summary>
        /// 地图上代表本车的图标（位置、朝向、告警标记 DispatchAlarm 等界面状态）。
        /// </summary>
        public AGVViewModel AGVViewModel { get; set; }
        /// <summary>
        /// 与车体通讯的服务类：读取电量/电池温度/控制器温度、定位状态、导航状态、当前站点，以及读写车体 IO。
        /// </summary>
        public AGVStateServer AGVStateServer { get; set; }
        /// <summary>
        /// 本车可到达的地图区域集合。当车辆档案 areatype=0（未限定单一区域）时，
        /// 派任务会用它判断任务所属区域 areatype 是否在本车可服务范围内。
        /// </summary>
        public List<int> AreaTypes { get; set; } = new List<int>();
        /// <summary>
        /// 本车的路径规划与站点执行器：负责把任务动作翻译成一条站点路线、逐站下发、排队申请、避让绕行，
        /// 并在到达站点后执行车体动作。
        /// </summary>
        public WalkingModel WalkingModel { get; set; }
        /// <summary>
        /// 界面上用于绘制本车规划路线（Path_Total/Path_Passed/Path_Left 等）的显示对象。
        /// </summary>
        public PathViewModel PathViewModel { get; set; }
        /// <summary>
        /// 全局任务处理服务（任务分配、任务状态流转），本车通过它领取/更新任务。
        /// </summary>
        public TaskProcessModel TaskProcessModel { get; set; }
        /// <summary>
        /// 本车当前正在执行的任务；为 null 表示空闲，正在 ApplyTask 里找活。
        /// </summary>
        public TaskInfo TaskInfo { get; set; }
        /// <summary>
        /// 承载本车 AGV 时钟循环（AGVTimerFun）的长驻后台任务。
        /// StartUpAGV 创建，StopAGV 置标志位后由循环自行退出。
        /// </summary>
        public Task AGVTask { get; set; }
        /// <summary>
        /// 当前时钟周期要执行的调度动作（委托），也就是调度状态机的"当前状态"。
        /// 运行中被各流程改写：ApplyTask（空闲找活）/ Walking（按规划路径执行任务）/ FinishTask（任务收尾）；
        /// 路径规划失败、被手动导航或动作重试失败时配合 IsWalking 停止调用，让车停在原地等人工处理。
        /// </summary>
        public Action ExecuteAction { get; set; }
        /// <summary>
        /// AGV 时钟线程是否处于启动状态；为 false 时 AGVTimerFun 的循环条件不成立，线程自然结束。
        /// </summary>
        public bool IsStartUP { get; set; }
        /// <summary>
        /// 行走/动作执行总开关。为 false 时时钟线程仍在跑，但不再调用 ExecuteAction，
        /// 且所有"等到达/等动作完成"的循环都会跳出，用于暂停本车调度。
        /// </summary>
        public bool IsWalking { get; set; }
        /// <summary>
        /// 空闲计时起点：每次回到 ApplyTask 找活、或自检发现车不在站点上时刷新。
        /// </summary>
        private DateTime RestTime { get; set; }
        /// <summary>
        /// 空闲是否已"够久"：距 RestTime 的时间差达到参数 SearchTime 才返回 true。
        /// 注意折算方式只统计"分钟+秒"（timeSpan.Seconds + 60*Minutes），不累计小时，
        /// 因此空闲超过 1 小时后该判断仍按分钟部分计算。
        /// 只有够久才允许主动去充电或回休息位，避免车刚闲下来就抢充电桩。
        /// </summary>
        private bool IsRest
        {
            get
            {
                TimeSpan timeSpan = DateTime.Now - RestTime;
                return timeSpan.Seconds + 60 * timeSpan.Minutes >= GlobalValues.GetSetting().SearchTime ? true : false;
            }
        }
        /// <summary>
        /// 低电量强制充电标志：电量跌破 Lowbatteryvalve 时置位，之后在充电桩上一直保持到电量
        /// 充过 Haverestvalve（充满阈值）才由 ReleaseLowBattery / ApplyTask 清除。
        /// 置位期间不接受普通任务，只认充电任务。
        /// </summary>
        public bool LowBatteryCharging { get; set; } = false;
        /// <summary>
        /// 本轮正在下发/已下发的站点包（WalkingModel.walkingRoutePackage 中的一项）。
        /// </summary>
        public StationPackage CurrentStationPackage { get; set; }
        /// <summary>
        /// 上一个已下发成功的站点包，下发下一站时作为导航起点传给车体。
        /// </summary>
        public StationPackage BackStationStation { get; set; }
        /// <summary>
        /// 预留的下一站点包字段（当前实现中未使用，站点推进以 BackStationStation 为准）。
        /// </summary>
        public StationPackage NextStationStation { get; set; }
        /// <summary>
        /// 系统层面是否正常（true=正常，false=有报警）。
        /// MessagePush 用它和本周期的结果比较，只有"正常<->报警"发生翻转时才写一条报警记录，防止刷屏。
        /// </summary>
        public bool SystemAlarm { get; set; } = true;
        /// <summary>
        /// 最近一次状态翻转的时间。报警恢复（isnormal=true）且持续时长不足参数 AlarmTime 秒时，
        /// MessagePush 会丢弃这条恢复记录，避免抖动产生大量瞬时报警。
        /// </summary>
        public DateTime AlarmTime { get; set; }     
        /// <summary>
        /// 构造一台车的运行时模型：建立车体通讯对象、路径规划对象、界面路线显示对象，
        /// 并把自身登记到静态集合 AGVModels（充电桩抢占等逻辑会遍历该集合）。
        /// 注意这里不启动时钟线程，启动由外部调用 StartUpAGV。
        /// </summary>
        public AGVModel()
        {
            AGVStateServer = new AGVStateServer(this);
            WalkingModel=new WalkingModel(this);
            PathViewModel =new PathViewModel(this);        
            AGVModels.Add(this);
        }
    }
}
