using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Views;
using Newtonsoft.Json;
using Prism.DryIoc;
using Prism.Ioc;
using Prism.Regions;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace AGVDispatchingSystemPrism
{
    /// <summary>
    /// 应用程序入口（App.xaml 的交互逻辑），继承 Prism 的 PrismApplication。
    /// 负责单实例校验、创建主窗口 Shell、以及向 Prism 容器注册所有可导航页面与对话框，
    /// 注册后 MainViewModel 才能用字符串（如 "TaskMgrView"）进行区域导航。
    /// </summary>
    public partial class App : PrismApplication
    {
        /// <summary>
        /// 启动前先检查是否已有同类进程在运行，防止重复打开导致两套调度逻辑同时写库/抢 PLC。
        /// </summary>
        protected override void OnStartup(StartupEventArgs e)
        {
            if (AppInstance())
            {
                MessageBox.Show("警告:程序正在运行中! 请不要重复打开程序!");
                Environment.Exit(0);
            }
            else
            {
                base.OnStartup(e);
            }
        }

        /// <summary>
        /// 判断是否存在同名进程（含自身）。返回 true 表示已有一个实例在运行。
        /// </summary>
        bool AppInstance()
        {
            Process[] MyProcesses = Process.GetProcesses();
            int i = 0;
            string processName = Process.GetCurrentProcess().ProcessName;
            foreach (Process MyProcess in MyProcesses)
            {
                if (MyProcess.ProcessName == processName)
                {
                    i++;
                }
            }
            return (i > 1) ? true : false;
        }
        /// <summary>
        /// 创建程序主窗口（Shell）：由容器解析 MainView，其 DataContext 会自动绑定 MainViewModel。
        /// </summary>
        protected override Window CreateShell()
        {
            return Container.Resolve<MainView>();
        }
      

        /// <summary>
        /// 注册所有页面与对话框：
        /// RegisterForNavigation 注册的 View 才能被区域导航（名称即类名）；
        /// RegisterDialog 注册的对话框才能通过 dialogService.ShowDialog("名称") 弹出。
        /// </summary>
        protected override void RegisterTypes(IContainerRegistry containerRegistry)
        {
            containerRegistry.RegisterForNavigation<HomeView>();
            containerRegistry.RegisterForNavigation<TaskMgrView>();
           
           
            containerRegistry.RegisterForNavigation<TaskActionDetailMgrView>();
            containerRegistry.RegisterForNavigation<TaskHisMgrView>();
            containerRegistry.RegisterForNavigation<TaskLogMgrView>();
            containerRegistry.RegisterForNavigation<TaskMaterialMgrView>();
            containerRegistry.RegisterForNavigation<TaskTypeMgrView>();


            containerRegistry.RegisterForNavigation<AGVAreaTypeMgrView>();
            containerRegistry.RegisterForNavigation<AGVAutomaticDoorMgrView>();
            containerRegistry.RegisterForNavigation<AGVChargeMgrView>();
            containerRegistry.RegisterForNavigation<AGVLocationMgrView>();
            containerRegistry.RegisterForNavigation<AGVMapImportView>();
            containerRegistry.RegisterForNavigation<AGVMapTypeMgrView>();
            containerRegistry.RegisterForNavigation<AGVMgrView>();
            containerRegistry.RegisterForNavigation<AGVQueueMgrView>();
            containerRegistry.RegisterForNavigation<AGVRestMgrView>();
            containerRegistry.RegisterForNavigation<AGVStationMgrView>();
            containerRegistry.RegisterForNavigation<AGVStationNetMgrView>();
            containerRegistry.RegisterForNavigation<AGVCacheMgrView>();
            containerRegistry.RegisterForNavigation<AGVDoorMgrView>();


            containerRegistry.RegisterForNavigation<SysAddressMgrView>();
            containerRegistry.RegisterForNavigation<SysConfigurationView>();
            containerRegistry.RegisterForNavigation<SysMaterialMgrView>();
            containerRegistry.RegisterForNavigation<SysRollMgrView>();
            containerRegistry.RegisterForNavigation<SysUserMgrView>();
           

            ////PLC管理20240202
            containerRegistry.RegisterForNavigation<HardwarePLCInfoView>();
            containerRegistry.RegisterForNavigation<HardwarePointInfoView>();
            containerRegistry.RegisterForNavigation<HardwarePointStatusView>();
            containerRegistry.RegisterForNavigation<AgvAlarmMgrView>();
            containerRegistry.RegisterForNavigation<AgvAlarmRecordMgrView>();

            //报警 20240830
            containerRegistry.RegisterForNavigation<AgvAlarmMgrView>();
            containerRegistry.RegisterForNavigation<AgvAlarmRecordMgrView>();


            containerRegistry.RegisterDialog<LoginDialog>();
            containerRegistry.RegisterDialog<HardwarePointDialog>();
            containerRegistry.RegisterDialog<SysRollDialog>();
            containerRegistry.RegisterDialog<SysUserDialog>();
            containerRegistry.RegisterDialog<AGVLogDialog>();
            containerRegistry.RegisterDialogWindow<DialogWindow>();
        }
    }
}
