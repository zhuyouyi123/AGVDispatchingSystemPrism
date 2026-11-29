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
    /// App.xaml 的交互逻辑
    /// </summary>
    public partial class App : PrismApplication
    {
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
        protected override Window CreateShell()
        {
            return Container.Resolve<MainView>();
        }
      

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


            containerRegistry.RegisterDialog<AGVLocationDialog>();
            containerRegistry.RegisterDialog<TaskDialog>();
            containerRegistry.RegisterDialog<TaskTypeDialog>();
            containerRegistry.RegisterDialog<EncryptionDialog>();
            containerRegistry.RegisterDialog<LoginDialog>();
            containerRegistry.RegisterDialog<HardwarePointDialog>();
            containerRegistry.RegisterDialog<SysRollDialog>();
            containerRegistry.RegisterDialog<SysUserDialog>();
            containerRegistry.RegisterDialog<AGVLogDialog>();
            containerRegistry.RegisterDialogWindow<DialogWindow>();
        }
    }
}
