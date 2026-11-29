using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Models;
using Prism.Commands;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.ViewModels
{
    public class AutomaticDoorViewModel : BaseMinViewModelTemplate
    {
        public AgvAutomaticDoorInfo agvAutomaticDoorInfo { get; set; }

        public AutomaticDoorModel automaticDoorModel { get; set; }

        public DelegateCommand OpenCommand { get; set; }
        public DelegateCommand CloseCommand { get; set; }

        public AutomaticDoorViewModel(IDialogService dialogService)
        {
            OpenCommand = new DelegateCommand(Open);
            CloseCommand = new DelegateCommand(Close);
        }


        private void Open()
        {
            bool b = automaticDoorModel.OpenDoor();

            if (b)
            {
                GrowlModel.Info($"开门成功！");
            }
            else
            {
                GrowlModel.Info($"开门失败！");
            }
        }

        private void Close()
        {
            bool b = automaticDoorModel.CloseDoor();
            if (b)
            {
                GrowlModel.Info($"关门成功！");
            }
            else
            {
                GrowlModel.Info($"关门失败！");
            }
        }
    }
}
