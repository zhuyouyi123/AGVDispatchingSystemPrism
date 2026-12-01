using AGVDispatchingSystemPrism.ViewModels;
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
    /// HardwarePointInfoView.xaml 的视图（code-behind）。
    /// 对应 ViewModel：HardwarePointInfoViewModel。作为可导航页面注册到 Prism 区域，由 Prism 在导航时按命名约定装配 DataContext，
    /// 因此 code-behind 只保留事件转发，不需要业务逻辑。
    /// </summary>
    public partial class HardwarePointInfoView : UserControl
    {
        /// <summary>
        /// 构造函数：调用 InitializeComponent 加载 XAML 中定义的界面。
        /// </summary>
        public HardwarePointInfoView()
        {
            InitializeComponent();
        }
        /// <summary>
        /// 表格单元格编辑结束事件：仅把保存时机转交给 ViewModel 的 DataGrid_CellEditEnding()，
        /// UI 层不直接操作数据，保证 MVVM 分层。
        /// </summary>
        private void DataGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            var vm = this.DataContext as HardwarePointInfoViewModel;
            vm.DataGrid_CellEditEnding();
        }
    }
}
