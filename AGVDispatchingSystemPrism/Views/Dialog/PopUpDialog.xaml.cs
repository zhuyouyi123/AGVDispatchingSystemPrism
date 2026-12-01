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
    /// 通用消息确认弹窗，对应 PopUpDialogViewModel。
    /// 界面接收 PromptText（提示文字）与 Title（标题）两个参数，返回 ButtonResult.OK/Cancel，
    /// 各管理页在删除等危险操作前用它做二次确认。
    /// </summary>
    public partial class PopUpDialog : UserControl
    {
        /// <summary>
        /// 构造函数：调用 InitializeComponent 加载 XAML 中定义的界面。
        /// </summary>
        public PopUpDialog()
        {
            InitializeComponent();
        }

        /// <summary>
        /// 按住标题栏拖动弹窗（无边框窗口的自定义拖动实现）。
        /// </summary>
        private void TitlePanel_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                Window.GetWindow(this)?.DragMove();
            }
        }

    }
}
