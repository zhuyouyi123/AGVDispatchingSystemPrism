using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Model;
using AGVDispatchingSystemPrism.Models;
using MaterialDesignThemes.Wpf;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace AGVDispatchingSystemPrism.Views
{
    /// <summary>
    /// 主窗口（Shell）视图，对应 MainViewModel。
    /// 界面结构：顶部自定义标题栏（含最小化/最大化/关闭按钮、当前时间、登录用户）+ 左侧菜单树 + 右侧区域内容区。
    /// 除窗口按钮与拖动外不含业务逻辑；DataContext 由 App.CreateShell 解析 MainView 时按命名约定自动绑定 MainViewModel。
    /// </summary>
    public partial class MainView : Window
    {
        /// <summary>
        /// 构造函数：初始化界面组件。
        /// </summary>
        public MainView()
        {
            InitializeComponent();
        }

        /// <summary>
        /// 标题栏"最小化"按钮。
        /// </summary>
        private void Button_Minimized(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        /// <summary>
        /// 标题栏"最大化/还原"按钮：在最大化与普通状态间切换。
        /// </summary>
        private void Button_Maximized(object sender, RoutedEventArgs e)
        {
            this.WindowState = this.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        /// <summary>
        /// 标题栏"关闭"按钮：真正关闭前会走 OnClosing 的权限校验。
        /// </summary>
        private void Button_Closed(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        /// <summary>
        /// 窗口关闭拦截：只有角色具备 closemanagement 权限才允许退出；
        /// 退出前先停止后台循环、把内存中的任务队列落库、断开所有 PLC 连接，避免数据丢失。
        /// </summary>
        protected override void OnClosing(CancelEventArgs e)
        {
            if (GlobalValues.RollEntity.closemanagement)
            {
                //先让所有后台 while 循环退出，再留一点时间等它们收尾
                GlobalValues.isClosing = false;
                Task.Delay(PineMath.MaxTime).Wait();
                //任务队列此刻还在内存里，必须落库才能下次启动继续调度
                GlobalValues.GetQueueModel().Save2Db();
                foreach (var p in PLCServerModel.pLCParentServers)
                {
                    p?.Close();
                }
                base.OnClosing(e);
                Environment.Exit(0);
            }
            else
            {
                GrowlModel.Info("当前用户没有关闭软件权限！");
                e.Cancel = true;
            }
        }

        /// <summary>
        /// 标题栏空白处按下左键可拖动整个窗口（无边框窗口的常规做法）。
        /// </summary>
        private void ColorZone_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                this.DragMove();
            }
        }
    }
}
