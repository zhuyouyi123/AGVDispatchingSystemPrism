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
    /// TaskMgrView.xaml 的交互逻辑
    /// </summary>
    public partial class TaskTypeMgrView : UserControl
    {
        public TaskTypeMgrView()
        {
            InitializeComponent();
        }

        private void DataGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            TaskTypeMgrViewModel v = this.DataContext as TaskTypeMgrViewModel;
            v.DataGrid_CellEditEnding();
        }
    }
}
