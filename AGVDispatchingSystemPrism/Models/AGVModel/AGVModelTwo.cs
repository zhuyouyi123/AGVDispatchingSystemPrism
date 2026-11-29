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
    public partial class AGVModel
    {
        /// <summary>
        /// AGV集合
        /// </summary>
        public static List<AGVModel> AGVModels = new List<AGVModel>();
        /// <summary>
        /// 系统AGV状态
        /// </summary>
        public AGVStateEnum AGVStateEnum { get; set; } = AGVStateEnum.Zero;
        /// <summary>
        /// AGV信息
        /// </summary>
        public AgvInfo agvinfo { get; set; }
        /// <summary>
        /// 日志
        /// </summary>
        public LogClass logclass { get; set; }
        /// <summary>
        /// AGV类
        /// </summary>
        public AGVSuperClass agvsuperclass { get; set; }
        /// <summary>
        /// AGV图标
        /// </summary>
        public AGVViewModel AGVViewModel { get; set; }
        /// <summary>
        /// AGV服务类
        /// </summary>
        public AGVStateServer AGVStateServer { get; set; }
        /// <summary>
        /// 地图下面所属区域
        /// </summary>
        public List<int> AreaTypes { get; set; } = new List<int>();
        /// <summary>
        /// 路径规划类
        /// </summary>
        public WalkingModel WalkingModel { get; set; }
        /// <summary>
        /// 界面路径显示类
        /// </summary>
        public PathViewModel PathViewModel { get; set; }
        /// <summary>
        /// 当前任务信息
        /// </summary>
        public TaskInfo TaskInfo { get; set; }
        /// <summary>
        /// 线程
        /// </summary>
        public Task AGVTask { get; set; }
        /// <summary>
        /// 执行动作线程
        /// </summary>
        public Task AGVActionTask { get; set; }
        /// <summary>
        /// 是否执行
        /// </summary>
        public bool IsAGVAction { get; set; }
        /// <summary>
        /// 执行动作
        /// </summary>
        public Action ExecuteAction { get; set; }
    
        /// <summary>
        /// AGV时钟是否启动
        /// </summary>
        public bool IsStartUP { get; set; }
        /// <summary>
        /// 行走超时或者终止行走
        /// </summary>
        public bool IsWalking { get; set; }
        /// <summary>
        /// 休息的记时时间起点
        /// </summary>
        private DateTime RestTime { get; set; }
        /// <summary>
        /// 刷新当前时间和记录时间的时间差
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
        /// 低电量充电
        /// </summary>
        public bool LowBatteryCharging { get; set; } = false;
        /// <summary>
        /// 当前站点数据
        /// </summary>
        public StationPackage CurrentStationPackage { get; set; }
        /// <summary>
        /// 上一个站点数据
        /// </summary>
        public StationPackage BackStationStation { get; set; }
        /// <summary>
        /// 下一个站点数据
        /// </summary>
        public StationPackage NextStationStation { get; set; }
        /// <summary>
        /// 是否报错
        /// </summary>
        public bool SystemAlarm { get; set; } = true;
        /// <summary>
        /// 报警开始时间
        /// </summary>
        public DateTime AlarmTime { get; set; }
        public AGVModel()
        {
            AGVStateServer = new AGVStateServer(this);
            WalkingModel=new WalkingModel(this);
            PathViewModel =new PathViewModel(this);
            AGVModels.Add(this);
        }
    }
}
