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
    public class SysUserDialogViewModel : BaseDialogModel
    {

        private bool isupdate { get; set; }
        private SysUserInfo sysUserInfo;

        public SysUserInfo SysUserInfo
        {
            get { return sysUserInfo; }
            set { sysUserInfo = value; RaisePropertyChanged(); }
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
                if (string.IsNullOrEmpty(SysUserInfo.username)|| string.IsNullOrEmpty(SysUserInfo.password)|| SysUserInfo.sysrollinfoid==0)
                {
                    GrowlModel.Info($"请填写完整用户信息!");
                    return;
                }
                sysUserInfo.password = StringProcess.GetMD5String(sysUserInfo.username, sysUserInfo.password);
                if (isupdate) 
                {
                    b = GlobalValues.GetData().UpdateLog<SysUserInfo>(SysUserInfo);
                }
                else
                {
                    b = GlobalValues.GetData().Insert<SysUserInfo>(SysUserInfo);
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

        public override void OnDialogOpened(IDialogParameters parameters)
        {
            string key = "Title";
            isupdate = parameters.ContainsKey(key);
            SysUserInfo = isupdate ? parameters.GetValue<SysUserInfo>(key) : SysUserInfo = new SysUserInfo();
        }

    }
}
