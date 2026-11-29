using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Models;
using ImTools;
using Prism.Mvvm;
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
    public class TaskTypeDialogViewModel : BaseDialogModel
    {

        private ObservableCollection<TaskActionClass> ls;
        public ObservableCollection<TaskActionClass> Lists
        {
            get { return ls; }
            set { ls = value; RaisePropertyChanged(); }
        }

        private TaskTypeInfo item;
        public TaskTypeInfo Item
        {
            get { return item; }
            set { item = value; RaisePropertyChanged(); }
        }
        public override void OnDialogOpened(IDialogParameters parameters)
        {
            string key = "Title";
            Item = parameters.GetValue<TaskTypeInfo>(key);
            Lists = new ObservableCollection<TaskActionClass>();
            btn2();
        }

        /// <summary>
        /// 刷新
        /// </summary>
        public override void btn2()
        {

            try
            {
                Lists.Clear();
                LoadLists("取料点前置站点执行动作", Item.getforntaction);
                LoadLists("取料站点执行动作", Item.gettargetaction);
                LoadLists("取料点后置站点动作", Item.getrearaction);
                LoadLists("放料点前置站点前执行动作", Item.putforntforntaction);
                LoadLists("放料点前置站点执行动作", Item.putforntaction);
                LoadLists("放料站点执行动作", Item.puttargetaction);
                LoadLists("放料点后置站点动作", Item.putrearaction);
                GrowlModel.Success($"刷新数据成功！");
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"刷新数据失败：{ex.Message}！");
            }
        }

        private void LoadLists(string actionname,string actions)
        {
            List<TaskActionClass> taskActionClasses = new List<TaskActionClass>();
            var acts = StringProcess.SplitInt(actions);
            foreach (var act in acts)
            {
                var actiondes = GlobalValues.AGVActionEnumList.FirstOrDefault(x => x.ID == act);

                TaskActionClass taskActionClass = new TaskActionClass()
                {
                    actionname = actionname,
                    actiontype =act,
                    actiondes=actiondes==null?"未找到动作类型说明":actiondes.Description,
                };
                taskActionClasses.Add(taskActionClass);
            }
            Lists.AddRange(taskActionClasses);
        }

    }
}
