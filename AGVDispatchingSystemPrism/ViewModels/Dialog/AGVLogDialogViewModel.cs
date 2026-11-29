using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Models;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.ViewModels
{
    public class AGVLogDialogViewModel : BaseDialogModel
    {
        private AGVModel agvmodel;
        private string stateMsg;

        public string StateMsg
        {
            get { return stateMsg; }
            set { stateMsg = value; RaisePropertyChanged(); }
        }
        private List<string> logs;
        public List<string> Logs
        {
            get { return logs; }
            set { logs = value; RaisePropertyChanged(); }
        }

        public override void btn2()
        {
            StateMsg = DisplayLog();
            var lists = agvmodel?.logclass.Logs.ToList();
            lists.Reverse();
            Logs = lists;
        }
        public override void OnDialogOpened(IDialogParameters parameters)
        {
            string key = "Title";
            agvmodel = parameters.GetValue<AGVModel>(key);
            btn2();
        }


        private string DisplayLog()
        {
            StringBuilder sp = new StringBuilder();
            sp.AppendLine($"AGV编号【{agvmodel?.agvinfo?.devid}】");
            sp.AppendLine($"AGV线程【{agvmodel?.AGVTask?.IsCompleted}】");
            sp.AppendLine($"AGV状态【{agvmodel?.AGVStateServer?.AGVNavigatingState}】");
            //sp.AppendLine($"所属地图：{agvmodel?.agvinfo?.maptype}");
            //sp.AppendLine($"所属区域：{agvmodel?.agvinfo?.areatype}");
            sp.AppendLine($"地图【{agvmodel?.AGVStateServer?.CurrentMapName}】");
            sp.AppendLine($"电量【{agvmodel?.AGVStateServer?.BatteryPower}%】");
            sp.AppendLine($"当前任务【{agvmodel?.TaskInfo?.taskid}】");
            sp.AppendLine($"当前站点【{agvmodel?.AGVStateServer?.AGVCurrentStation}】");
            //sp.AppendLine($"前雷达【{agvmodel?.AGVStateServer?.BReadOnly114}】");
            //sp.AppendLine($"后雷达【{agvmodel?.AGVStateServer?.BReadOnly113}】");
            sp.AppendLine($"左右雷达【{agvmodel?.AGVStateServer?.BReadOnly113}】");
            sp.AppendLine($"左后雷达【{agvmodel?.AGVStateServer?.BReadOnly114}】");
            sp.AppendLine($"空轴信号【{agvmodel?.AGVStateServer?.BReadOnly122}】");
            sp.AppendLine($"满料信号【{agvmodel?.AGVStateServer?.BReadOnly123}】");
            sp.AppendLine($"放好信号【{agvmodel?.AGVStateServer?.ReadWrite112}】");
            sp.AppendLine($"当前状态【{agvmodel?.AGVStateServer?.ReadWrite111}】");
            sp.AppendLine($"设备类型【{agvmodel?.AGVStateServer?.ReadWrite123}】");
            sp.AppendLine($"动作类型【{agvmodel?.AGVStateServer?.ReadWrite124}】");
            sp.AppendLine($"定位完成状态【{agvmodel?.AGVStateServer?.ReadWrite110}】");
            sp.AppendLine($"下发举升高度【{agvmodel?.AGVStateServer?.ReadWrite120}】");
            sp.AppendLine($"当前举升高度【{agvmodel?.AGVStateServer?.ReadWrite114}】");
            sp.AppendLine($"下发偏移值【{agvmodel?.AGVStateServer?.ReadWrite122}】");
            sp.AppendLine($"当前偏移值【{agvmodel?.AGVStateServer?.ReadWrite116}】");
            sp.AppendLine($"下发宽度值【{agvmodel?.AGVStateServer?.ReadWrite121}】");
            sp.AppendLine($"当前宽度值【{agvmodel?.AGVStateServer?.ReadWrite115}】");
            sp.AppendLine($"时间【{StringProcess.NowTime1}】");
            string str = sp.ToString();
            return str;
        }
    }
}
