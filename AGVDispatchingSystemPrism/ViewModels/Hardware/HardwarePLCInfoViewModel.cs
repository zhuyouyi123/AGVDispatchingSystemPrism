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
    public class HardwarePLCInfoViewModel : BaseViewModel<HardwarePLCInfo>
    {
        public HardwarePLCInfoViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }


        public override void BtnOne()
        {
            try
            {
                Lists.Clear();
                GlobalValues.PLCDevids.Clear();
                var list = GlobalValues.GetData().Query<HardwarePLCInfo>();
                GlobalValues.PLCDevids.Add(new Val_Des());
                foreach (var l in list)
                {
                    GlobalValues.PLCDevids.Add(new Val_Des { ID = l.id, Val = l.id, Description = l.devid });
                }
                Lists.AddRange(list);
                GrowlModel.Success($"刷新数据成功！");
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"刷新数据失败：{ex.Message}！");
            }
        }

        public override void BtnEleven(object obj)
        {
            try
            {
                Lists.Clear();
                string value = $"{obj}";
                var list = GlobalValues.GetData().Query<HardwarePLCInfo>(e => e.devid.Contains(value));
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
