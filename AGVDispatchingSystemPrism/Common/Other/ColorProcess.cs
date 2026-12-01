using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;

namespace AGVDispatchingSystemPrism.Common
{
    /// <summary>
    /// 颜色常量集中定义。
    /// 统一维护 AGV 状态、自动门连接、路线、站点、激光点等元素的配色，
    /// 供地图 View 与状态 Background Converter 引用，保证全系统配色一致。
    /// </summary>
    public class ColorProcess
    {
        /// <summary>路线总路径颜色（黑）</summary>
        public static Brush PathTotal { get; set; } = Brushes.Black;
        /// <summary>已排队路径颜色（黄）</summary>
        public static Brush PathQueued { get; set; } = Brushes.Yellow;
        /// <summary>已走过路径颜色（绿）</summary>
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

        /// <summary>库位/站点未占用颜色（绿）</summary>
        public static Brush UnOccupyed { get; set; } = Brushes.Green;
        /// <summary>库位/站点已占用颜色（黄）</summary>
        public static Brush Occupyed { get; set; } = Brushes.Yellow;
        /// <summary>库位/站点正常颜色（绿）</summary>
        public static Brush UnAbnormal { get; set; } = Brushes.Green;
        /// <summary>库位/站点异常颜色（红）</summary>
        public static Brush Abnormal { get; set; } = Brushes.Red;
        /// <summary>
        /// 地图加载使用的颜色
        /// </summary>
        public static SolidColorBrush CPStation { get; set; } = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FDDDDA"));
        /// <summary>AP 站点填充色（浅绿）</summary>
        public static SolidColorBrush APStation { get; set; } = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E8FDDA"));
        /// <summary>LM 站点填充色（浅黄）</summary>
        public static SolidColorBrush LMStation { get; set; } = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFFE3"));
        /// <summary>路线描边色（深青）</summary>
        public static SolidColorBrush Route { get; set; } = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0D4755 "));
        /// <summary>路线描边辅色（青）</summary>
        public static SolidColorBrush Route1 { get; set; } = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#357785"));
        /// <summary>激光点颜色（深灰）</summary>
        public static SolidColorBrush LaserSpot { get; set; } = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E1E1E"));
    }
}
