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
    /// 历史任务 ViewModel（对应 TaskHisMgrView，"Task-历史任务"菜单）。
    /// 查看 TaskHisInfo 已完成/已结束任务的归档记录，数据量大，刷新只取最近 ShowNumber 条（按 id 倒序）。
    /// </summary>
    public class TaskHisMgrViewModel : BaseViewModel<TaskHisInfo>
    {
        /// <summary>
        /// 构造函数：注入服务后立即刷新列表。
        /// </summary>
        public TaskHisMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }

        /// <summary>
        /// 按钮一：刷新。只取最近 ShowNumber 条历史任务（按 id 倒序）。
        /// </summary>
        public override void BtnOne()
        {
            try
            {
                Lists.Clear();
                //QueryByDescendingTake：按 id 倒序取前 N 条，N 来自系统参数 ShowNumber
                var ls = GlobalValues.GetData().QueryByDescendingTake<TaskHisInfo, int>(x => x.id, GlobalValues.GetSetting().ShowNumber);
                Lists.AddRange(ls);
                GrowlModel.Success($"刷新数据成功！");
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"刷新数据报错：{ex.Message}！");
            }
        }
        /// <summary>
        /// 按钮十一：按任务号模糊查询历史任务，结果按 id 倒序展示。
        /// </summary>
        /// <param name="obj">搜索框输入的任务号关键字</param>
        public override void BtnEleven(object obj)
        {
            string value = $"{obj}";
            try
            {
                Lists.Clear();
                var querylists = GlobalValues.GetData().Query<TaskHisInfo>(x => x.taskid.Contains(value)).OrderByDescending(x=>x.id);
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
