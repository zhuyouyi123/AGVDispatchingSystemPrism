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
    /// AGVChargeMgrView.xaml 的视图（code-behind）。
    /// 对应 ViewModel：AGVChargeMgrViewModel。XAML 中 prisms:ViewModelLocator.AutoWireViewModel=True 会按命名约定
    /// 自动创建并绑定该 ViewModel 作为 DataContext，因此 code-behind 不需要写业务逻辑。
    /// </summary>
    public partial class AGVChargeMgrView : UserControl
    {
        /// <summary>
        /// 构造函数：调用 InitializeComponent 加载 XAML 中定义的界面。
        /// </summary>
        public AGVChargeMgrView()
        {
            InitializeComponent();
        }

        /// <summary>
        /// 表格单元格编辑结束事件：仅把保存时机转交给 ViewModel 的 DataGrid_CellEditEnding()，
        /// UI 层不直接操作数据，保证 MVVM 分层。
        /// </summary>
        private void DataGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            AGVDispatchingSystemPrism.ViewModels.AGVChargeMgrViewModel v = this.DataContext as AGVDispatchingSystemPrism.ViewModels.AGVChargeMgrViewModel;
            if (v != null)
            {
                v.DataGrid_CellEditEnding();
            }
        }
    }
}
