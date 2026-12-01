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
    /// <summary>
    /// 全局单例入口与公共工具类（静态类）。
    /// 全项目通过它获取：EF 数据仓储、系统参数、调度核心对象（任务流程/队列/站点网络/接口调用）、
    /// 基础表缓存（站点/路线/缓存架）、枚举转下拉数据源，以及 PLC 点位读写、
    /// 任务/缓存状态落库、地图坐标换算等公共能力。
    /// </summary>
    public static class GlobalValues
    {
        /// <summary>首页地图所在的 Prism 区域名</summary>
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

        /// <summary>
        /// 判断从 startime 起经过的秒数是否已达到/超过阈值 second。
        /// </summary>
        /// <param name="startime">计时起点（如任务创建/下发时间）</param>
        /// <param name="second">超时阈值（秒）</param>
        /// <param name="times">输出：实际已过去的秒数（仅由分、秒折算，忽略小时/天部分）</param>
        /// <returns>true 表示已超时</returns>
        public static bool IsTimeOut(DateTime startime,int second,out int times)
        {
            TimeSpan timeSpan = DateTime.Now - startime;
            // 按分*60+秒折算成总秒数
            times = timeSpan.Minutes * 60 + timeSpan.Seconds;
            bool b = times >= second;
            return b;
        }

        #region 系统数据
        /// <summary>EF 仓储单例的加锁对象，保证并发下只创建一个实例</summary>
        private static object eflockobj = new object();
        /// <summary>EF 仓储单例实例（首次访问时创建）</summary>
        private static EFServiceBase efServiceBase { get; set; }
        /// <summary>
        /// 获取全局 EF 数据仓储（单例，双检加锁 + ?? 懒加载）。
        /// 所有数据库增删改查都通过它进行。
        /// </summary>
        /// <returns>全局唯一的 EFServiceBase 实例</returns>
        public static EFServiceBase GetData()
        {
            lock (eflockobj)
            {
                return efServiceBase ?? (efServiceBase = new EFServiceBase());
            }
        }

        /// <summary>系统参数单例的加锁对象</summary>
        private static object settinglockobj = new object();
        /// <summary>系统参数单例实例</summary>
        private static SettingPara settingPara { get; set; }
        /// <summary>
        /// 获取系统参数（单例）。首次调用时从数据库/配置加载并缓存，后续直接返回同一实例。
        /// </summary>
        /// <returns>全局唯一的 SettingPara 实例</returns>
        public static SettingPara GetSetting()
        {
            lock (settinglockobj)
            {
                return settingPara ?? (settingPara = SettingPara.LoadSetting());
            }
        }

        /// <summary>任务流程模型单例的加锁对象（注意此处是字符串锁对象）</summary>
        private static string tasklockobj = "tasklockobj";
        /// <summary>任务流程模型实例</summary>
        public static TaskProcessModel taskProcessModel { get; set; }
        /// <summary>
        /// 获取任务流程模型（单例）：负责任务的派发、执行流程推进。
        /// </summary>
        /// <returns>全局唯一的 TaskProcessModel 实例</returns>
        public static TaskProcessModel GetTaskProcessModel()
        {
            lock (tasklockobj)
            {
                return taskProcessModel ?? (taskProcessModel =new TaskProcessModel());
            }
        }

        /// <summary>任务队列模型实例</summary>
        public static QueueModel queueModel { get; set; }
        /// <summary>
        /// 获取任务队列模型（懒加载单例）：管理待执行任务队列。
        /// </summary>
        /// <returns>全局唯一的 QueueModel 实例</returns>
        public static QueueModel GetQueueModel()
        {
            return queueModel ?? (queueModel = new QueueModel());
        }
        /// <summary>站点网络模型单例的加锁对象</summary>
        private static string netlock = "netlock";
        /// <summary>站点网络模型实例</summary>
        private static StationNetwork stationNetwork { get; set; }
        /// <summary>
        /// 获取站点网络模型（单例）：负责路线寻路、站点网络拓扑。
        /// </summary>
        /// <returns>全局唯一的 StationNetwork 实例</returns>
        public static StationNetwork GetStationNetwork()
        {
            lock (netlock)
            {
                return stationNetwork ?? (stationNetwork = new StationNetwork());
            }
        }

        /// <summary>接口调用类单例的加锁对象</summary>
        private static string inlock = "inlock";
        /// <summary>接口调用类实例</summary>
        private static InterfaceUseClass interfaceUseClass { get; set; }
        /// <summary>
        /// 获取接口调用类（单例）：封装与上位/外部系统的 HTTP 通信。
        /// </summary>
        /// <returns>全局唯一的 InterfaceUseClass 实例</returns>
        public static InterfaceUseClass GetInterfaceUseClass()
        {
            lock (inlock)
            {
                return interfaceUseClass ?? (interfaceUseClass = new InterfaceUseClass());
            }
        }

        /// <summary>
        /// 上传任务日志到指定接口（序列化为 JSON 后 POST 提交）。
        /// </summary>
        /// <param name="url">接口地址</param>
        /// <param name="taskLogClass">任务日志对象</param>
        /// <param name="message">输出：接口返回/错误信息</param>
        /// <returns>true 表示提交成功</returns>
        public static bool TaskLogUpload(string url, TaskLogClass taskLogClass, ref string message)
        {
            bool b = false;
            string value = JsonConvert.SerializeObject(taskLogClass);
            b = GetInterfaceUseClass().WritePost(url, value, ref message);
            return b;
        }

        /// <summary>
        /// 上传进站/申请信息到指定接口（序列化为 JSON 后 POST 提交）。
        /// </summary>
        /// <param name="url">接口地址</param>
        /// <param name="applyEnterClass">申请进站对象</param>
        /// <param name="message">输出：接口返回/错误信息</param>
        /// <returns>true 表示提交成功</returns>
        public static bool ApplyEnterUpload(string url, ApplyEnterClass applyEnterClass, ref string message)
        {
            bool b = false;
            string value = JsonConvert.SerializeObject(applyEnterClass);
            b = GetInterfaceUseClass().WritePost(url, value, ref message);
            return b;
        }

        /// <summary>
        /// 上传任务完成信息到指定接口（序列化为 JSON 后 POST 提交）。
        /// </summary>
        /// <param name="url">接口地址</param>
        /// <param name="taskCompleteClass">任务完成对象</param>
        /// <param name="message">输出：接口返回/错误信息</param>
        /// <returns>true 表示提交成功</returns>
        public static bool TaskCompleteUpload(string url, TaskCompleteClass taskCompleteClass, ref string message)
        {
            bool b = false;
            string value = JsonConvert.SerializeObject(taskCompleteClass);
            b = GetInterfaceUseClass().WritePost(url, value, ref message);
            return b;
        }

        /// <summary>站点基础表缓存</summary>
        private static List<AgvStationInfo> agvStationInfos { get; set; }
        /// <summary>
        /// 站点集合（带缓存）：首次调用查库后缓存，后续直接返回缓存；需刷新时应先清空该缓存字段。
        /// </summary>
        /// <returns>站点基础表列表；查不到时为空列表</returns>
        public static List<AgvStationInfo> GetAgvStationInfos()
        {

            return agvStationInfos ?? (agvStationInfos = GetData().Query<AgvStationInfo>());
        }

        /// <summary>路线基础表缓存</summary>
        private static List<AgvStationNetInfo> agvStationNetInfos;
        /// <summary>
        /// 路线集合（带缓存）：首次调用查库后缓存，后续直接返回缓存。
        /// </summary>
        /// <returns>路线基础表列表；查不到时为空列表</returns>
        public static List<AgvStationNetInfo> GetAgvStationNetInfos()
        {
            return agvStationNetInfos ?? (agvStationNetInfos = GetData().Query<AgvStationNetInfo>());
        }

        /// <summary>缓存架基础表缓存</summary>
        private static List<AgvLocationInfo> agvLocationInfos { get; set; }
        /// <summary>
        /// 缓存架表（带缓存）：首次调用查库后缓存，后续直接返回缓存。
        /// </summary>
        /// <returns>缓存架基础表列表；查不到时为空列表</returns>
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



        /// <summary>
        /// 把枚举类型 T 的所有取值转换成下拉数据源 Val_Des 列表（反射枚举值 + 取 [Description]）。
        /// 项目里所有静态下拉列表（如 AGVActionEnumList）都用它初始化。
        /// </summary>
        /// <typeparam name="T">要转换的枚举类型</typeparam>
        /// <param name="addEm">是否在最前面插入一个 ID/Val 均为 0 的空项（true 用于"请选择"占位）</param>
        /// <returns>Val_Des 列表，Val 为枚举整数值，Description 为中文描述</returns>
        public static List<Val_Des> GetVal_Dess<T>(bool addEm = false)
        {
            List<Val_Des> EnumModelList = new List<Val_Des>();
            if (addEm)
            {
                // 插入空占位项，便于 ComboBox 默认不选中任何真实值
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
        /// <summary>
        /// 反射获取枚举值的 [Description] 特性文本；若未标注特性则退化为枚举名本身。
        /// </summary>
        /// <typeparam name="T">枚举类型</typeparam>
        /// <param name="enumValue">枚举值</param>
        /// <returns>特性中的中文描述，或枚举名字符串</returns>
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
        /// 读取缓存架的物料检测状态：按其第一个点位做 PLC 读取。
        /// </summary>
        /// <param name="agvLocationInfo">缓存架记录（points 为逗号分隔点位，取第一个）</param>
        /// <param name="value">读取时传给 PLC 的参数值</param>
        /// <returns>true 表示有料；points 为空/点位配置不完整或读取失败时返回 false（无料）</returns>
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

        /// <summary>
        /// 缓存架（AgvLocationInfo）点位号拆分工具：把逗号分隔的 points 字符串转为整型点位列表。
        /// </summary>
        /// <param name="agvLocationInfo">缓存架记录，其 points 为逗号分隔的点位号</param>
        /// <returns>点位号列表；当 points 为空或拆分出的点数少于 pointscount 时返回 null（表示点位配置不完整）</returns>
        public static List<int> GetPoints(AgvLocationInfo agvLocationInfo)
        {
            List<int> lists= null;
            var ps = StringProcess.SplitInt(agvLocationInfo.points);
            // 点数不足以覆盖配置的 pointscount 时视为无效，返回 null
            if (ps.Count >= agvLocationInfo.pointscount)
            {
                lists = ps;
            }
            return lists;
        }

        /// <summary>
        /// 更新缓存架的提示信息并落库（仅在内容变化时才写库，减少无谓更新）。
        /// </summary>
        /// <param name="agvLocationInfo">缓存架记录</param>
        /// <param name="msg">新的提示信息</param>
        public static void CacheMsg(AgvLocationInfo agvLocationInfo, string msg)
        {
            if (agvLocationInfo.msg == msg) return;
            agvLocationInfo.msg= msg;
            GetData().UpdateEntityField(agvLocationInfo, "msg");
        }

        /// <summary>
        /// 更新任务的备注并落库（仅在内容变化时才写库）。
        /// </summary>
        /// <param name="task">任务实体</param>
        /// <param name="remark">新的备注</param>
        public static void TaskRemark(TaskInfo task, string remark)
        {
            if (task.remark == remark) return;
            task.remark = remark;
            GetData().UpdateEntityField(task, "remark");
        }

        /// <summary>
        /// 按点位号通过 PLC 读写（核心 IO 操作）。
        /// 先查硬件点位配置，再按 PLC ID 找到对应的 PLC 连接对象执行读写。
        /// 读写类型：Read=读、Write=写、WriteOrRead=先读、读失败再写。
        /// </summary>
        /// <param name="pointid">硬件点位号（HardwarePointInfo.id）</param>
        /// <param name="readorwritetype">读写类型</param>
        /// <param name="ovalue">写入时使用的值（读取时作为读取参数传入）</param>
        /// <param name="retvalue">输出：读取到的值；读取失败时为 null</param>
        /// <returns>true 表示读/写成功；点位不存在、PLC 未配置或读取失败时返回 false</returns>
        public static bool ProcessPoint(int pointid, ReadOrWriteType readorwritetype, object ovalue, out object retvalue)
        {
            bool b = false;
            retvalue = null;
            var hardwarepointinfo = GlobalValues.GetData().FirstOrDefault<HardwarePointInfo>(x => x.id == pointid &&x.isenable);
            if (hardwarepointinfo == null)
            {
                // 点位未配置或已禁用，直接失败
                return b;
            }
            var pLCParentServer = PLCServerModel.pLCParentServers.FirstOrDefault(x => x.hardwarePLCInfo.id == hardwarepointinfo.hardwareplcinfoid);
            if (pLCParentServer == null)
            {
                // 找不到对应 PLC 连接对象，无法读写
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
                    // 写操作不关心返回值，直接写并视为成功（b 保持 false）
                    pLCParentServer.WriteValue(hardwarepointinfo, ovalue);
                    break;
                //写入并读取
                case ReadOrWriteType.WriteOrRead:
                    // 先尝试读，读失败才写（典型"读到才算完成，否则补写"的握手场景）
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

        /// <summary>
        /// 判断指定点位所属的 PLC 是否处于连接状态。
        /// </summary>
        /// <param name="pointid">硬件点位号</param>
        /// <returns>true 表示该点位所属 PLC 已连接；点位/PLC 不存在或未连接时返回 false</returns>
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
