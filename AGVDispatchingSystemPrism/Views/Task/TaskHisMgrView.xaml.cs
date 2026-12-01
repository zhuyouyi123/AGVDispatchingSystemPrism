using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.ViewModels;
using MaterialDesignThemes.Wpf;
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
    /// TaskHisMgrView.xaml 的视图（code-behind）。
    /// 对应 ViewModel：TaskHisMgrViewModel。XAML 中 prisms:ViewModelLocator.AutoWireViewModel=True 会按命名约定
    /// 自动创建并绑定该 ViewModel 作为 DataContext，因此 code-behind 不需要写业务逻辑。
    /// </summary>
    public partial class TaskHisMgrView : UserControl
    {
        /// <summary>
        /// 构造函数：调用 InitializeComponent 加载 XAML 中定义的界面。
        /// </summary>
        public TaskHisMgrView()
        {
            InitializeComponent();
        }
    }
}
