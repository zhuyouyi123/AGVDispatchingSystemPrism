using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using Prism.Regions;
using Prism.Services.Dialogs;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.ViewModels
{
    public class AGVQueueMgrViewModel : BaseViewModel<AgvQueueInfo>
    {
        public AGVQueueMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
           
        }

        public override void BtnOne()
        {
            lock ("BtnOne")
            {
                try
                {
                    Lists.Clear();
                    var querylists=GlobalValues.GetQueueModel().AgvQueueInfos();
                    Lists.AddRange(querylists);
                    GrowlModel.Success($"刷新数据成功！");
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"刷新数据失败：{ex.Message}!");
                }
            }
        }
        public override void BtnThree()
        {
            lock ("BtnThree")
            {
                try
                {
                    GlobalValues.GetQueueModel().Save2Db();
                    GrowlModel.Success($"保存队列成功！");
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"保存队列报错：{ex.Message}!");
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
                        var querylists = GlobalValues.GetQueueModel().AgvQueueInfos().Where(x => x.groupid == result);
                        Lists.AddRange(querylists);
                        GrowlModel.Success($"模糊查询-{value}成功！");
                    }
                    else
                    {
                        GrowlModel.Warning($"模糊查询-{value}失败：转换值出现错误！");
                    }
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"模糊查询-{value}失败：{ex.Message}！");
                }
            }
        }
        public override void BtnTwelve(object obj)
        {
            lock ("BtnTwelve")
            {
                string value = $"{obj}";
                try
                {
                    if (int.TryParse(value, out int result))
                    {
                        GlobalValues.GetQueueModel().QueryPositionFive(result);
                        BtnOne();
                    }
                    else
                    {
                        GrowlModel.Warning($"清空编号-{value}失败：转换值出现错误！");
                    }
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"清空编号-{value}失败：{ex.Message}！");
                }
            }
        }

        public override void BtnThirteen(object obj)
        {
            string value = $"{obj}";
            try
            {
                if (int.TryParse(value, out int result))
                {
                    var agvQueueInfo = Lists.FirstOrDefault();
                    if (agvQueueInfo != null)
                    {
                        GlobalValues.GetQueueModel().QueryPositionFive(agvQueueInfo.groupid, result, false);
                        BtnOne();
                    }
                    else
                    {
                        GrowlModel.Warning($"清空搜索组内的编号-{value}失败：当前查询数据为空！");
                    }
                }
                else
                {
                    GrowlModel.Warning($"清空搜索组内的编号-{value}失败：转换值出现错误！");
                }
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"清空搜索组内的编号-{value}失败：{ex.Message}！");
            }
        }
        public override void BtnFour()
        {
            lock ("BtnFour")
            {
                try
                {
                    GlobalValues.GetQueueModel().ClearAllQueue();
                    BtnOne();
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"清空数据报错：{ex.Message}!");
                }
            }
        }
    }
}
