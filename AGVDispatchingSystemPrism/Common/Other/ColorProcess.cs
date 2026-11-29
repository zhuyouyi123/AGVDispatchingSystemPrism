using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;

namespace AGVDispatchingSystemPrism.Common
{
    /// <summary>
    /// 颜色类
    /// </summary>
    public class ColorProcess
    {
        public static Brush PathTotal { get; set; } = Brushes.Black;
        public static Brush PathQueued { get; set; } = Brushes.Yellow;
        public static Brush PathPassed { get; set; } = Brushes.Green;

        /// <summary>
        /// AGV连接上的颜色
        /// </summary>
        public static SolidColorBrush brConnected { get; set; } = new SolidColorBrush(Colors.Orange);
        /// <summary>
        /// AGV没有连接上的颜色
        /// </summary>
        public static SolidColorBrush brDisconnected { get; set; } = new SolidColorBrush(Colors.Gray);
        /// <summary>
        /// AGV低电量的颜色
        /// </summary>
        public static SolidColorBrush brLowBattery { get; set; } = new SolidColorBrush(Colors.Yellow);
        /// <summary>
        /// AGV报警的颜色
        /// </summary>
        public static SolidColorBrush brAGVAlarm { get; set; } = new SolidColorBrush(Colors.Red);
        /// <summary>
        /// 调度系统警告的颜色
        /// </summary>
        public static SolidColorBrush brDispatchAlarm { get; set; } = new SolidColorBrush(Colors.DarkRed);
        /// <summary>
        /// 自动门连接的颜色
        /// </summary>
        public static SolidColorBrush doorConnected { get; set; } = new SolidColorBrush(Colors.Green);

        public static Brush UnOccupyed { get; set; } = Brushes.Green;
        public static Brush Occupyed { get; set; } = Brushes.Yellow;
        public static Brush UnAbnormal { get; set; } = Brushes.Green;
        public static Brush Abnormal { get; set; } = Brushes.Red;
        /// <summary>
        /// 地图加载使用的颜色
        /// </summary>
        public static SolidColorBrush CPStation { get; set; } = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FDDDDA"));
        public static SolidColorBrush APStation { get; set; } = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E8FDDA"));
        public static SolidColorBrush LMStation { get; set; } = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFFE3"));
        public static SolidColorBrush Route { get; set; } = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0D4755 "));
        public static SolidColorBrush Route1 { get; set; } = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#357785"));
        public static SolidColorBrush LaserSpot { get; set; } = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E1E1E"));
    }
}
