
//using EFModel;
//using System;
using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using Prism.Regions;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.ViewModels
{
    public class HardwarePointInfoViewModel : BaseViewModel<HardwarePointInfo>
    {
        public HardwarePointInfoViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }

        public override void BtnEleven(object obj)
        {
            try
            {
                Lists.Clear();
                string value = $"{obj}";
                var list = GlobalValues.GetData().Query<HardwarePointInfo>(x => x.devid.Contains(value));
                Lists.AddRange(list);
                GrowlModel.Success($"模糊查询-{obj}成功！");
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"模糊查询-{obj}失败：{ex.Message}！");
            }
        }
    }
}
