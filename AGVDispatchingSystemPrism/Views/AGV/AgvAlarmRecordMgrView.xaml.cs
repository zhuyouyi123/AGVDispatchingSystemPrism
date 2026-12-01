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
    /// 故障记录视图（"AGV-故障记录"菜单），对应 AgvAlarmRecordMgrViewModel，展示历史报警记录。
    /// DataContext 由 AutoWireViewModel 按命名约定自动绑定，code-behind 无需业务逻辑。
    /// </summary>
    public partial class AgvAlarmRecordMgrView : UserControl
    {
        /// <summary>
        /// 构造函数：调用 InitializeComponent 加载 XAML 中定义的界面。
        /// </summary>
        public AgvAlarmRecordMgrView()
        {
            InitializeComponent();
        }

        /// <summary>
        /// 单元格编辑结束的回调：故障记录只读，这里刻意留空、不写任何保存逻辑。
        /// </summary>
        private void DataGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {

        }
    }
}
