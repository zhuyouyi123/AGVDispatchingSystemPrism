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
    public class AGVStationMgrViewModel : BaseViewModel<AgvStationInfo>
    {
        public AGVStationMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }

        public override void BtnThree()
        {
            lock ("BtnThree")
            {
                try
                {
                    if (!GlobalValues.RollEntity.dataupdatemanagement) { GrowlModel.Warning("当前用户没有修改数据权限！"); return; }
                    List<int> lists = new List<int>();
                    foreach (var station in Lists)
                    {
                        foreach (int number in station.grps)
                        {
                            if (!lists.Contains(number)) lists.Add(number);
                        }
                    }
                    lists.Sort();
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
                            queueModel_EF = new AgvQueueInfo() { groupid = list, stations = s };
                            GlobalValues.GetData().Insert<AgvQueueInfo>(queueModel_EF);
                        }
                        else
                        {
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
        /// 任务删除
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