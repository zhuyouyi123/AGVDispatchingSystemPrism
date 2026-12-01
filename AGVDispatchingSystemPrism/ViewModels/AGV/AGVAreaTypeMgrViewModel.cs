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
    /// 区域类型管理页面（对应 agvareatypeinfo 表）。
    /// 维护 AGV 可行驶区域/区域的类型编号与备注，供地图与站点配置引用。
    /// 打开页面即刷新列表；支持按类型编号搜索、编辑单元格、新增/复制/删除。
    /// 左上角图标按钮：刷新(BtnOne)、复制(BtnTwo)、新增(BtnThree)、删除(BtnFour)；搜索框走 BtnEleven。
    /// </summary>
    internal class AGVAreaTypeMgrViewModel : BaseViewModel<AgvAreaTypeInfo>
    {
        /// <summary>
        /// 构造函数：基类负责绑定各按钮命令，这里在页面首次创建时立即调用 BtnOne 加载全部区域类型。
        /// </summary>
        public AGVAreaTypeMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }
        /// <summary>
        /// 刷新按钮(BtnOne)：重新从 agvareatypeinfo 查询全部区域类型并填充列表，
        /// 同时重建 GlobalValues.AreaTypeList 下拉数据源（首项为空 Val_Des 表示"未选择"）。
        /// 用 lock 防止用户连续点击时并发读写列表。
        /// </summary>
        public override void BtnOne()
        {
            lock ("BtnOne")
            {
                try
                {
                    // 先清空界面列表与全局下拉源，避免刷新后出现重复项
                    Lists.Clear();
                    GlobalValues.AreaTypeList.Clear();
                    var ls = GlobalValues.GetData().Query<AgvAreaTypeInfo>();
                    // 下拉源首项为空选项，后面逐个追加"类型编号-备注"
                    GlobalValues.AreaTypeList.Add(new Val_Des());
                    foreach (var item in ls)
                    {
                        GlobalValues.AreaTypeList.Add(new Val_Des() { ID = item.id, Val = item.areatype, Description = item.remark });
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
        /// 搜索框(BtnEleven)：按输入的区域类型编号精确筛选列表；
        /// 输入不是合法整数时退化为调用 BtnOne 刷新全部数据（提示为"模糊查询"仅沿用旧文案）。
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
                        var querylists = GlobalValues.GetData().Query<AgvAreaTypeInfo>(x => x.areatype == result);
                        Lists.AddRange(querylists);
                        GrowlModel.Success($"模糊查询-{value}成功！");
                    }
                    else
                    {
                        // 非数字输入无法作为类型编号匹配，直接回退为全量刷新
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
        /// 删除按钮(BtnFour)：删除列表中当前选中的区域类型。
        /// 先校验删除权限与是否选中行，再弹出 PopUpDialog 二次确认，确认后从数据库删除并刷新列表。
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
                                AgvAreaTypeInfo taskMaterialInfo = base.List as AgvAreaTypeInfo;
                                bool b = GlobalValues.GetData().Delete<AgvAreaTypeInfo>(taskMaterialInfo);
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
