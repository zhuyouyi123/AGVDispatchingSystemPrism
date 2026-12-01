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
    /// LineView.xaml 的视图（code-behind）。
    /// 对应 ViewModel：LineViewModel。首页把图元 ViewModel 作为内容放进集合，由数据模板自动套用本视图，
    /// 属于图元的纯展示层，因此 code-behind 不需要业务逻辑。
    /// </summary>
    public partial class LineView : UserControl
    {
        /// <summary>
        /// 构造函数：调用 InitializeComponent 加载 XAML 中定义的界面。
        /// </summary>
        public LineView()
        {
            InitializeComponent();
        }
    }
}
