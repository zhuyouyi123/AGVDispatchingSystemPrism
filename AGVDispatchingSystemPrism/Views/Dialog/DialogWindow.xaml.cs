using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace AGVDispatchingSystemPrism.Views
{
    /// <summary>
    /// Prism 对话框的统一宿主窗口（在 App 中通过 RegisterDialogWindow 注册）。
    /// 所有 RegisterDialog 注册的对话框（登录、用户/角色、点位写入、AGV 日志、确认框）都套在本窗口里弹出，
    /// 本身只提供窗口外壳，具体内容由对话框 UserControl 填充。
    /// </summary>
    public partial class DialogWindow : Window, IDialogWindow
    {
        /// <summary>
        /// 构造函数：调用 InitializeComponent 加载 XAML 中定义的界面。
        /// </summary>
        public DialogWindow()
        {
            InitializeComponent();
        }

        /// <summary>对话框关闭时回传给调用方的结果（ButtonResult 及参数），由 Prism 对话框服务读写</summary>
        public IDialogResult Result { get; set; }
    }
}
