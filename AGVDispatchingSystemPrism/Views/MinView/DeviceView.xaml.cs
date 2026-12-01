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
    /// 首页地图上的"设备"图元视图（休息站/充电站），对应 DeviceViewModel。
    /// 由首页图元集合以数据模板方式套用，显示设备编号、名称与占用状态配色，并提供"释放AGV"右键菜单。
    /// </summary>
    public partial class DeviceView : UserControl
    {
        /// <summary>
        /// 构造函数：初始化界面组件。
        /// </summary>
        public DeviceView()
        {
            InitializeComponent();
        }

        /// <summary>
        /// 点击设备图标：切换图元显示尺寸（大/小），不影响设备占用状态。
        /// </summary>
        private void UserControl_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var vm = this.DataContext as DeviceViewModel;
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
