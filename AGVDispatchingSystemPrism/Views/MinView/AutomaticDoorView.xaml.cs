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
    /// AutomaticDoorView.xaml 的交互逻辑
    /// </summary>
    public partial class AutomaticDoorView : UserControl
    {
        public AutomaticDoorView()
        {
            InitializeComponent();
        }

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
