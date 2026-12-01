using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Models;
using AGVDispatchingSystemPrism.Properties;
using HandyControl.Controls;
using Prism.Regions;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace AGVDispatchingSystemPrism.ViewModels
{
    /// <summary>
    /// 首页看板 ViewModel（对应 HomeView）。
    /// 首页不是表格管理页，而是把地图上的各类"图元"组装成一个集合：地图底图(MAPViewModel)、
    /// AGV 图标(AGVViewModel)、充电站/休息站(DeviceViewModel)、自动门(AutomaticDoorViewModel)。
    /// 这些图元都继承 BaseMinViewModelTemplate，统一放入 Lists，由 HomeView 用 ItemsControl 按类型套用数据模板绘制。
    /// 同时负责按 AGV 车型创建对应的业务对象(AGVSuperClass)，并把站点刷新任务注册到任务处理模型。
    /// </summary>
    public class HomeViewModel : BaseViewModel<BaseMinViewModelTemplate>
    {
        /// <summary>
        /// 构造函数：注入 Prism 的区域管理器与弹窗服务，随后立即装配首页所有图元。
        /// </summary>
        /// <param name="regionManager">Prism 区域管理器（首页本身不做区域导航，交由基类保存）</param>
        /// <param name="dialogService">弹窗服务，会透传给 AGV/自动门等图元，供其弹右键菜单对话框</param>
        public HomeViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            InitHomeVM();
        }

        /// <summary>
        /// 首页图元装配入口：依次加载地图、AGV、休息/充电站、自动门。
        /// </summary>
        private void InitHomeVM()
        {
            //加载地图   
            MAPViewModel MAPViewModel = new MAPViewModel();
            Lists.Add(MAPViewModel);

            //加载AGV图标
            LoadAGVVM();
            //加载休息区和充电站
            LoadRestorChargeVM();
            //加载自动门图标
            LoadAutomaticDoorVM();
        }


        /// <summary>
        /// 加载AGV图标
        /// </summary>
        private void LoadAGVVM()
        {
            try
            {
                //筛选要启用的AGV
                var agvinfos = GlobalValues.GetData().Query<AgvInfo>(x => x.isenable).OrderBy(x => x.devid);
                var areatypeinfos = GlobalValues.GetData().Query<AgvAreaTypeInfo>();
                int index = 0;
                foreach (var agvinfo in agvinfos)
                {
                    AGVModel agvmodel = new AGVModel()
                    {
                        agvinfo = agvinfo,
                        logclass = new LogClass($"AGV-{agvinfo.devid}", PineMath.LogsNumber),
                    };
                    agvmodel.agvsuperclass = GetAGVSuperClass(agvinfo.agvtype, agvmodel);
                    var agvareatypeinfos = areatypeinfos.Where(x => x.maptype == agvinfo.maptype);
                    if (agvareatypeinfos != null && agvareatypeinfos.Count() > 0)
                    {
                        agvmodel.AreaTypes.AddRange(agvareatypeinfos.Select(x => x.areatype));
                    }
                    var agvvm = new AGVViewModel(dialogService)
                    {
                        AGVModel = agvmodel,
                        DeviceID = $"{agvinfo.devid}",
                        //启动时先按序号横向排开占个位，真实位置会由站点坐标实时刷新
                        Location = new Point(200 + 30 * index, 60)
                    };
                    agvmodel.AGVViewModel = agvvm;
                    //路径图元必须先于 AGV 图元加入集合，保证画布上路径在下、车辆在上
                    Lists.Add(agvmodel.PathViewModel);
                    Lists.Add(agvmodel.AGVViewModel);
                    agvmodel.logclass.Push($"AGV对象-{agvinfo.devid}已加载");
                    index++;
                }
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"加载AGV图标报错：{ex.Message}!");
            }
        }
        /// <summary>
        /// 按 AGV 车型(AGVTypeEnum)创建对应的业务子类实例（举升/牵引/地牛/堆垛等）。
        /// 每个子类封装该车型特有的动作与设备占用逻辑，AGVModel 后续的任务执行都委托给它。
        /// </summary>
        /// <param name="agvtype">数据库 agvinfo.agvtype 字段，对应 AGVTypeEnum</param>
        /// <param name="agvmodel">该 AGV 的运行时模型，会反向注入到业务子类中</param>
        /// <returns>对应车型的业务对象；未知类型返回 null</returns>
        private AGVSuperClass GetAGVSuperClass(int agvtype,AGVModel agvmodel)
        {
            AGVSuperClass aGVSuperClass = null;
            try
            {
                //按车型枚举分派，每种车型对应一套独立的动作实现
                switch((AGVTypeEnum)agvtype)
                {
                    case AGVTypeEnum.LiftAGV:
                        aGVSuperClass = new LiftClass(agvmodel);//举升AGV
                        break;
                    case AGVTypeEnum.TowAGV:
                        aGVSuperClass = new TowClass(agvmodel);//牵引AGv
                        break;
                    case AGVTypeEnum.CattleAGV:
                        aGVSuperClass = new CattleClass(agvmodel);//地牛AGV
                        break;
                    case AGVTypeEnum.StackingAGV:
                        aGVSuperClass = new StackingClass(agvmodel);//卷筒堆垛AGV
                        break;
                    case AGVTypeEnum.GearAGV:
                        aGVSuperClass = new GearClass(agvmodel);//插齿堆垛AGV
                        break;
                    case AGVTypeEnum.CantileverAxisAGV:
                        aGVSuperClass = new CantileverAxisClass(agvmodel);//悬臂轴AGV
                        break;
                    case AGVTypeEnum.DualLiftAGV:
                        aGVSuperClass = new DualLiftClass(agvmodel);//双举升AGV  //20240413
                        break;
                    case AGVTypeEnum.RollerAGV:
                        aGVSuperClass = new RollerClass(agvmodel);//辊筒agv 20250926
                        break;

                    default:
                        break;
                }
            }
            catch(Exception ex)
            {
                GrowlModel.Error($"加载AGV类型对象报错：{ex.Message}!");
            }
            return aGVSuperClass;
        }


        /// <summary>
        /// 加载休息站和充电站图元：先查休息站(AgvRestInfo)再查充电站(AgvChargeInfo)，都走同一套图元创建逻辑。
        /// </summary>
        private void LoadRestorChargeVM()
        {
            try
            {
                var restdevices = GlobalValues.GetData().Query<AgvRestInfo>(x => x.isenable).OrderBy(x => x.devid);
                LoadDevices(restdevices);
                var chargedevices = GlobalValues.GetData().Query<AgvChargeInfo>(x => x.isenable).OrderBy(x => x.devid);
                LoadDevices(chargedevices);
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"加载休息站点or充电站点图标报错：{ex.Message}!");
            }
        }

        /// <summary>
        /// 创建休息站图元：为每个休息站生成 DeviceModel + DeviceViewModel，并登记一条"回休息站"任务。
        /// </summary>
        /// <param name="devices">休息站配置集合（AgvRestInfo）</param>
        /// <param name="y">图元在首页画布上的初始 Y 坐标（休息站与充电站分行摆放）</param>
        /// <param name="deviceTypeEnum">设备类型，决定图元配色/图标</param>
        private void LoadDevices(IEnumerable<AgvRestInfo> devices, int y = 90, DeviceTypeEnum deviceTypeEnum = DeviceTypeEnum.AGVRest)
        {
            int index = 0;
            foreach (var device in devices)
            {
                DeviceModel deviceModel = new DeviceModel();
                deviceModel.id = device.id;
                deviceModel.Devid = device.devid;
                deviceModel.Station = device.station;
                deviceModel.DeviceType = deviceTypeEnum;
                deviceModel.Agvdevid = device.agvdevid;

                GlobalValues.GetTaskProcessModel().CreatTask((int)TaskTypeEnum.Rest, device.devid, deviceModel.MapType, deviceModel.AreaType, device.station, device.agvdevid);

                DeviceViewModel deviceViewModel = new DeviceViewModel()
                {
                    DeviceID = device.devid,
                    Station = device.station,
                    Agvdevid = device.agvdevid,
                    DeviceModel = deviceModel
                };
                deviceViewModel.Location =  new Point(200 + 30 * index, y);
                deviceViewModel.DeviceName = device.remark;
                deviceModel.deviceViewModel = deviceViewModel;
                Lists.Add(deviceViewModel);
                index++;
            }
        }

        /// <summary>
        /// 创建充电站图元：为每个充电站生成 DeviceModel + DeviceViewModel，并登记一条"去充电"任务。
        /// </summary>
        /// <param name="devices">充电站配置集合（AgvChargeInfo）</param>
        /// <param name="y">图元在首页画布上的初始 Y 坐标</param>
        /// <param name="deviceTypeEnum">设备类型，决定图元配色/图标</param>
        private void LoadDevices(IEnumerable<AgvChargeInfo> devices, int y = 120, DeviceTypeEnum deviceTypeEnum = DeviceTypeEnum.AGVCharger)
        {
            int index = 0;
            foreach (var device in devices)
            {
                DeviceModel deviceModel = new DeviceModel();
                deviceModel.id = device.id;
                deviceModel.Devid = device.devid;
                deviceModel.Station = device.station;
                deviceModel.MapType = device.maptype;
                deviceModel.AreaType = device.areatype;
                deviceModel.DeviceType = deviceTypeEnum;

                GlobalValues.GetTaskProcessModel().CreatTask((int)TaskTypeEnum.Charge, device.devid, device.maptype, device.areatype, device.station);
                DeviceViewModel deviceViewModel = new DeviceViewModel()
                {
                    DeviceID = device.devid,
                    Station = device.station,
                    DeviceModel = deviceModel
                };
                deviceViewModel.Location = new Point(200 + 30 * index, y) ;
                deviceViewModel.DeviceName = device.remark;
                deviceModel.deviceViewModel = deviceViewModel;
                Lists.Add(deviceViewModel);
                index++;
            }
        }
        /// <summary>
        /// 加载自动门
        /// </summary>
        private void LoadAutomaticDoorVM()
        {
            try
            {
                var automaticDoors = GlobalValues.GetData().Query<AgvAutomaticDoorInfo>(x => x.isenable).OrderBy(x => x.devid);
                int index = 0;
                foreach (var item in automaticDoors)
                {
                    AutomaticDoorModel automaticDoorModel = new AutomaticDoorModel()
                    {
                        AgvAutomaticDoorInfo = item,
                        logClass = new LogClass($"自动门-{item.devid}")
                    };
                    AutomaticDoorViewModel automaticDoorViewModel = new AutomaticDoorViewModel(dialogService)//20240202
                    {
                        DeviceID =$"{item.devid}",
                        agvAutomaticDoorInfo= item,
                        automaticDoorModel = automaticDoorModel,
                        Location = new Point(200 + 30 * index, 180),
                        DeviceName =  item.remark,
                    };
                    automaticDoorModel.AutomaticDoorViewModel = automaticDoorViewModel;
                    Lists.Add(automaticDoorViewModel);
                    index++;
                }
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"加载自动门图标报错：{ex.Message}!");
            }
        }
    }
}
