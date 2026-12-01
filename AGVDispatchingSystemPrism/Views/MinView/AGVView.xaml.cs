using AGVDispatchingSystemEFModel;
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
    /// 首页地图上的"AGV 车辆"图元视图，对应 AGVViewModel。
    /// 由首页图元集合以数据模板方式套用，显示车辆图标、编号、状态配色与右键操作菜单，属于纯展示层。
    /// </summary>
    public partial class AGVView : UserControl
    {
        /// <summary>
        /// 构造函数：初始化界面组件。
        /// </summary>
        public AGVView()
        {
            InitializeComponent();
        }

        /// <summary>
        /// 点击车辆图标：切换图元的显示尺寸（大/小），相当于放大查看/缩小图标，不影响车辆运行。
        /// </summary>
        private void UserControl_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var vm = this.DataContext as AGVViewModel;
            if (vm.PineSize == PineSizeType.Big)
            {
                vm.PineSize = PineSizeType.Small;
            }
            else
            {
                vm.PineSize = PineSizeType.Big;
            }
        }
    }
}
