using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Model;
using AGVDispatchingSystemPrism.Models;
using Newtonsoft.Json;
using S7.Net;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Runtime.Remoting.Metadata.W3cXsd2001;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace AGVDispatchingSystemPrism.Common
{
    public static class GlobalValues
    {
        public static readonly string HomeViewRegionName = "HomeView";

        /// <summary>
        /// 首页地图实际占用的范围（由 MAPView 绘制时写入），HomeView 用它做自动定位
        /// </summary>
        public static Rect MapRect { get; set; } = Rect.Empty;

        /// <summary>
        /// 地图坐标 -> 画布坐标。
        /// 1) 必须等比：X/Y 用同一个比例系数，用 StationProportionY 会把地图纵向压扁
        /// 2) 地图的 Y 轴向上、画布 Y 轴向下，所以 Y 要取反
        /// 3) 原来套的 Math.Abs 会在坐标小于偏移量时把点镜像翻过去，必须去掉
        /// </summary>
        public static void MapToCanvas(double x, double y, out double canvasX, out double canvasY, double height = 0)
        {
            SettingPara setting = GetSetting();
            float proportion = setting.StationProportionX;
            canvasX = (x + setting.OffsetX) * proportion;
            canvasY = (setting.OffsetY - y) * proportion + height;
        }

        public static bool IsTimeOut(DateTime startime,int second,out int times)
        {
            TimeSpan timeSpan = DateTime.Now - startime;
            times = timeSpan.Minutes * 60 + timeSpan.Seconds;
            bool b = times >= second;
            return b;
        }

        #region 系统数据
        private static object eflockobj = new object();
        private static EFServiceBase efServiceBase { get; set; }
        public static EFServiceBase GetData()
        {
            lock (eflockobj)
            {
                return efServiceBase ?? (efServiceBase = new EFServiceBase());
            }
        }

        private static object settinglockobj = new object();
        private static SettingPara settingPara { get; set; }
        public static SettingPara GetSetting()
        {
            lock (settinglockobj)
            {
                return settingPara ?? (settingPara = SettingPara.LoadSetting());
            }
        }

        private static string tasklockobj = "tasklockobj";
        public static TaskProcessModel taskProcessModel { get; set; }
        public static TaskProcessModel GetTaskProcessModel()
        {
            lock (tasklockobj)
            {
                return taskProcessModel ?? (taskProcessModel =new TaskProcessModel());
            }
        }

        public static QueueModel queueModel { get; set; }
        public static QueueModel GetQueueModel()
        {
            return queueModel ?? (queueModel = new QueueModel());
        }
        private static string netlock = "netlock";
        private static StationNetwork stationNetwork { get; set; }
        public static StationNetwork GetStationNetwork()
        {
            lock (netlock)
            {
                return stationNetwork ?? (stationNetwork = new StationNetwork());
            }
        }

        private static string inlock = "inlock";
        private static InterfaceUseClass interfaceUseClass { get; set; }
        public static InterfaceUseClass GetInterfaceUseClass()
        {
            lock (inlock)
            {
                return interfaceUseClass ?? (interfaceUseClass = new InterfaceUseClass());
            }
        }

        public static bool TaskLogUpload(string url, TaskLogClass taskLogClass, ref string message)
        {
            bool b = false;
            string value = JsonConvert.SerializeObject(taskLogClass);
            b = GetInterfaceUseClass().WritePost(url, value, ref message);
            return b;
        }

        public static bool ApplyEnterUpload(string url, ApplyEnterClass applyEnterClass, ref string message)
        {
            bool b = false;
            string value = JsonConvert.SerializeObject(applyEnterClass);
            b = GetInterfaceUseClass().WritePost(url, value, ref message);
            return b;
        }

        public static bool TaskCompleteUpload(string url, TaskCompleteClass taskCompleteClass, ref string message)
        {
            bool b = false;
            string value = JsonConvert.SerializeObject(taskCompleteClass);
            b = GetInterfaceUseClass().WritePost(url, value, ref message);
            return b;
        }

        private static List<AgvStationInfo> agvStationInfos { get; set; }
        /// <summary>
        /// 站点集合
        /// </summary>
        /// <returns></returns>
        public static List<AgvStationInfo> GetAgvStationInfos()
        {

            return agvStationInfos ?? (agvStationInfos = GetData().Query<AgvStationInfo>());
        }

        private static List<AgvStationNetInfo> agvStationNetInfos;
        /// <summary>
        /// 路线集合
        /// </summary>
        /// <returns></returns>
        public static List<AgvStationNetInfo> GetAgvStationNetInfos()
        {
            return agvStationNetInfos ?? (agvStationNetInfos = GetData().Query<AgvStationNetInfo>());
        }

        private static List<AgvLocationInfo> agvLocationInfos { get; set; }
        /// <summary>
        /// 缓存架表
        /// </summary>
        /// <returns></returns>
        public static List<AgvLocationInfo> GetAgvLocationInfos()
        {
            return agvLocationInfos ?? (agvLocationInfos = GetData().Query<AgvLocationInfo>());
        }

        #region 下拉框数据源

        /// <summary>
        /// 行走方向  20240227
        /// </summary>W
        public static List<Val_Des> WalkDirections { get; set; } = GetVal_Dess<WalkDirection>(false);
        /// <summary>
        /// 通讯类型
        /// </summary>
        public static List<Val_Des> CommunicationTypes { get; set; } = GetVal_Dess<CommunicationType>(false);
        /// <summary>
        /// 西门子PLC类型
        /// </summary>
        public static List<Val_Des> PLCCpuTypes { get; set; } = GetVal_Dess<PLCCpuType>(false);
        /// <summary>
        /// MC协议的PLC类型
        /// </summary>
        public static List<Val_Des> McTypes { get; set; } = GetVal_Dess<McType>(false);
        /// <summary>
        /// PLC数据类型
        /// </summary>
        public static List<Val_Des> PLCDataTypes { get; set; } = GetVal_Dess<PLCDataType>(true);
        /// <summary>
        /// MC区域类型
        /// </summary>
        public static List<Val_Des> MCDeviceTypes { get; set; } = GetVal_Dess<MCDeviceType>(true);
        /// <summary>
        /// Modbus 区域类型
        /// </summary>
        public static List<Val_Des> ModbusAreaTypes { get; set; } = GetVal_Dess<ModbusAreaType>(true);
        /// <summary>
        /// 读写类型
        /// </summary>
        public static List<Val_Des> ReadOrWriteTypes { get; set; } = GetVal_Dess<ReadOrWriteType>(true);
        /// <summary>
        /// 读写类型
        /// </summary>
        public static List<Val_Des> DataTypes { get; set; } = GetVal_Dess<DataType>(true);
        /// <summary>
        /// PLC名称
        /// </summary>
        public static List<Val_Des> PLCDevids { get; set; } = new List<Val_Des>();
        /// <summary>
        /// 任务类型
        /// </summary>
        public static List<Val_Des> TaskTypeList { get; set; } = new List<Val_Des>();
        /// <summary>
        /// 地图类型
        /// </summary>
        public static List<Val_Des> MapTypeList { get; set; } = new List<Val_Des>();
        /// <summary>
        /// 区域类型
        /// </summary>
        public static List<Val_Des> AreaTypeList { get; set; } = new List<Val_Des>();
        /// <summary>
        /// AGV集合
        /// </summary>
        public static List<Val_Des> AGVList { get; set; } = new List<Val_Des>();
        /// <summary>
        /// 权限集合
        /// </summary>
        public static List<Val_Des> SysRollList { get; set; } = new List<Val_Des>();
        /// <summary>
        /// 物料类型
        /// </summary>
        public static List<Val_Des> MaterialTypes { get; set; } = new List<Val_Des>();
        /// <summary>
        ///库位编号
        /// </summary>
        public static List<Val_Des> LocationDevids { get; set; } = new List<Val_Des>();
        /// <summary>
        /// 默认任务类型
        /// </summary>
        public static List<Val_Des> TaskTypeEnumList { get; set; } = GetVal_Dess<TaskTypeEnum>(false);
        /// <summary>
        /// 默认动作类型
        /// </summary>
        public static List<Val_Des> ActionTypeEnumList { get; set; } = GetVal_Dess<ActionTypeEnum>(false);
        /// <summary>
        /// AGV动作
        /// </summary>
        public static List<Val_Des> AGVActionEnumList { get; set; } = GetVal_Dess<AGVActionEnum>();
        /// <summary>
        /// 站点动作  20240322
        /// </summary>
        public static List<Val_Des> StationActionEnumList { get; set; } = GetVal_Dess<StationActionEnum>();
        /// <summary>
        /// AGV类型
        /// </summary>
        public static List<Val_Des> AGVTypeEnumList { get; set; } = GetVal_Dess<AGVTypeEnum>();
        /// <summary>
        ///任务状态类型
        /// </summary>
        public static List<Val_Des> TaskStateEnumList { get; set; } = GetVal_Dess<TaskStateEnum>();
        /// <summary>
        /// 优先级类型
        /// </summary>
        public static List<Val_Des> PriorityEnumList { get; set; } = GetVal_Dess<PriorityEnum>();
        /// <summary>
        /// 接口类型
        /// </summary>
        public static List<Val_Des> InterfaceEnumList { get; set; } = GetVal_Dess<InterfaceEnum>();
        /// <summary>
        /// 自动刷新类型
        /// </summary>
        public static List<Val_Des> AutomaticTypeEnumList { get; set; } = GetVal_Dess<AutomaticTypeEnum>();
        /// <summary>
        /// 自动刷新类型2 20250904
        /// </summary>
        //public static List<Val_Des> ActionTypeTwoEnumList { get; set; } = GetVal_Dess<ActionTypeTwoEnum>();
        /// <summary>
        /// 物料类型
        /// </summary>
        public static List<Val_Des> MaterialTypeEnumList { get; set; } = GetVal_Dess<MaterialTypeEnum>();
        /// <summary>
        /// 库位名称
        /// </summary>
        public static List<Val_Des> LocationNameEnumist { get; set; } = GetVal_Dess<LocationNameEnum>();
        /// <summary>
        ///任务状态类型
        /// </summary>
        public static List<Val_Des> TaskStatusEnumList { get; set; } = GetVal_Dess<TaskStatusEnum>();
        #endregion

        /// <summary>
        /// 用于等程序关闭时候把线程关闭掉
        /// </summary>
        public static bool isClosing { get; set; } = true;
        /// <summary>
        /// 登录用户的信息
        /// </summary>
        public static SysUserInfo UserInfo { get; set; }=new SysUserInfo();
        /// <summary>
        /// 权限信息
        /// </summary>
        public static SysRollInfo RollEntity { get; set; } = new SysRollInfo();



        public static List<Val_Des> GetVal_Dess<T>(bool addEm = false)
        {
            List<Val_Des> EnumModelList = new List<Val_Des>();
            if (addEm)
            {
                Val_Des val_des = new Val_Des() { ID = 0, Val = 0 };
                EnumModelList.Add(val_des);
            }

            Array array = Enum.GetValues(typeof(T));
            foreach (var item in array)
            {//通过遍历枚举拿到遍历的枚举值，然后根据枚举值拿到对应的枚举名称 在添加到list集合里 就Ok 很实在的方法 而且还很简单
                Val_Des EnumModel = new Val_Des();
                EnumModel.ID = Convert.ToInt32(item);
                EnumModel.Val = Convert.ToInt32(item);
                EnumModel.Description = GetEnumDescription((T)item);
                EnumModelList.Add(EnumModel);
            }
            return EnumModelList;
        }
        public static string GetEnumDescription<T>(T enumValue)
        {
            string value = enumValue.ToString();
            FieldInfo field = enumValue.GetType().GetField(value);
            object[] objs = field.GetCustomAttributes(typeof(DescriptionAttribute), false);  //获取描述属性
            if (objs == null || objs.Length == 0)  //当描述属性没有时，直接返回名称
                return value;
            DescriptionAttribute descriptionAttribute = (DescriptionAttribute)objs[0];
            return descriptionAttribute.Description;
        }

        /// <summary>
        /// 缓存架物料检测 true-有料，false-无料
        /// </summary>
        /// <param name="agvLocationInfo"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        public static bool CacheStuts(AgvLocationInfo agvLocationInfo, bool value)
        {
            bool b = false;
            if (string.IsNullOrEmpty(agvLocationInfo.points)) return b;
            var ps = GetPoints(agvLocationInfo);
            if(ps == null) return b;
            bool? resultb = ProcessPoint(ps[0], ReadOrWriteType.Read, value, out object result);
            b = resultb == true;
            return b;
        }

        public static List<int> GetPoints(AgvLocationInfo agvLocationInfo)
        {
            List<int> lists= null;
            var ps = StringProcess.SplitInt(agvLocationInfo.points);
            if (ps.Count >= agvLocationInfo.pointscount)
            {
                lists = ps;
            }
            return lists;
        }

        public static void CacheMsg(AgvLocationInfo agvLocationInfo, string msg)
        {
            if (agvLocationInfo.msg == msg) return;
            agvLocationInfo.msg= msg;
            GetData().UpdateEntityField(agvLocationInfo, "msg");
        }

        public static void TaskRemark(TaskInfo task, string remark)
        {
            if (task.remark == remark) return;
            task.remark = remark;
            GetData().UpdateEntityField(task, "remark");
        }

        public static bool ProcessPoint(int pointid, ReadOrWriteType readorwritetype, object ovalue, out object retvalue)
        {
            bool b = false;
            retvalue = null;
            var hardwarepointinfo = GlobalValues.GetData().FirstOrDefault<HardwarePointInfo>(x => x.id == pointid &&x.isenable);
            if (hardwarepointinfo == null)
            {
                return b;
            }
            var pLCParentServer = PLCServerModel.pLCParentServers.FirstOrDefault(x => x.hardwarePLCInfo.id == hardwarepointinfo.hardwareplcinfoid);
            if (pLCParentServer == null)
            {
                return b;
            }
            switch (readorwritetype)
            {
                //读取
                case ReadOrWriteType.Read:
                    b = pLCParentServer.ReadValue(hardwarepointinfo, ovalue, out retvalue);
                    break;
                //写入
                case ReadOrWriteType.Write:
                    pLCParentServer.WriteValue(hardwarepointinfo, ovalue);
                    break;
                //写入并读取
                case ReadOrWriteType.WriteOrRead:
                    b = pLCParentServer.ReadValue(hardwarepointinfo, ovalue, out retvalue);
                    if (b != true)
                    {
                        pLCParentServer.WriteValue(hardwarepointinfo, ovalue);
                    }
                    break;
                default:
                    break;
            }
            return b;
        }

        public static bool IsConnected(int pointid)
        {
            bool b = false;
            var hardwarePointInfo = GlobalValues.GetData().FirstOrDefault<HardwarePointInfo>(x => x.id == pointid);
            if (hardwarePointInfo == null)
            {
                return b;
            }
            var pLCParentServer = PLCServerModel.pLCParentServers.FirstOrDefault(x => x.hardwarePLCInfo.id == hardwarePointInfo.hardwareplcinfoid);
            if (pLCParentServer == null)
            {
                return b;
            }
            b = pLCParentServer.Connected();
            return b;
        }
        #endregion
    }
}
