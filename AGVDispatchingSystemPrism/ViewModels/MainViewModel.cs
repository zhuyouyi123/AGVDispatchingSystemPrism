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
    /// <summary>
    /// 主窗口 ViewModel（对应 MainView，程序 Shell）。
    /// 职责包括：构建左侧菜单树（按当前角色权限过滤）、通过 Prism 区域导航把各管理页切到右侧内容区、
    /// 维护登录用户与角色显示、启动时预加载各类下拉框数据到 GlobalValues、以及系统启停（批量开启 AGV 通讯线程）。
    /// </summary>
    public class MainViewModel: BaseViewModel<MenuBarClass>
    {
        /// <summary>主窗口运行时模型（保存全局状态等，供界面其他部分共享）</summary>
        public MainModel MainModel { get; set; }

        private string runningTime;
        /// <summary>标题栏显示的当前系统时间，由后台循环定时刷新</summary>
        public string RunningTime
        {
            get { return runningTime; }
            set { runningTime = value; RaisePropertyChanged(); }
        }

        /// <summary>区域导航日志，用于"后退/前进"按钮</summary>
        private IRegionNavigationJournal journal;
        /// <summary>完整菜单集合（不受搜索过滤影响），搜索框清空时用它还原菜单树</summary>
        public ObservableCollection<MenuBarClass> hidelists;

        private string userName;
        /// <summary>当前登录用户显示文本，格式为"用户名-角色名"</summary>
        public string UserName
        {
            get { return userName; }
            set { userName = value; RaisePropertyChanged(); }
        }

        private string queryField;

        /// <summary>菜单搜索关键字：输入时按标题模糊过滤菜单，清空时还原完整菜单</summary>
        public string QueryField
        {
            get { return queryField; }
            set 
            {
                //加锁防止快速输入时多次并发改写集合
                lock ("QueryField")
                {
                    if (queryField == value) return;
                    queryField = value;
                    if (string.IsNullOrEmpty(queryField))
                    {
                        Lists.Clear();
                        Lists.AddRange(hidelists);
                    }
                    else
                    {
                        Lists.Clear();
                        var querylists = hidelists.Where(x => x.Title.Contains(queryField));
                        Lists.AddRange(querylists);
                    }
                    RaisePropertyChanged();
                }
            }
        }


        /// <summary>
        /// 构造函数：初始化主模型，后台开启"定期清理冗余数据"与"标题栏时钟"两个常驻任务，并预加载菜单与下拉框数据。
        /// </summary>
        /// <param name="regionManager">Prism 区域管理器，用于把管理页导航到主内容区</param>
        /// <param name="dialogService">弹窗服务，用于登录弹窗</param>
        public MainViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            MainModel = new MainModel();
            Task.Factory.StartNew(ProcessingCache);//打开系统清除冗余数据 20250709
            hidelists = new ObservableCollection<MenuBarClass>();
            LoadComList();
            Task.Factory.StartNew(LoadRunningTime);
          
        }

        /// <summary>防重复标记：同一分钟内只执行一次清理，避免循环里反复删除</summary>
        private bool IsDeleteAuto { get; set; }//20260423

        /// <summary>
        /// 常驻后台任务：在每月固定日期(5/10/15/20/28号)的 07:30 定时删除任务动作明细的历史冗余数据。
        /// 只保留最近 SaveCount 条，超过部分按 id 从旧到新删除，防止数据库无限膨胀。
        /// </summary>
        private void ProcessingCache()
        {
            //GlobalValues.isClosing 为 true 表示系统仍在运行，循环常驻直到程序关闭
            while (GlobalValues.isClosing)
            {
                try
                {
                    DateTime now = DateTime.Now;
                    //命中清理时间窗口才执行，其余时间只做一次标记复位
                    if ((now.Day == 5 || now.Day == 10 || now.Day == 15 || now.Day == 20 || now.Day == 28 ) && (now.Hour == 7) && (now.Minute == 30))
                    {
                        if (!IsDeleteAuto)
                        {
                            int count = GlobalValues.GetSetting().SaveCount;

                            //var agvalarmrecordinfo = GlobalValues.GetData().Query<AgvAlarmRecordInfo>().OrderBy(x => x.id).LastOrDefault();
                            //if (agvalarmrecordinfo != null)
                            //{
                            //    int agvalarmrecordinfoid = agvalarmrecordinfo.id - count;
                            //    var lists = GlobalValues.GetData().Query<AgvAlarmRecordInfo>(x => x.id < agvalarmrecordinfoid);
                            //    foreach (var item in lists)
                            //    {
                            //        GlobalValues.GetData().Delete<AgvAlarmRecordInfo>(item);
                            //    }
                            //}

                            var taskactiondetailinfo = GlobalValues.GetData().Query<TaskActionDetailInfo>().OrderBy(x => x.id).LastOrDefault();
                            if (taskactiondetailinfo != null)
                            {
                                //以最末一条记录 id 减去保留条数得到删除边界，小于该边界的历史记录全部删除
                                int taskactiondetailinfoid = taskactiondetailinfo.id - count;
                                var lists = GlobalValues.GetData().Query<TaskActionDetailInfo>(x => x.id < taskactiondetailinfoid);
                                foreach (var item in lists)
                                {
                                    GlobalValues.GetData().Delete<TaskActionDetailInfo>(item);
                                }
                            }
                            GrowlModel.Success($"定期删除冗余数据");
                        }
                        IsDeleteAuto = true;
                    }
                    else
                    {
                        IsDeleteAuto = false;
                    }
                    Task.Delay(PineMath.TwoTenSeconds).Wait();
                }
                catch (Exception ex)
                {
                    //异常时加大间隔再重试，避免出错后高频刷屏
                    Task.Delay(PineMath.MaxTime).Wait();
                }
            }
        }


        /// <summary>
        /// 启动时把各业务下拉框的候选数据一次性读入 GlobalValues 静态缓存（PLC、任务类型、地图/区域类型、AGV、物料、库位、角色）。
        /// 各管理页的下拉框直接绑定这些缓存，避免每次打开页面都重复查库。
        /// </summary>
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
                    GlobalValues.SysRollList.Add(new Val_Des() { ID = item.id, Val = item.id, Description = item.rollname});
                }               
            }
            catch(Exception ex) 
            {
                GrowlModel.Error($"加载下拉框数据报错：【{ex.Message}】！");
            }
        }

        /// <summary>
        /// 按钮一：主窗口"后退"，按区域导航日志回退到上一个页面。
        /// </summary>
        public override void BtnOne()
        {
            if (journal?.CanGoBack == true)
            {
                journal.GoBack();
            }
        }
        /// <summary>
        /// 按钮二：主窗口"前进"，按区域导航日志前进到下一个页面。
        /// </summary>
        public override void BtnTwo() 
        {
            if (journal?.CanGoForward == true)
            {
                journal.GoForward();
            }
        }
        /// <summary>
        /// 按钮三：菜单跳转。打开菜单树当前选中项对应页面，需该菜单项 IsEnable（即当前角色有该模块权限）。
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
            //导航成功后记录日志，后退/前进按钮才能生效
            regionManager.Regions[GlobalValues.HomeViewRegionName].RequestNavigate(List.NameSpace, back => {
                journal = back.Context.NavigationService.Journal;
            }, keys);
        }
        /// <summary>
        /// 按钮四：返回首页看板（导航到 HomeView）。
        /// </summary>
        /// <param name="obj"></param>
        public override void BtnFour()
        {
            Home();
        }


        /// <summary>防止重复启动：AGV 通讯线程一旦开启，只能重启软件才能重新开启</summary>
        public bool IsOpen { get; set; }

        /// <summary>
        /// 按钮五：一键开启所有 AGV 的通讯服务线程（系统启停的"启动"）。
        /// 逐台启动并加延时，避免瞬间建立大量连接把 PLC/网络打满。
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
                        agvmodel.AGVStateServer.StartService();
                        Task.Delay(PineMath.MidTime).Wait();
                    }


                    //Task.Delay(PineMath.MaxTime).Wait();
                    //foreach (var agvmodel in AGVModel.AGVModels)
                    //{
                    //    agvmodel.WalkingModel.ReturnInitial();
                    //    agvmodel.OccupyDeviceTypeClass();
                    //    Task.Delay(PineMath.MinTime).Wait();
                    //}
                    //Task.Delay(PineMath.TwoTime).Wait();
                    //foreach (var agvmodel in AGVModel.AGVModels)
                    //{
                    //    agvmodel.StartUpAGV();
                    //}

                    //foreach (var agvmodel in AGVModel.AGVModels)
                    //{
                    //    if (!agvmodel.IsStartUP)
                    //    {
                    //        agvmodel.AGVStateServer.StartService();
                    //        agvmodel.WalkingModel.ReturnInitial();
                    //        agvmodel.OccupyDeviceTypeClass();
                    //    }
                    //    Task.Delay(PineMath.MinTime).Wait();
                    //}
                    //Task.Delay(PineMath.TwoTime).Wait();
                    //foreach (var agvmodel in AGVModel.AGVModels)
                    //{
                    //    agvmodel.StartUpAGV();
                    //}
                }
                catch (Exception ex)
                {
                    GrowlModel.Warning("开启AGV线程失败！");
                }
            }
        }


        /// <summary>
        /// 按钮十一：退出登录。把当前用户登出时间写库，清空登录用户与角色权限，再回到首页并重新弹出登录框。
        /// </summary>
        public override void BtnEleven(object obj)
        {
            if (GlobalValues.UserInfo != null && GlobalValues.UserInfo.id > 0)
            {
                GlobalValues.UserInfo.signouttime = StringProcess.NowTime3;
                GlobalValues.GetData().Update<SysUserInfo>(GlobalValues.UserInfo);
            }
            //清空登录态，后续所有权限判断都会因为角色为空而失效，必须重新登录
            GlobalValues.UserInfo = new SysUserInfo();
            GlobalValues.RollEntity = new SysRollInfo();
            Home();
            Login();
        }

        /// <summary>
        /// 把主内容区导航回首页看板，并刷新导航日志。
        /// </summary>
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


        /// <summary>
        /// 延时弹出登录对话框；登录成功后显示"用户名-角色名"，并按该角色权限重建菜单树。
        /// 延时是为了等首页地图先完成绘制，登录框不会盖住尚未渲染的界面。
        /// </summary>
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

        /// <summary>
        /// 按当前登录角色的权限字段(SysRollInfo 中的 xxxmanagement 布尔值)构建左侧菜单树。
        /// 无权限的模块不会加入菜单，也就无法通过菜单打开对应页面；同时同步一份到 hidelists 供搜索还原。
        /// </summary>
        private void CreateMenuBar()
        {
            Lists.Clear();
            hidelists.Clear();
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


            hidelists.AddRange(Lists);
        }

        /// <summary>
        /// 添加一个菜单节点：仅当当前角色拥有该模块权限时才加入菜单。
        /// </summary>
        /// <param name="icon">MaterialDesign 图标名</param>
        /// <param name="title">菜单显示文本，形如"模块-页面"</param>
        /// <param name="nameSpace">导航目标 View 名称（对应 App.RegisterTypes 中注册的视图）</param>
        /// <param name="isadd">当前角色是否拥有该模块权限</param>
        private void AddMenuBar(string icon,string title,string nameSpace,bool isadd)
        {
            if (isadd)
            {
                Lists.Add(new MenuBarClass() { Icon = icon, Title = title, NameSpace = nameSpace, IsEnable = isadd });
            }
        }


        /// <summary>
        /// 常驻后台任务：定时刷新标题栏时间，并让各自动门的模型对象重新初始化（同步门的实时状态）。
        /// </summary>
        private void LoadRunningTime()
        {
            while (GlobalValues.isClosing)
            {
                try
                {
                    Task.Delay(PineMath.MaxTime).Wait();
                    RunningTime = StringProcess.NowTime3;
                    foreach (var AutomaticDoorModel in AutomaticDoorModel.AutomaticDoorModels)
                    {
                        AutomaticDoorModel.InitObj();
                    }
                }
                catch (Exception ex)
                {
                }
            }
        }
    }
}
