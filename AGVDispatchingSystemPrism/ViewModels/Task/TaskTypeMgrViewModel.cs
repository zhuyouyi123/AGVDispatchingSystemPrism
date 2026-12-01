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
using System.Windows.Documents;

namespace AGVDispatchingSystemPrism.ViewModels
{
    /// <summary>
    /// 任务类型定义 ViewModel（对应 TaskTypeMgrView，"Task-任务类型"菜单）。
    /// 管理 TaskTypeInfo：每种任务类型(TaskTypeEnum 内置枚举，如搬运/充电/回休息)对应一条配置，
    /// 其中 agvtype 表示该类型任务允许被哪些车型执行。刷新时先为枚举里缺失的类型自动补一条默认记录（允许全部车型）。
    /// </summary>
    public class TaskTypeMgrViewModel : BaseViewModel<TaskTypeInfo>
    {
        /// <summary>
        /// 构造函数：注入服务后立即刷新列表。
        /// </summary>
        public TaskTypeMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }

        /// <summary>
        /// 按钮一：刷新。为内置任务类型枚举补齐缺失记录，再重建任务类型下拉缓存并加载列表。
        /// </summary>
        public override void BtnOne()
        {
            try
            {
                Lists.Clear();
                var items = GlobalValues.GetData().Query<TaskTypeInfo>();
                //遍历内置任务类型枚举，数据库里没有的类型自动插入默认配置
                foreach (var taskTypeEnum in GlobalValues.TaskTypeEnumList)
                {
                    AddTaskType(taskTypeEnum, items);
                }
                items = GlobalValues.GetData().Query<TaskTypeInfo>();
                //重新查询后再重建下拉缓存，保证缓存里包含刚刚补插的类型
                GlobalValues.TaskTypeList.Clear();
                GlobalValues.TaskTypeList.Add(new Val_Des());
                foreach (var item in items)
                {
                    GlobalValues.TaskTypeList.Add(new Val_Des() { ID = item.id, Val = item.tasktype, Description = item.remark });
                }
                Lists.AddRange(items);
                GrowlModel.Success($"刷新数据成功");
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"刷新数据报错：{ex.Message}！");
            }
        }
        /// <summary>
        /// 确保指定任务类型在数据库中存在记录：不存在则新建一条，默认允许全部车型(AGVTypeEnum.AllAGV)。
        /// </summary>
        /// <param name="taskTypeEnum">任务类型枚举项</param>
        /// <param name="items">当前已查出的任务类型集合，用于判重</param>
        private void AddTaskType(Val_Des taskTypeEnum, IEnumerable<TaskTypeInfo> items)
        {
            var taskTypeInfo = items.FirstOrDefault<TaskTypeInfo>(x => x.tasktype == taskTypeEnum.Val);
            if (taskTypeInfo == null)
            {
                taskTypeInfo = new TaskTypeInfo()
                {
                    tasktype = taskTypeEnum.Val,
                    //新建类型默认放开给所有车型，具体车型限制由用户在界面上调整
                    agvtype = (int)AGVTypeEnum.AllAGV,
                    remark = taskTypeEnum.Description
                };
                GlobalValues.GetData().Insert<TaskTypeInfo>(taskTypeInfo);
            }
        }
    }
}
