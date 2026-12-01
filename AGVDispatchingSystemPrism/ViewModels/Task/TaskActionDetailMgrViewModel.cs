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
    /// 任务动作明细 ViewModel（对应 TaskActionDetailMgrView，"Task-任务动作"菜单）。
    /// 查看 TaskActionDetailInfo：每个任务在实际执行过程中拆出的各个动作步骤及其执行结果，
    /// 用于排查"任务卡在哪一步"。数据量很大，刷新只取最近 ShowNumber 条（按 id 倒序）。
    /// </summary>
    public class TaskActionDetailMgrViewModel : BaseViewModel<TaskActionDetailInfo>
    {
        /// <summary>
        /// 构造函数：注入服务后立即刷新列表。
        /// </summary>
        public TaskActionDetailMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }

        /// <summary>
        /// 按钮一：刷新。只取最近 ShowNumber 条动作明细（按 id 倒序），避免一次性加载全表。
        /// </summary>
        public override void BtnOne()
        {
            try
            {
                Lists.Clear();
                //QueryByDescendingTake：按 id 倒序取前 N 条，N 来自系统参数 ShowNumber
                var ls = GlobalValues.GetData().QueryByDescendingTake<TaskActionDetailInfo, int>(x => x.id, GlobalValues.GetSetting().ShowNumber);
                Lists.AddRange(ls);
                GrowlModel.Success($"刷新数据成功！");
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"刷新数据报错：{ex.Message}！");
            }
        }
        /// <summary>
        /// 按钮十一：按任务号模糊查询动作明细，结果按 id 倒序展示。
        /// </summary>
        /// <param name="obj">搜索框输入的任务号关键字</param>
        public override void BtnEleven(object obj)
        {
            string value = $"{obj}";
            try
            {
                Lists.Clear();
                var querylists = GlobalValues.GetData().Query<TaskActionDetailInfo>(x => x.taskid.Contains(value)).OrderByDescending(x => x.id);
                Lists.AddRange(querylists);
                GrowlModel.Success($"模糊查询-{value}成功！");
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"模糊查询-{value}失败：{ex.Message}！");
            }
        }
    }
}
