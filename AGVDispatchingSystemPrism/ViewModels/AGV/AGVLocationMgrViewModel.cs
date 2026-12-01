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
    /// 库位/缓存架管理页面（对应 agvlocationinfo 表）。
    /// 维护库位设备编号、所属站点、PLC 点位串 points 与点位数 pointscount 等参数，是缓存架监控与任务取放料的基础配置。
    /// 打开页面即刷新列表并重建库位下拉源；支持按设备编号搜索、单元格编辑、新增/复制/删除。
    /// 左上角图标按钮：刷新(BtnOne)、复制(BtnTwo)、新增(BtnThree)、删除(BtnFour)；搜索框走 BtnEleven。
    /// </summary>
    public class AGVLocationMgrViewModel : BaseViewModel<AgvLocationInfo>
    {
        /// <summary>
        /// 构造函数：基类绑定命令后立即调用 BtnOne 加载全部库位。
        /// </summary>
        public AGVLocationMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }

        /// <summary>
        /// 刷新按钮(BtnOne)：重新查询 agvlocationinfo 填充列表，
        /// 同时重建 GlobalValues.LocationDevids 下拉数据源（首项为空，后续为"库位ID-设备编号"）。
        /// </summary>
        public override void BtnOne()
        {
            try
            {
                Lists.Clear();
                GlobalValues.LocationDevids.Clear();
                var list = GlobalValues.GetData().Query<AgvLocationInfo>();
                // 下拉首项为空选项，表示未选择具体库位
                GlobalValues.LocationDevids.Add(new Val_Des());
                foreach (var l in list)
                {
                    GlobalValues.LocationDevids.Add(new Val_Des() { ID = l.id, Val = l.id, Description = l.devid });
                }
                Lists.AddRange(list);
                GrowlModel.Success($"刷新数据成功！");
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"刷新数据失败：{ex.Message}！");
            }
        }

        /// <summary>
        /// 搜索框(BtnEleven)：按库位设备编号做"包含"匹配模糊查询，结果直接回写列表。
        /// </summary>
        public override void BtnEleven(object obj)
        {
            string value = $"{obj}";
            try
            {
                Lists.Clear();
                var querylists = GlobalValues.GetData().Query<AgvLocationInfo>(x => x.devid.Contains(value));
                Lists.AddRange(querylists);
                GrowlModel.Success($"模糊查询-{value}成功！");
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"模糊查询-{value}失败：{ex.Message}！");
            }
        }

        /// <summary>
        /// 删除按钮(BtnFour)：删除当前选中的库位。
        /// 先校验删除权限与选中行，再弹 PopUpDialog 二次确认，确认后删除并刷新列表（同时重建下拉源）。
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
                                AgvLocationInfo taskMaterialInfo = base.List as AgvLocationInfo;
                                bool b = GlobalValues.GetData().Delete<AgvLocationInfo>(taskMaterialInfo);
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