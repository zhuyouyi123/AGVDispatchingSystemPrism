using AGVDispatchingSystemEFModel;
using Prism.Commands;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace AGVDispatchingSystemPrism.Common
{
    public class BaseMinViewModelTemplate : BindableBase
    {
        public string DeviceID { get; set; }
        public string DeviceName { get; set; } = "Unknow";

        private Point location;
        public Point Location
        {
            get { return location; }
            set
            {
                location = value;
                Top = (location.Y - 9);
                Left = (location.X - 20);
            }
        }

        private double left;
        public double Left
        {
            get { return left; }
            set { left = value; RaisePropertyChanged(); }
        }

        private double top;
        public double Top
        {
            get { return top; }
            set { top = value; RaisePropertyChanged(); }
        }

        private int zindex = 10;
        public int ZIndex
        {
            get { return zindex; }
            set { zindex = value; RaisePropertyChanged(); }
        }

        private double height = 30;
        public double Height
        {
            get { return height; }
            set { height = value; RaisePropertyChanged(); }
        }

        private double width = 30;
        public double Width
        {
            get { return width; }
            set { width = value; RaisePropertyChanged(); }
        }

        public Size bigSize = new Size(150, 150);

        public Size smallSize = new Size(30, 30);

        private PineSizeType pineSize = PineSizeType.Small;

        public PineSizeType PineSize
        {
            set
            {
                if (pineSize == value) return;
                pineSize = value;
                if (pineSize == PineSizeType.Small)
                {
                    Height = smallSize.Height;
                    Width = smallSize.Width;
                    ZIndex = (int)PineSizeType.Small;
                }
                else if (pineSize == PineSizeType.Big)
                {
                    Height = bigSize.Height;
                    Width = bigSize.Width;
                    ZIndex = (int)PineSizeType.Big;
                }
            }
            get { return pineSize; }
        }


        #region AGV小车图标颜色

        private bool disconnected = true;
        public bool Disconnected
        {
            get { return disconnected; }
            set
            {
                disconnected = value;
                RaisePropertyChanged();
            }
        }

        private bool connected = false;
        public bool Connected
        {
            get { return connected; }
            set
            {
                connected = value;
                Disconnected = !connected;
                RaisePropertyChanged();
            }
        }

        private bool lowbattery = false;
        public bool LowBattery
        {
            get { return lowbattery; }
            set
            {
                lowbattery = value;
                RaisePropertyChanged();
            }
        }
        private bool agvalarm = false;
        public bool AGVAlarm
        {
            get { return agvalarm; }
            set
            {
                agvalarm = value;
                RaisePropertyChanged();
            }
        }

        private bool dispatchalarm = false;
        public bool DispatchAlarm
        {
            get { return dispatchalarm; }
            set
            {
                dispatchalarm = value;
                RaisePropertyChanged();
            }
        }

        public string Confidence { get; set; }
        public string Delayed { get; set; }

        private double agvspeed = 0;
        public double AGVSpeed
        {
            get { return agvspeed; }
            set
            {
                agvspeed = value;
                RaisePropertyChanged();
            }
        }
        private string drivingstatus = StringProcess.STOPSTR;
        public string DrivingStatus
        {
            get { return drivingstatus; }
            set
            {
                drivingstatus = value;
                RaisePropertyChanged();
            }
        }

        #endregion
    }
}
