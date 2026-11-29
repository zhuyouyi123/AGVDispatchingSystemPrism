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
    /// TaskActionDetailMgrView.xaml 的交互逻辑
    /// </summary>
    public partial class TaskActionDetailMgrView : UserControl
    {
        public TaskActionDetailMgrView()
        {
            InitializeComponent();
        }

        private void DataGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            TaskActionDetailMgrViewModel v = this.DataContext as TaskActionDetailMgrViewModel;
            v.DataGrid_CellEditEnding();
        }
    }
}
