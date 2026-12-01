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
    /// <summary>
    /// 角色权限编辑弹窗（对应 sysrollinfo 表）：在角色列表中新增或双击编辑角色时打开。
    /// 可设置角色名称与各功能模块的启用权限（系统/任务/AGV/硬件/登录/数据增删改等），
    /// 还可通过 Btn3"全部启用"一键勾选所有权限；确认后写库并关闭弹窗。
    /// </summary>
    public class SysRollDialogViewModel : BaseDialogModel
    {

        /// <summary>
        /// 是否为编辑模式：打开弹窗时若带入了 SysRollInfo 则为编辑，否则为新增。
        /// </summary>
        private bool isupdate { get; set; }
        private SysRollInfo sysRollInfo;

        /// <summary>
        /// 当前编辑/新增的角色实体（各权限字段与界面开关双向绑定）。
        /// </summary>
        public SysRollInfo SysRollInfo
        {
            get { return sysRollInfo; }
            set { sysRollInfo = value; RaisePropertyChanged(); }
        }
        /// <summary>
        /// 弹窗"确认"按钮(Btn2)：校验修改权限与角色名非空后，按 isupdate 决定更新还是新增角色，成功则关闭弹窗。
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
        /// <summary>
        /// 弹窗"全部启用"按钮(Btn3)：把该角色所有模块权限、数据增/删/改权限与启用标记一次性置为 true（仅改内存，需再点确认保存）。
        /// </summary>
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
        /// <summary>
        /// 弹窗打开时：参数带 "Title" 视为编辑（取传入角色），否则为新增（构造空白角色）；
        /// 以此决定 btn2 里走更新还是新增。
        /// </summary>
        public override void OnDialogOpened(IDialogParameters parameters)
        {
            string key = "Title";
            isupdate = parameters.ContainsKey(key);
            SysRollInfo = isupdate ? parameters.GetValue<SysRollInfo>(key) : SysRollInfo = new SysRollInfo();
        }

    }
}
