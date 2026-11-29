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
    public class LoginDialogViewModel : BaseDialogModel
    {
        private string errorMessage;

        public string ErrorMessage
        {
            get { return errorMessage; }
            set { errorMessage = value; RaisePropertyChanged(); }
        }

        public string UserName { get; set; }
        public string PassWord { get; set; }

        /// <summary>
        /// 用户登录验证
        /// </summary>
        public override void btn2()
        {
            if (IsLogin())
            {
                base.btn2();
            }
        }

        private bool IsLogin()
        {
            bool b = false;
            if (string.IsNullOrEmpty(UserName))
            {
                ErrorMessage = "请输入用户名!";
                return b;
            }
            if (string.IsNullOrEmpty(PassWord))
            {
                ErrorMessage = "请输入密码!";
                return b;
            }
            try
            {
                string md5password = StringProcess.GetMD5String(UserName, PassWord);
                SysUserInfo sysuserinfo = GlobalValues.GetData().FirstOrDefault<SysUserInfo>(x => x.username == UserName && x.password == md5password);
                if (sysuserinfo == null)
                {
                    if (UserName == StringProcess.DefaultUser && PassWord == StringProcess.DefaultPassword)
                    {
                        sysuserinfo = new SysUserInfo()
                        {
                            username = StringProcess.DefaultUser,
                            password = StringProcess.DefaultPassword,
                        };
                        SysRollInfo sysrollinfo = new SysRollInfo()
                        {
                            rollname = "超级管理员",
                            sysrollmanagement = true,
                            sysusermanagement = true,
                            dataaddmanagement = true,
                            datadeletemanagement = true,
                            dataupdatemanagement = true,
                        };
                        GlobalValues.UserInfo = sysuserinfo;
                        GlobalValues.RollEntity = sysrollinfo;
                        b =true;
                    }
                    else
                    {
                        ErrorMessage = "登录失败！用户名或密码错误或卡号无效!";
                    }
                }
                else
                {
                    var sysrollinfo = GlobalValues.GetData().Find<SysRollInfo>(sysuserinfo.sysrollinfoid);
                    if (sysrollinfo == null || !sysrollinfo.loginmanagement || !sysrollinfo.isenable)
                    {
                        ErrorMessage = "登录失败！没有分配权限，无法登录!用户权限没有启用！";
                    }
                    else
                    {
                        sysuserinfo.logintime = StringProcess.NowTime3;
                        GlobalValues.GetData().Update<SysUserInfo>(sysuserinfo);
                        GlobalValues.UserInfo = sysuserinfo;
                        GlobalValues.RollEntity = sysrollinfo;
                        b =true;
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = ex.Message;
            }
            return b;
        }
    }
}
