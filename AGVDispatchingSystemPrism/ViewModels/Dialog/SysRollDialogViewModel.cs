using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using ImTools;
using Prism.Mvvm;
using Prism.Regions;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace AGVDispatchingSystemPrism.ViewModels
{
    public class SysRollDialogViewModel : BaseDialogModel
    {

        private bool isupdate { get; set; }
        private SysRollInfo sysRollInfo;

        public SysRollInfo SysRollInfo
        {
            get { return sysRollInfo; }
            set { sysRollInfo = value; RaisePropertyChanged(); }
        }
        /// <summary>
        /// 用户登录验证
        /// </summary>
        public override void btn2()
        {
            try
            {
                bool b = false;
                if (!GlobalValues.RollEntity.dataupdatemanagement) { GrowlModel.Warning("当前用户没有修改数据权限！"); return; }
                if (string.IsNullOrEmpty(SysRollInfo.rollname))
                {
                    GrowlModel.Info($"请输入角色名称!");
                    return;
                }
                if (isupdate) 
                {
                    b = GlobalValues.GetData().UpdateLog<SysRollInfo>(SysRollInfo);
                }
                else
                {
                    b = GlobalValues.GetData().Insert<SysRollInfo>(SysRollInfo);
                }
                if(b) 
                { 
                    base.btn2 ();
                }
            }
            catch(Exception ex)
            {
                GrowlModel.Error($"出现错误：{ex.Message}!");
            }
        }
        public override void btn3()
        {
            SysRollInfo.sysaddressmanagement = true;
            SysRollInfo.sysconfmanagement = true;
            SysRollInfo.sysmaterialmanagement = true;
            SysRollInfo.sysrollmanagement = true;
            SysRollInfo.sysusermanagement = true;
           


            SysRollInfo.histaskmanagement = true;
            SysRollInfo.taskactiondetailmanagement = true;
            SysRollInfo.taskmanagement = true;
            SysRollInfo.tasklogmanagement = true;
            SysRollInfo.taskmaterialmanagement = true;
            SysRollInfo.tasktypemanagement = true;

            SysRollInfo.agvalarmmanagement = true;
            SysRollInfo.agvalarmrecordmanagement = true;
            SysRollInfo.agvareatypemanagement = true;
            SysRollInfo.agvautomaticdoormanagement = true;
            SysRollInfo.agvchargemanagement = true;
            SysRollInfo.agvmanagement = true;
            SysRollInfo.agvlocationmanagement = true;
            SysRollInfo.agvmapmanagement = true;
            SysRollInfo.agvmapresourcemanagement = true;
            SysRollInfo.agvqueuemanagement = true;
            SysRollInfo.agvrestmanagement = true;
            SysRollInfo.agvstationmanagement = true;
            SysRollInfo.agvstationnetmanagement = true;
            SysRollInfo.hardwareplcmanagement = true;
            SysRollInfo.hardwarepointmanagement = true;

            SysRollInfo.loginmanagement = true;
            SysRollInfo.closemanagement = true;
            SysRollInfo.pdaloginmanagement = true;
            SysRollInfo.dataaddmanagement = true;
            SysRollInfo.dataupdatemanagement = true;
            SysRollInfo.datadeletemanagement = true;
            SysRollInfo.devidstatusmanagement = true;
            SysRollInfo.isenable = true;
            GrowlModel.Success($"全部启用成功!");
        }
        public override void OnDialogOpened(IDialogParameters parameters)
        {
            string key = "Title";
            isupdate = parameters.ContainsKey(key);
            SysRollInfo = isupdate ? parameters.GetValue<SysRollInfo>(key) : SysRollInfo = new SysRollInfo();
        }

    }
}
