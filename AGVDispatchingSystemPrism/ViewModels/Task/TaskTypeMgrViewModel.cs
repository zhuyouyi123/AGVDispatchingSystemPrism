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
    public class TaskTypeMgrViewModel : BaseViewModel<TaskTypeInfo>
    {
        public TaskTypeMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
           
        }

        /// <summary>
        /// 刷新
        /// </summary>
        public override void BtnOne()
        {
            try
            {
                Lists.Clear();
                var items = GlobalValues.GetData().Query<TaskTypeInfo>();
                foreach (var taskTypeEnum in GlobalValues.TaskTypeEnumList)
                {
                    AddTaskType(taskTypeEnum, items);
                }
                items = GlobalValues.GetData().Query<TaskTypeInfo>();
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
        private void AddTaskType(Val_Des taskTypeEnum, IEnumerable<TaskTypeInfo> items)
        {
            var taskTypeInfo = items.FirstOrDefault<TaskTypeInfo>(x => x.tasktype == taskTypeEnum.Val);
            if (taskTypeInfo == null)
            {
                taskTypeInfo = new TaskTypeInfo()
                {
                    tasktype = taskTypeEnum.Val,
                    agvtype = (int)AGVTypeEnum.AllAGV,
                    remark = taskTypeEnum.Description
                };
                GlobalValues.GetData().Insert<TaskTypeInfo>(taskTypeInfo);
            }
        }

        public override void BtnFive()
        {
            try
            {
                DialogParameters keys = new DialogParameters();
                keys.Add("Title", List);
                dialogService.ShowDialog("TaskTypeDialog", keys, callback =>
                {
                });
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"打开数据报错：{ex.Message}!");
            }
        }
    }
}
