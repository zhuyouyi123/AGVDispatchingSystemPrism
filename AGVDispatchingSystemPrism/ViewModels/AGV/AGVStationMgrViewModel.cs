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
    /// 站点管理页面（对应 agvstationinfo 表）。
    /// 维护站点编号、坐标 x/y、前置/后置站点、所属排队组 groups(grps)、站点动作串 actions、是否到位 isplace 等地图站点信息。
    /// 打开页面即刷新列表；支持按站点编号搜索、单元格编辑、复制/删除。
    /// 左上角按钮：刷新(BtnOne)、复制(BtnTwo)、"更新组数据"(BtnThree，把站点分组同步到排队表 AgvQueueInfo)、"删除"(BtnFour，清空排队表)；搜索框走 BtnEleven。
    /// </summary>
    public class AGVStationMgrViewModel : BaseViewModel<AgvStationInfo>
    {
        /// <summary>
        /// 构造函数：基类绑定命令后立即调用 BtnOne 加载全部站点。
        /// </summary>
        public AGVStationMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }

        /// <summary>
        /// "更新组数据"按钮(BtnThree)：把各站点配置的排队组 grps 汇总去重，
        /// 按组号重建/更新 AgvQueueInfo 中该组的站点串 stations（组内站点按编号拼接），
        /// 使排队表与站点配置保持一致。需要修改数据权限。
        /// </summary>
        public override void BtnThree()
        {
            lock ("BtnThree")
            {
                try
                {
                    if (!GlobalValues.RollEntity.dataupdatemanagement) { GrowlModel.Warning("当前用户没有修改数据权限！"); return; }
                    // 1. 收集全部站点涉及的所有排队组号并去重排序，保证处理顺序稳定
                    List<int> lists = new List<int>();
                    foreach (var station in Lists)
                    {
                        foreach (int number in station.grps)
                        {
                            if (!lists.Contains(number)) lists.Add(number);
                        }
                    }
                    lists.Sort();
                    // 2. 逐组把组内所有站点拼接成字符串，写入/更新排队表
                    foreach (int list in lists)
                    {
                        var stations = Lists.Where(x => x.grps.Contains(list));
                        string s = null;
                        foreach (var station in stations)
                        {
                            s += $"{station.station}{StringProcess.Delimiter}";
                        }
                        AgvQueueInfo queueModel_EF = GlobalValues.GetData().FirstOrDefault<AgvQueueInfo>(x => x.groupid == list);
                        if (queueModel_EF == null)
                        {
                            // 排队表没有该组则新建一条
                            queueModel_EF = new AgvQueueInfo() { groupid = list, stations = s };
                            GlobalValues.GetData().Insert<AgvQueueInfo>(queueModel_EF);
                        }
                        else
                        {
                            // 已存在则覆盖其站点串
                            queueModel_EF.stations = s;
                            GlobalValues.GetData().Update<AgvQueueInfo>(queueModel_EF);
                        }
                    }
                    BtnOne();
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"新增数据报错：{ex.Message}!");
                }
            }
        }

        /// <summary>
        /// 搜索框(BtnEleven)：按站点编号精确查询；输入非数字时回退调用 BtnOne 全量刷新。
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
                        var querylists = GlobalValues.GetData().Query<AgvStationInfo>(x => x.station == result);
                        Lists.AddRange(querylists);
                        GrowlModel.Success($"模糊查询-{value}成功！");
                    }
                    else
                    {
                        // 站点编号为整数，非数字输入无法匹配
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
        /// "删除"按钮(BtnFour)：清空排队表 AgvQueueInfo 的全部记录（注意：并非删除站点表，界面上按"删除全部站点"提示）。
        /// 先校验删除权限，再弹 PopUpDialog 二次确认，确认后整表删除并刷新列表。
        /// </summary>
        public override void BtnFour()
        {
            lock ("BtnFour")
            {
                try
                {
                    // 1. 删除验证
                    if (!GlobalValues.RollEntity.datadeletemanagement) { GrowlModel.Warning("当前用户没有删除全部数据权限！"); return; }
                    //if (List == null) { GrowlModel.Warning("请先选择删除的数据再点击删除按钮！"); return; }

                    // 2. 构造弹窗参数
                    var dialogParams = new DialogParameters
                    {
                        { "PromptText", "删除全部站点后将无法恢复，请确认是否删除？" },
                        { "Title", "消息提示" }
                    };

                    // 3. 调用提示弹窗
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        dialogService.ShowDialog("PopUpDialog", dialogParams, result =>
                        {
                            if (result.Result == ButtonResult.OK)
                            {
                                // 清空排队表（无条件的 Delete<T>() 即删除该类型全部数据）
                                bool b = GlobalValues.GetData().Delete<AgvQueueInfo>();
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