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
    public class HomeViewModel : BaseViewModel<BaseMinViewModelTemplate>
    {
        public HomeViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            InitHomeVM();
        }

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
                        Location = new Point(200 + 30 * index, 60)
                    };
                    agvmodel.AGVViewModel = agvvm;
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
        private AGVSuperClass GetAGVSuperClass(int agvtype,AGVModel agvmodel)
        {
            AGVSuperClass aGVSuperClass = null;
            try
            {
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
        /// 加载加载休息站和充电站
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
