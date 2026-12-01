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
    /// 充电站管理页面（对应 agvchargeinfo 表）。
    /// 维护充电桩设备编号、所在站点、充电点位等参数，供 AGV 低电量时自动前往充电。
    /// 打开页面即刷新列表；支持按设备编号搜索、单元格编辑、新增/复制/删除。
    /// 左上角图标按钮：刷新(BtnOne)、复制(BtnTwo)、新增(BtnThree)、删除(BtnFour)；搜索框走 BtnEleven。
    /// </summary>
    public class AGVChargeMgrViewModel : BaseViewModel<AgvChargeInfo>
    {
        /// <summary>
        /// 构造函数：基类绑定命令后立即调用 BtnOne 加载全部充电站配置。
        /// </summary>
        public AGVChargeMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }

        /// <summary>
        /// 搜索框(BtnEleven)：按输入内容对充电站设备编号做"包含"匹配模糊查询（空格/非数字同样按字符串匹配）。
        /// </summary>
        public override void BtnEleven(object obj)
        {
            lock ("BtnEleven")
            {
                string value = $"{obj}";
                try
                {
                    Lists.Clear();
                    var querylists = GlobalValues.GetData().Query<AgvChargeInfo>(x => x.devid.Contains(value));
                    Lists.AddRange(querylists);
                    GrowlModel.Success($"模糊查询-{value}成功！");
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"模糊查询-{value}失败：{ex.Message}！");
                }
            }
        }

        /// <summary>
        /// 删除按钮(BtnFour)：删除当前选中的充电站。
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
                                AgvChargeInfo taskMaterialInfo = base.List as AgvChargeInfo;
                                bool b = GlobalValues.GetData().Delete<AgvChargeInfo>(taskMaterialInfo);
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
