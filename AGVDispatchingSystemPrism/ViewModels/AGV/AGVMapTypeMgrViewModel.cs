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
using System.Windows;

namespace AGVDispatchingSystemPrism.ViewModels
{
    /// <summary>
    /// 地图类型管理页面（对应 agvmaptypeinfo 表）。
    /// 维护地图类型编号与备注，用于区分不同楼层/区域的地图版本，供站点与车辆绑定地图类型。
    /// 打开页面即刷新列表并重建全局下拉源；支持按地图类型编号搜索、单元格编辑、新增/复制/删除。
    /// 左上角图标按钮：刷新(BtnOne)、复制(BtnTwo)、新增(BtnThree)、删除(BtnFour)；搜索框走 BtnEleven。
    /// </summary>
    public class AGVMapTypeMgrViewModel : BaseViewModel<AgvMapTypeInfo>
    {
        /// <summary>
        /// 构造函数：基类绑定命令后立即调用 BtnOne 加载全部地图类型。
        /// </summary>
        public AGVMapTypeMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }

        /// <summary>
        /// 刷新按钮(BtnOne)：重新查询 agvmaptypeinfo 填充列表，并重建 GlobalValues.MapTypeList 下拉数据源（"类型编号-备注"）。
        /// </summary>
        public override void BtnOne()
        {
            lock ("BtnOne")
            {
                try
                {
                    Lists.Clear();
                    GlobalValues.MapTypeList.Clear();
                    var ls = GlobalValues.GetData().Query<AgvMapTypeInfo>();
                    // 下拉源与列表使用同一份数据，保持界面选择项同步
                    foreach (var item in ls)
                    {
                        GlobalValues.MapTypeList.Add(new Val_Des() {ID=item.id,Val=item.maptype,Description=item.remark });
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
        /// 搜索框(BtnEleven)：按输入的地图类型编号精确查询；输入非数字时回退调用 BtnOne 全量刷新。
        /// </summary>
        public override void BtnEleven(object obj)
        {
            lock ("BtnEleven")
            {
                string value = $"{obj}";
                try
                {
                    if (int.TryParse(value, out int result))
                    {
                        Lists.Clear();
                        var querylists = GlobalValues.GetData().Query<AgvMapTypeInfo>(x => x.maptype == result);
                        Lists.AddRange(querylists);
                        GrowlModel.Success($"模糊查询-{value}成功！");
                    }
                    else
                    {
                        // 非数字无法作为地图类型编号，退回全量刷新
                        BtnOne();
                    }
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"模糊查询-{value}失败：{ex.Message}！");
                }
            }
        }

        /// <summary>
        /// 删除按钮(BtnFour)：删除当前选中的地图类型。
        /// 先校验删除权限与选中行，再弹 PopUpDialog 二次确认，确认后删除并刷新列表。
        /// </summary>
        public override void BtnFour()
        {

            lock ("BtnFour")
            {
                try
                {
                    // 1. 删除验证
                    if (!GlobalValues.RollEntity.datadeletemanagement) { GrowlModel.Warning("当前用户没有删除数据权限！"); return; }
                    if (List == null) { GrowlModel.Warning("请先选择删除的数据再点击删除按钮！"); return; }

                    // 2. 构造弹窗参数
                    var dialogParams = new DialogParameters
                    {
                        { "PromptText", "删除后将无法恢复，请确认是否删除？" },
                        { "Title", "消息提示" }
                    };

                    // 3. 调用提示弹窗
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        dialogService.ShowDialog("PopUpDialog", dialogParams, result =>
                        {
                            if (result.Result == ButtonResult.OK)
                            {
                                AgvMapTypeInfo taskMaterialInfo = base.List as AgvMapTypeInfo;
                                bool b = GlobalValues.GetData().Delete<AgvMapTypeInfo>(taskMaterialInfo);
                                if (b) GrowlModel.Success($"删除数据成功！");
                                else GrowlModel.Error($"删除数据失败！");
                                BtnOne();
                            }
                        });
                    });
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"删除数据报错：{ex.Message}!");
                }
            }
        }

    }
}
