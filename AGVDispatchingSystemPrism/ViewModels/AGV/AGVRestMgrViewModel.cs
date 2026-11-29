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
    public class AGVRestMgrViewModel : BaseViewModel<AgvRestInfo>
    {
        public AGVRestMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
           
        }

        public override void BtnEleven(object obj)
        {
            lock ("BtnEleven")
            {
                string value = $"{obj}";
                try
                {
                    Lists.Clear();
                    var querylists = GlobalValues.GetData().Query<AgvRestInfo>(x => x.devid.Contains(value));
                    Lists.AddRange(querylists);
                    GrowlModel.Success($"模糊查询-{value}成功！");
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"模糊查询-{value}失败：{ex.Message}！");
                }
            }
        }
    }
}
