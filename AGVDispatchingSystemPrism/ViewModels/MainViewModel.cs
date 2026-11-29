using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Models; 
using MaterialDesignThemes.Wpf;
using Newtonsoft.Json;
using Prism.Ioc;
using Prism.Regions;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls.Primitives;

namespace AGVDispatchingSystemPrism.ViewModels
{
    public class MainViewModel : BaseViewModel<MenuBarClass>
    {
        public MainModel MainModel { get; set; }

        public bool IsOpen { get; set; }
        private bool IsDelete { get; set; }

        private string runningTime;
        public string RunningTime
        {
            get { return runningTime; }
            set { runningTime = value; RaisePropertyChanged(); }
        }

        private IRegionNavigationJournal journal;

        private string userName;
        public string UserName
        {
            get { return userName; }
            set { userName = value; RaisePropertyChanged(); }
        }

        private string queryField;
        public string QueryField
        {
            get { return queryField; }
            set
            {
                lock ("QueryField")
                {
                    if (queryField == value) return;
                    queryField = value;
                    if (string.IsNullOrEmpty(queryField))
                    {
                        Lists.Clear();
                        Lists.AddRange(hisls);
                    }
                    else
                    {
                        Lists.Clear();
                        var querylists = hisls.Where(x => x.Title.Contains(queryField));
                        Lists.AddRange(querylists);
                    }
                    RaisePropertyChanged();
                }
            }
        }

        public MainViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            MainModel = new MainModel();
            LoadComList();
            Task.Factory.StartNew(LoadRunningTime);
        }


        private void ProcessingCache()
        {
            try
            {
                int count = GlobalValues.GetSetting().DeleteTaskCount;
                var agvalarmrecordinfo = GlobalValues.GetData().Query<AgvAlarmRecordInfo>().OrderBy(x => x.id).LastOrDefault();
                if (agvalarmrecordinfo != null)
                {
                    int agvalarmrecordinfoid = agvalarmrecordinfo.id - count;
                    var lists = GlobalValues.GetData().Query<AgvAlarmRecordInfo>(x => x.id < agvalarmrecordinfoid);
                    foreach (var list in lists)
                    {
                        GlobalValues.GetData().Delete<AgvAlarmRecordInfo>(list);
                    }
                }

                var taskactiondetailinfo = GlobalValues.GetData().Query<TaskActionDetailInfo>().OrderBy(x => x.id).LastOrDefault();
                if (taskactiondetailinfo != null)
                {
                    int taskactiondetailinfoid = taskactiondetailinfo.id - count;
                    var lists = GlobalValues.GetData().Query<TaskActionDetailInfo>(x => x.id < taskactiondetailinfoid);
                    foreach (var list in lists)
                    {
                        GlobalValues.GetData().Delete<TaskActionDetailInfo>(list);
                    }
                }

                var taskloginfo = GlobalValues.GetData().Query<TaskLogInfo>().OrderBy(x => x.id).LastOrDefault();
                if (taskloginfo != null)
                {
                    int taskloginfoid = taskloginfo.id - count;
                    var lists = GlobalValues.GetData().Query<TaskLogInfo>(x => x.id < taskloginfoid);
                    foreach (var list in lists)
                    {
                        GlobalValues.GetData().Delete<TaskLogInfo>(list);
                    }
                }
                var taskhisinfo = GlobalValues.GetData().Query<TaskHisInfo>().OrderBy(x => x.id).LastOrDefault();
                if (taskhisinfo != null)
                {
                    int taskhisinfoid = taskhisinfo.id - count;
                    var lists = GlobalValues.GetData().Query<TaskHisInfo>(x => x.id < taskhisinfoid);
                    foreach (var list in lists)
                    {
                        GlobalValues.GetData().Delete<TaskHisInfo>(list);
                    }
                }
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"处理缓存失败：【{ex.Message}】！");
            }
        }



        private void LoadComList()
        {
            try
            {
                Home();
                Login();
                #region 20240204新增
                //PLC下拉框
                GlobalValues.PLCDevids.Clear();
                var hardwarePLCInfos = GlobalValues.GetData().Query<HardwarePLCInfo>();
                GlobalValues.PLCDevids.Add(new Val_Des());
                foreach (var item in hardwarePLCInfos)
                {
                    GlobalValues.PLCDevids.Add(new Val_Des() { ID = item.id, Val = item.id, Description = item.devid });
                }
                #endregion 
                //任务类型
                GlobalValues.TaskTypeList.Clear();
                var tasktypelists = GlobalValues.GetData().Query<TaskTypeInfo>();
                GlobalValues.TaskTypeList.Add(new Val_Des());
                foreach (var item in tasktypelists)
                {
                    GlobalValues.TaskTypeList.Add(new Val_Des() { ID = item.id, Val = item.tasktype, Description = item.remark });
                }

                //地图类型
                GlobalValues.MapTypeList.Clear();
                var maplists = GlobalValues.GetData().Query<AgvMapTypeInfo>();
                foreach (var item in maplists)
                {
                    GlobalValues.MapTypeList.Add(new Val_Des() { ID = item.id, Val = item.maptype, Description = item.remark });
                }

                //区域类型
                GlobalValues.AreaTypeList.Clear();
                var arealists = GlobalValues.GetData().Query<AgvAreaTypeInfo>();
                GlobalValues.AreaTypeList.Add(new Val_Des());
                foreach (var item in arealists)
                {
                    GlobalValues.AreaTypeList.Add(new Val_Des() { ID = item.id, Val = item.areatype, Description = item.remark });
                }

                //AGV集合
                GlobalValues.AGVList.Clear();
                var agvlists = GlobalValues.GetData().Query<AgvInfo>();
                foreach (var item in agvlists)
                {
                    GlobalValues.AGVList.Add(new Val_Des() { ID = item.id, Val = item.devid, Description = $"{item.devid}" });
                }
                //物料类型
                GlobalValues.MaterialTypes.Clear();
                var sysMaterialInfos = GlobalValues.GetData().Query<SysMaterialInfo>();
                GlobalValues.MaterialTypes.Add(new Val_Des());
                foreach (var item in sysMaterialInfos)
                {
                    GlobalValues.MaterialTypes.Add(new Val_Des() { ID = item.id, Vals = item.sysmaterialtype, Description = item.sysmaterialname });
                }
                //库位编号
                GlobalValues.LocationDevids.Clear();
                var agvLocationInfos = GlobalValues.GetData().Query<AgvLocationInfo>();
                GlobalValues.LocationDevids.Add(new Val_Des());
                foreach (var item in agvLocationInfos)
                {
                    GlobalValues.LocationDevids.Add(new Val_Des() { ID = item.id, Val = item.id, Description = item.devid });
                }
                //权限
                GlobalValues.SysRollList.Clear();
                var sysrolllists = GlobalValues.GetData().Query<SysRollInfo>();
                foreach (var item in sysrolllists)
                {
                    GlobalValues.SysRollList.Add(new Val_Des() { ID = item.id, Val = item.id, Description = item.rollname });
                }
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"加载下拉框数据报错：【{ex.Message}】！");
            }
        }

        /// <summary>
        /// 后退
        /// </summary>
        public override void BtnSix()
        {
            if (journal?.CanGoBack == true)
            {
                journal.GoBack();
            }
        }
        /// <summary>
        /// 前进
        /// </summary>
        public override void BtnTwo()
        {
            if (journal?.CanGoForward == true)
            {
                journal.GoForward();
            }
        }
        /// <summary>
        /// 页面跳转
        /// </summary>
        public override void BtnThree()
        {
            if (List == null || string.IsNullOrEmpty(List.NameSpace)) return;
            if (!List.IsEnable)
            {
                GrowlModel.Info("当前用户没有打开该页面权限！");
                return;
            }
            NavigationParameters keys = new NavigationParameters();
            keys.Add("Title", List.Title);
            regionManager.Regions[GlobalValues.HomeViewRegionName].RequestNavigate(List.NameSpace, back => {
                journal = back.Context.NavigationService.Journal;
            }, keys);
        }
        /// <summary>
        /// 主页页面跳转
        /// </summary>
        /// <param name="obj"></param>
        public override void BtnFour()
        {
            Home();
        }
        /// <summary>
        /// 开启所有车的线程
        /// </summary>
        public override void BtnFive()
        {
            lock ("BtnFive")
            {
                if (IsOpen)
                {
                    GrowlModel.Info("已经开启过，只能重启软件开启！");
                    return;
                }
                IsOpen = true;
                try
                {
                    foreach (var agvmodel in AGVModel.AGVModels)
                    {
                        if (!agvmodel.IsStartUP)
                        {
                            agvmodel.AGVStateServer.StartService();
                            agvmodel.ReturnInitial();
                            agvmodel.OccupyDeviceTypeClass();
                        }
                        Task.Delay(PineMath.MinTime).Wait();
                    }
                    Task.Delay(PineMath.TwoTime).Wait();
                    foreach (var agvmodel in AGVModel.AGVModels)
                    {
                        agvmodel.StartUpAGV();
                    }
                }
                catch (Exception ex)
                {
                    GrowlModel.Warning("开启AGV线程失败！");
                }
            }
        }
        public override void BtnEleven(object obj)
        {
            if (GlobalValues.UserInfo != null && GlobalValues.UserInfo.id > 0)
            {
                GlobalValues.UserInfo.signouttime = StringProcess.NowTime3;
                GlobalValues.GetData().Update<SysUserInfo>(GlobalValues.UserInfo);
            }
            GlobalValues.UserInfo = new SysUserInfo();
            GlobalValues.RollEntity = new SysRollInfo();
            Home();
            Login();
        }

        private void Home()
        {
            Task.Run(async () =>
            {
                await Task.Delay(500);
                Application.Current.Dispatcher.Invoke(() =>
                {
                    regionManager.Regions[GlobalValues.HomeViewRegionName].RequestNavigate(GlobalValues.HomeViewRegionName, back =>
                    {
                        journal = back.Context.NavigationService.Journal;
                    });
                });
            });
        }


        private void Login()
        {
            Task.Run(async () =>
            {
                await Task.Delay(500);
                Application.Current.Dispatcher.Invoke(() =>
                {
                    try
                    {
                        dialogService.ShowDialog("LoginDialog", callback =>
                        {
                            if (GlobalValues.UserInfo != null && GlobalValues.RollEntity != null)
                            {
                                UserName = $"{GlobalValues.UserInfo?.username}-{GlobalValues.RollEntity?.rollname}";
                            }
                        });
                        CreateMenuBar();
                    }
                    catch (Exception ex)
                    {
                        GrowlModel.Error(ex.Message);
                    }
                });
            });
        }

        private void CreateMenuBar()
        {
            Lists.Clear();
            hisls.Clear();
            //任务模块
            AddMenuBar("CalendarCheckOutline", "Task-任务信息", "TaskMgrView", GlobalValues.RollEntity.taskmanagement);
            AddMenuBar("PostOutline", "Task-任务日志", "TaskLogMgrView", GlobalValues.RollEntity.tasklogmanagement);
            AddMenuBar("ClipboardTextClockOutline", "Task-历史任务", "TaskHisMgrView", GlobalValues.RollEntity.histaskmanagement);
            AddMenuBar("FormatListBulletedType", "Task-任务类型", "TaskTypeMgrView", GlobalValues.RollEntity.tasktypemanagement);
            AddMenuBar("CarTractionControl", "Task-任务动作", "TaskActionDetailMgrView", GlobalValues.RollEntity.taskactiondetailmanagement);
            AddMenuBar("MaterialDesign", "Task-任务库存", "TaskMaterialMgrView", GlobalValues.RollEntity.taskmaterialmanagement);

            //PLC管理20240202
            AddMenuBar("Devices", "Hard-PLC管理", "HardwarePLCInfoView", GlobalValues.RollEntity.hardwareplcmanagement);
            AddMenuBar("VectorPointSelect", "Hard-PLC点位", "HardwarePointInfoView", GlobalValues.RollEntity.hardwarepointmanagement);
            AddMenuBar("StateMachine", "Hard-PLC点位状态", "HardwarePointStatusView", GlobalValues.RollEntity.devidstatusmanagement);

            //AGV模块
            AddMenuBar("Car", "AGV-AGV管理", "AGVMgrView", GlobalValues.RollEntity.agvmanagement);
            AddMenuBar("CarMultiple", "AGV-队列管理", "AGVQueueMgrView", GlobalValues.RollEntity.agvqueuemanagement);
            AddMenuBar("CarSettings", "AGV-休息管理", "AGVRestMgrView", GlobalValues.RollEntity.agvrestmanagement);
            AddMenuBar("CarElectric", "AGV-充电管理", "AGVChargeMgrView", GlobalValues.RollEntity.agvchargemanagement);
            AddMenuBar("Warehouse", "AGV-库位管理", "AGVLocationMgrView", GlobalValues.RollEntity.agvlocationmanagement);
            AddMenuBar("SitemapOutline", "AGV-站点管理", "AGVStationMgrView", GlobalValues.RollEntity.agvstationmanagement);
            AddMenuBar("Routes", "AGV-路线管理", "AGVStationNetMgrView", GlobalValues.RollEntity.agvstationnetmanagement);
            AddMenuBar("Lan", "AGV-区域管理", "AGVAreaTypeMgrView", GlobalValues.RollEntity.agvareatypemanagement);
            AddMenuBar("MapClockOutline", "AGV-地图管理", "AGVMapTypeMgrView", GlobalValues.RollEntity.agvmapmanagement);
            AddMenuBar("DatabaseImportOutline", "AGV-地图导入", "AGVMapImportView", GlobalValues.RollEntity.agvmapresourcemanagement);
            AddMenuBar("DoorSlidingOpen", "AGV-门控管理", "AGVAutomaticDoorMgrView", GlobalValues.RollEntity.agvautomaticdoormanagement);
            AddMenuBar("Artboard", "AGV-缓存架状态", "AGVCacheMgrView", GlobalValues.RollEntity.devidstatusmanagement);
            AddMenuBar("DoorSliding", "AGV-自动门状态", "AGVDoorMgrView", GlobalValues.RollEntity.devidstatusmanagement);
            AddMenuBar("TruckAlertOutline", "AGV-故障码", "AgvAlarmMgrView", GlobalValues.RollEntity.agvalarmmanagement);
            AddMenuBar("FileDocumentAlertOutline", "AGV-故障记录", "AgvAlarmRecordMgrView", GlobalValues.RollEntity.agvalarmrecordmanagement);
            //系统配置
            AddMenuBar("FormatListBulletedType", "Sys-物类管理", "SysMaterialMgrView", GlobalValues.RollEntity.sysmaterialmanagement);
            AddMenuBar("ExpansionCard", "Sys-接口管理", "SysAddressMgrView", GlobalValues.RollEntity.sysaddressmanagement);
            AddMenuBar("AccountWrenchOutline", "Sys-权限管理", "SysRollMgrView", GlobalValues.RollEntity.sysrollmanagement);
            AddMenuBar("AccountDetails", "Sys-用户管理", "SysUserMgrView", GlobalValues.RollEntity.sysusermanagement);
            AddMenuBar("CogSyncOutline", "Sys-系统配置", "SysConfigurationView", GlobalValues.RollEntity.sysconfmanagement);
            hisls.AddRange(Lists);
        }

        private void AddMenuBar(string icon, string title, string nameSpace, bool isadd)
        {
            if (isadd)
            {
                Lists.Add(new MenuBarClass() { Icon = icon, Title = title, NameSpace = nameSpace, IsEnable = isadd });
            }
        }


        private void LoadRunningTime()
        {
            while (GlobalValues.isClosing)
            {
                try
                {
                    Task.Delay(PineMath.MaxTime).Wait();
                    RunningTime = StringProcess.NowTime3;
                    string pwd = RunningTime.Substring(0, 7);
                    pwd = StringProcess.GetMD5String(pwd, pwd);
                    if (!GlobalValues.GetSetting().IsEncryption && pwd != GlobalValues.GetSetting().Encryption)
                    {
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            try
                            {
                                dialogService.ShowDialog("EncryptionDialog", callback =>
                                {
                                });
                            }
                            catch (Exception ex)
                            {
                                GrowlModel.Error(ex.Message);
                            }
                        });
                    }
                    else
                    {
                        foreach (var AutomaticDoorModel in AutomaticDoorModel.AutomaticDoorModels)
                        {
                            AutomaticDoorModel.InitObj();
                        }
                    }

                    DateTime now = DateTime.Now;
                    if (now.Day == 10)
                    {
                        if (!IsDelete)
                        {
                            Task.Factory.StartNew(ProcessingCache);
                            IsDelete = true;
                        }
                    }
                    else
                    {
                        IsDelete = false;
                    }
                }
                catch (Exception ex)
                {

                }
            }
        }
    }
}
