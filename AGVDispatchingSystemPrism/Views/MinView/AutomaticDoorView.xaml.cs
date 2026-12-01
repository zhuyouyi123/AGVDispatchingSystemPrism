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
    /// 首页地图上的"自动门"图元视图，对应 AutomaticDoorViewModel。
    /// 由首页图元集合以数据模板方式套用，显示门图标与开关状态配色，并提供开/关门右键菜单。
    /// </summary>
    public partial class AutomaticDoorView : UserControl
    {
        /// <summary>
        /// 构造函数：初始化界面组件。
        /// </summary>
        public AutomaticDoorView()
        {
            InitializeComponent();
        }

        /// <summary>
        /// 点击门图标：切换图元显示尺寸（大/小），不影响门的实际开关状态。
        /// </summary>
        private void UserControl_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var vm = this.DataContext as AutomaticDoorViewModel;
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
