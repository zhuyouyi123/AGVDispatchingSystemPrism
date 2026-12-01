using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using Prism.Regions;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.ViewModels
{
    /// <summary>
    /// 用户管理 ViewModel（对应 SysUserMgrView，"Sys-用户管理"菜单）。
    /// 管理 SysUserInfo 登录账号，账号关联到某个角色(SysRollInfo)以继承其权限。
    /// 新增/修改都通过 SysUserDialog 弹窗完成，关闭后统一刷新列表（列表刷新由基类 BtnOne 完成）。
    /// </summary>
    public class SysUserMgrViewModel : BaseViewModel<SysUserInfo>
    {
        /// <summary>
        /// 构造函数：注入服务后立即加载用户列表。
        /// </summary>
        public SysUserMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }


        /// <summary>
        /// 按钮二：修改选中用户。把用户实体作为标题参数传给 SysUserDialog，保存后刷新列表。
        /// </summary>
        public override void BtnTwo()
        {
            lock ("BtnTwo")
            {
                try
                {
                    if (List == null) { GrowlModel.Info("请先选择修改的数据再点击修改按钮！"); return; }
                    DialogParameters keys = new DialogParameters();
                    //参数名"Title"实际承载的是待修改的用户实体，弹窗据此判断是新增还是修改
                    keys.Add("Title", List);
                    dialogService.ShowDialog("SysUserDialog", keys, callback =>
                    {
                        BtnOne();
                    });
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"修改数据报错：{ex.Message}!");
                }
            }
        }

        /// <summary>
        /// 按钮三：新增用户。直接打开空的 SysUserDialog，保存后刷新列表。
        /// </summary>
        public override void BtnThree()
        {
            lock ("BtnThree")
            {
                try
                {
                    dialogService.ShowDialog("SysUserDialog", callback =>
                    {
                        BtnOne();
                    });
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"新增数据报错：{ex.Message}!");
                }
            }
        }
    }
}
