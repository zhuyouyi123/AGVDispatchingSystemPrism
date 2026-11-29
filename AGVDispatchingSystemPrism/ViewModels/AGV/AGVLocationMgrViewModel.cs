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
    public class AGVLocationMgrViewModel : BaseViewModel<AgvLocationInfo>
    {
        public AGVLocationMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
           
        }
        public override void BtnOne()
        {
            try
            {
                Lists.Clear();
                GlobalValues.LocationDevids.Clear();
                var list = GlobalValues.GetData().Query<AgvLocationInfo>();
                GlobalValues.LocationDevids.Add(new Val_Des());
                foreach (var l in list)
                {
                    GlobalValues.LocationDevids.Add(new Val_Des() { ID = l.id, Val = l.id, Description = l.devid });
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
            string value = $"{obj}";
            try
            {
                Lists.Clear();
                var querylists = GlobalValues.GetData().Query<AgvLocationInfo>(x => x.devid.Contains(value));
                Lists.AddRange(querylists);
                GrowlModel.Success($"模糊查询-{value}成功！");
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"模糊查询-{value}失败：{ex.Message}！");
            }
        }

        public override void BtnFive()
        {
            try
            {
                if (List == null) { GrowlModel.Info("请先选择查看的数据！"); return; }
                DialogParameters keys = new DialogParameters();
                keys.Add("Title", List);
                dialogService.ShowDialog("AGVLocationDialog", keys, callback =>
                {
                });
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"打开数据报错：{ex.Message}!");
            }
        }
    }
}
