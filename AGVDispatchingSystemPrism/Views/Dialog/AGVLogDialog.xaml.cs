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
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace AGVDispatchingSystemPrism.Views
{
    /// <summary>
    /// AGVLogDialog.xaml 的视图（code-behind）。
    /// 对应 ViewModel：AGVLogDialogViewModel。本视图是展示单台 AGV 的运行日志，由 AGV 图元右键菜单弹窗打开的对话框，
    /// 由 Prism 对话框服务 ShowDialog 弹出时按命名约定自动装配 DataContext，因此 code-behind 不需要业务逻辑。
    /// </summary>
    public partial class AGVLogDialog : UserControl
    {
        /// <summary>
        /// 构造函数：调用 InitializeComponent 加载 XAML 中定义的界面。
        /// </summary>
        public AGVLogDialog()
        {
            InitializeComponent();
        }
    }
}
