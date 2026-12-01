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
    /// 用户账号编辑弹窗（对应 sysuserinfo 表）：在用户列表中新增或双击编辑用户时打开。
    /// 填写用户名、密码、所属角色(sysrollinfoid) 后保存；保存时对密码做 MD5 加密再入库。
    /// </summary>
    public class SysUserDialogViewModel : BaseDialogModel
    {

        /// <summary>
        /// 是否为编辑模式：打开弹窗时若带入了 SysUserInfo 则为编辑，否则为新增。
        /// </summary>
        private bool isupdate { get; set; }
        private SysUserInfo sysUserInfo;

        /// <summary>
        /// 当前编辑/新增的用户实体（与弹窗输入框双向绑定）。
        /// </summary>
        public SysUserInfo SysUserInfo
        {
            get { return sysUserInfo; }
            set { sysUserInfo = value; RaisePropertyChanged(); }
        }

        /// <summary>
        /// 弹窗"确认"按钮(Btn2)：校验修改权限与必填项（用户名、密码、所属角色），
        /// 对密码做 MD5 加密后按 isupdate 更新或新增用户，成功则关闭弹窗。
        /// </summary>
        public override void btn2()
        {
            try
            {
                bool b = false;
                if (!GlobalValues.RollEntity.dataupdatemanagement) { GrowlModel.Warning("当前用户没有修改数据权限！"); return; }
                // 用户名、密码、角色必须都填写，否则不提交
                if (string.IsNullOrEmpty(SysUserInfo.username)|| string.IsNullOrEmpty(SysUserInfo.password)|| SysUserInfo.sysrollinfoid==0)
                {
                    GrowlModel.Info($"请填写完整用户信息!");
                    return;
                }
                // 与登录校验一致：以用户名作盐对密码取 MD5 后存库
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

        /// <summary>
        /// 弹窗打开时：参数带 "Title" 视为编辑（取传入用户），否则为新增（构造空白用户）；
        /// 以此决定 btn2 里走更新还是新增。
        /// </summary>
        public override void OnDialogOpened(IDialogParameters parameters)
        {
            string key = "Title";
            isupdate = parameters.ContainsKey(key);
            SysUserInfo = isupdate ? parameters.GetValue<SysUserInfo>(key) : SysUserInfo = new SysUserInfo();
        }

    }
}
