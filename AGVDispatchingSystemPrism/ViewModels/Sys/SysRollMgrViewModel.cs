using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using Prism.Regions;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.ViewModels
{
    /// <summary>
    /// 角色权限管理 ViewModel（对应 SysRollMgrView，"Sys-权限管理"菜单）。
    /// 管理 SysRollInfo 角色表；每个角色以一组布尔字段表示权限（dataaddmanagement/dataupdatemanagement/
    /// datadeletemanagement 以及各功能模块的 xxxmanagement），登录后由 MainViewModel 据此生成可访问的菜单。
    /// 新增/修改都通过 SysRollDialog 弹窗完成，弹窗关闭后统一刷新列表。
    /// </summary>
    public class SysRollMgrViewModel : BaseViewModel<SysRollInfo>
    {
        /// <summary>
        /// 构造函数：注入服务后立即加载角色列表。
        /// </summary>
        public SysRollMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }

        /// <summary>
        /// 按钮一：刷新。重新加载角色列表，并同步重建 GlobalValues.SysRollList 下拉缓存（供用户管理页选择角色）。
        /// </summary>
        public override void BtnOne()
        {
            lock ("BtnOne")
            {
                try
                {
                    Lists.Clear();
                    //角色下拉缓存也要一起重建，否则新建角色后用户管理里选不到
                    GlobalValues.SysRollList.Clear();
                    var ls = GlobalValues.GetData().Query<SysRollInfo>();
                    foreach (var item in ls)
                    {
                        GlobalValues.SysRollList.Add(new Val_Des() { ID = item.id, Val = item.id, Description = item.rollname });
                    }
                    Lists.AddRange(ls);
                    GrowlModel.Success($"刷新数据成功！");
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"刷新数据报错：{ex.Message}！");
                }
            }
        }

        /// <summary>
        /// 按钮二：修改选中角色。把角色实体作为标题参数传给 SysRollDialog，弹窗内勾选权限后保存，关闭即刷新。
        /// </summary>
        public override void BtnTwo()
        {
            lock ("BtnTwo")
            {
                try
                {
                    if (List == null) { GrowlModel.Info("请先选择修改的数据再点击修改按钮！"); return; }
                    DialogParameters keys = new DialogParameters();
                    //参数名"Title"实际承载的是待修改的角色实体，弹窗据此判断是新增还是修改
                    keys.Add("Title", List);
                    dialogService.ShowDialog("SysRollDialog", keys, callback =>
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
        /// 按钮三：新增角色。直接打开空的 SysRollDialog，保存后刷新列表。
        /// </summary>
        public override void BtnThree()
        {
            lock ("BtnThree")
            {
                try
                {
                    dialogService.ShowDialog("SysRollDialog", callback =>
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
