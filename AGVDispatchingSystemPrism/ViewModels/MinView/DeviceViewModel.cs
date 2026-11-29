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
using System.Windows.Media;

namespace AGVDispatchingSystemPrism.ViewModels
{
    public class DeviceViewModel:BaseMinViewModelTemplate
    {
        public DelegateCommand RemoveAGVIDCmd { get; set; }
        public DeviceModel DeviceModel { get; set; }
        private int station;
        public int Station
        {
            get { return station; }
            set { station = value; RaisePropertyChanged(); }
        }
        private int agvDevid;
        public int AgvDevid
        {
            get { return agvDevid; }
            set { agvDevid = value; RaisePropertyChanged(); }
        }
        private int agvdevid;
        public int Agvdevid
        {
            get { return agvdevid; }
            set { agvdevid = value; RaisePropertyChanged(); }
        }
        private string devicestatus = "未占用";
        public string DeviceStatus
        {
            get { return devicestatus; }
            set { devicestatus = value; RaisePropertyChanged(); }
        }
        private Brush backgroundbrush = ColorProcess.UnOccupyed;
        public Brush BackgroundBrush
        {
            get { return backgroundbrush; }
            set { backgroundbrush = value; RaisePropertyChanged(); }
        }
        public DeviceViewModel()
        {
            RemoveAGVIDCmd = new DelegateCommand(RemoveAGVID);
        }
        public bool isOccupy
        {
            set
            {
                if (value)
                {
                    BackgroundBrush = ColorProcess.Occupyed;
                    DeviceStatus = "已占用";
                }
                else
                {
                    BackgroundBrush = ColorProcess.UnOccupyed;
                    DeviceStatus = "未占用";
                }
            }
        }

        private void RemoveAGVID()
        {
            try
            {
                DeviceModel.AgvDevid = 0;
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"释放失败：{ex.Message}!");
            }
        }
    }
}
