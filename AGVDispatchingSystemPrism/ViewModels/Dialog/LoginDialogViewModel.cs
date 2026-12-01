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
    /// 登录弹窗：系统启动后第一个弹窗，校验用户名/密码并把通过验证的用户与权限写入 GlobalValues。
    /// 密码以"用户名+密码"经 MD5 加盐后与 SysUserInfo.password 比对；另保留内置默认账号可离线登录为超级管理员。
    /// 登录成功后权限对象 GlobalValues.RollEntity 决定各页面增/删/改按钮是否可用，用户对象 GlobalValues.UserInfo 用于显示与日志。
    /// </summary>
    public class LoginDialogViewModel : BaseDialogModel
    {
        private string errorMessage;

        /// <summary>
        /// 登录失败时的错误提示文本（绑定到弹窗提示区）。
        /// </summary>
        public string ErrorMessage
        {
            get { return errorMessage; }
            set { errorMessage = value; RaisePropertyChanged(); }
        }

        /// <summary>
        /// 输入的用户名（绑定输入框）。
        /// </summary>
        public string UserName { get; set; }
        /// <summary>
        /// 输入的密码（绑定密码框，明文，校验时再进行 MD5 处理）。
        /// </summary>
        public string PassWord { get; set; }

        /// <summary>
        /// 弹窗"登录"按钮(Btn2)：先走 IsLogin 校验，校验通过才调用基类 btn2 返回 OK 关闭弹窗；失败则停留在弹窗显示错误。
        /// </summary>
        public override void btn2()
        {
            if (IsLogin())
            {
                base.btn2();
            }
        }

        /// <summary>
        /// 登录校验：校验输入非空 → 用"用户名+密码"计算 MD5 后查 SysUserInfo 比对 →
        /// 命中则校验其角色 loginmanagement 与 isenable（未启用/无权限拒绝登录），并更新最近登录时间；
        /// 未命中时尝试内置默认账号（StringProcess.DefaultUser/DefaultPassword），成功则临时构造超级管理员权限。
        /// </summary>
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
                // 密码加密方式：以用户名作为盐，对明文密码取 MD5，与库中已存密文比对
                string md5password = StringProcess.GetMD5String(UserName, PassWord);
                SysUserInfo sysuserinfo = GlobalValues.GetData().FirstOrDefault<SysUserInfo>(x => x.username == UserName && x.password == md5password);
                if (sysuserinfo == null)
                {
                    // 数据库中不存在该账号：仅当输入的是内置默认账号时，临时构造超级管理员身份放行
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
                    // 账号存在：继续校验所属角色是否允许登录且已启用，否则拒绝
                    var sysrollinfo = GlobalValues.GetData().Find<SysRollInfo>(sysuserinfo.sysrollinfoid);
                    if (sysrollinfo == null || !sysrollinfo.loginmanagement || !sysrollinfo.isenable)
                    {
                        ErrorMessage = "登录失败！没有分配权限，无法登录!用户权限没有启用！";
                    }
                    else
                    {
                        // 记录最近登录时间，并写入全局用户/权限对象供其他页面使用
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
