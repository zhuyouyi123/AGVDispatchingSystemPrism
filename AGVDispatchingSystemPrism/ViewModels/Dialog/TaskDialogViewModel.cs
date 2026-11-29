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
    public class TaskDialogViewModel : BaseDialogModel
    {
        private string stateMsg1;
        public string StateMsg1
        {
            get { return stateMsg1; }
            set { stateMsg1 = value; RaisePropertyChanged(); }
        }

        private List<string> logs;
        public List<string> Logs
        {
            get { return logs; }
            set { logs = value; RaisePropertyChanged(); }
        }

        public override void btn2()
        {
            try
            {
                Logs.Clear();
                var lists = GlobalValues.taskProcessModel.LogClass.Logs.ToList();
                lists.Reverse();
                Logs = lists;
                GrowlModel.Success($"刷新数据成功！");
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"刷新数据失败：{ex.Message}！");
            }
        }

        public override void OnDialogOpened(IDialogParameters parameters)
        {
            Logs = new List<string>();
            btn2();
        }
    }
}
