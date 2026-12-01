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
    /// <summary>
    /// 排队管理页面（操作内存排队模型 QueueModel，并以 AgvQueueInfo 作为持久化副本）。
    /// 展示各排队组 groupid 内的 AGV 排位（No01/No02……），支持保存队列到数据库、按组号查询、
    /// 按设备编号把车从所有组释放、把车从当前查询的组中出队、以及清空全部排队。
    /// 页面为运维/调试入口，直接干预调度排队，需谨慎操作。
    /// 左上角按钮：刷新(BtnOne)、"保存队列"(BtnThree)、"清空所有-谨慎使用"(BtnFour)；
    /// 三个搜索框分别对应：按组号搜索(BtnEleven)、输入要删除的编号(BtnTwelve)、输入要删除搜索组内的编号(BtnThirteen)。
    /// </summary>
    public class AGVQueueMgrViewModel : BaseViewModel<AgvQueueInfo>
    {
        /// <summary>
        /// 构造函数：基类绑定命令后立即调用 BtnOne 从内存排队模型读取当前排队。
        /// </summary>
        public AGVQueueMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }

        /// <summary>
        /// 刷新按钮(BtnOne)：从内存排队模型 GetQueueModel().AgvQueueInfos() 读取各组当前排位并刷新列表（不读数据库）。
        /// </summary>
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
        /// <summary>
        /// "保存队列"按钮(BtnThree)：把内存中的排队结果（Save2Db）写回数据库 AgvQueueInfo，使重启后排队不丢失。
        /// </summary>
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
        /// <summary>
        /// 搜索框(BtnEleven)：按排队组号 groupid 过滤内存排队列表；输入非数字时给出转换失败提示。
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
        /// <summary>
        /// "输入要删除的编号"搜索框(BtnTwelve)：输入 AGV 设备编号，调用 ReleaseAllGroups4Device 把该车
        /// 从所有排队组中一并移除（用于车辆故障/离线后彻底释放其全部排位），随后刷新列表。
        /// </summary>
        public override void BtnTwelve(object obj)
        {
            lock ("BtnTwelve")
            {
                string value = $"{obj}";
                try
                {
                    if (int.TryParse(value, out int result))
                    {
                        GlobalValues.GetQueueModel().ReleaseAllGroups4Device(result);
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

        /// <summary>
        /// "输入要删除搜索组内的编号"搜索框(BtnThirteen)：输入 AGV 设备编号，
        /// 仅在当前列表第一行所属的排队组（即先用 BtnEleven 搜索出的组）中把该车出队，不动其他组；随后刷新列表。
        /// </summary>
        public override void BtnThirteen(object obj)
        {
            string value = $"{obj}";
            try
            {
                if (int.TryParse(value, out int result))
                {
                    // 以当前查询结果的第一行确定"搜索组"，当前无数据则无法确定组号
                    var agvQueueInfo = Lists.FirstOrDefault();
                    if (agvQueueInfo != null)
                    {
                        GlobalValues.GetQueueModel().Dequeue(result, agvQueueInfo.groupid);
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
        /// <summary>
        /// "清空所有-谨慎使用"按钮(BtnFour)：调用 ClearAllQueue 清空内存中的全部排队组，随后刷新列表。
        /// </summary>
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
