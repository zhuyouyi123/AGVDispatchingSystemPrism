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
    /// <summary>
    /// 地图图元（AGV 小车、自动门等）的 ViewModel 基类。
    /// 统一提供给 Canvas 绑定的定位坐标（Left/Top）、ZIndex、尺寸（Height/Width），
    /// 以及图元的显示状态（连接/断开、低电量、报警、速度、行驶状态），
    /// 由 Converter 把状态映射为图标图片或背景色。
    /// </summary>
    public class BaseMinViewModelTemplate : BindableBase
    {
        /// <summary>设备编号</summary>
        public string DeviceID { get; set; }
        /// <summary>设备名称，未赋值时显示 "Unknow"</summary>
        public string DeviceName { get; set; } = "Unknow";

        private Point location;
        /// <summary>
        /// 图元在地图中的位置。赋值时同步换算成画布坐标 Left/Top，
        /// 并做固定偏移（X-20、Y-9），让坐标点落在图标视觉中心而非左上角。
        /// </summary>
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
        /// <summary>画布左端坐标（Canvas.Left）</summary>
        public double Left
        {
            get { return left; }
            set { left = value; RaisePropertyChanged(); }
        }

        private double top;
        /// <summary>画布顶端坐标（Canvas.Top）</summary>
        public double Top
        {
            get { return top; }
            set { top = value; RaisePropertyChanged(); }
        }

        private int zindex = 10;
        /// <summary>画布层叠顺序（Canvas.ZIndex），大图标在上</summary>
        public int ZIndex
        {
            get { return zindex; }
            set { zindex = value; RaisePropertyChanged(); }
        }

        private double height = 30;
        /// <summary>图元高度</summary>
        public double Height
        {
            get { return height; }
            set { height = value; RaisePropertyChanged(); }
        }

        private double width = 30;
        /// <summary>图元宽度</summary>
        public double Width
        {
            get { return width; }
            set { width = value; RaisePropertyChanged(); }
        }

        /// <summary>放大状态下的大图标尺寸</summary>
        public Size bigSize = new Size(150, 150);

        /// <summary>缩小状态下的标准图标尺寸</summary>
        public Size smallSize = new Size(30, 30);

        private PineSizeType pineSize = PineSizeType.Small;

        /// <summary>
        /// 图元大小模式（放大/缩小）。切换时同步调整宽高与 ZIndex，
        /// 用枚举值本身作为 ZIndex 保证大图标压在小图标之上。
        /// </summary>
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
        /// <summary>是否断开连接（默认 true，未连接时显示灰色）</summary>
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
        /// <summary>是否已连接；赋值时自动把 Disconnected 置为相反值，二者互斥</summary>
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
        /// <summary>是否处于低电量状态</summary>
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
        /// <summary>AGV 自身是否报警</summary>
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
        /// <summary>调度系统是否报警</summary>
        public bool DispatchAlarm
        {
            get { return dispatchalarm; }
            set
            {
                dispatchalarm = value;
                RaisePropertyChanged();
            }
        }

        /// <summary>置信度（定位可信度）文本</summary>
        public string Confidence { get; set; }
        /// <summary>延迟文本</summary>
        public string Delayed { get; set; }

        private double agvspeed = 0;
        /// <summary>AGV 当前速度</summary>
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
        /// <summary>行驶状态文本（默认停车，见 StringProcess.STOPSTR）</summary>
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
