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
    internal class AGVAreaTypeMgrViewModel : BaseViewModel<AgvAreaTypeInfo>
    {
        public AGVAreaTypeMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
           
        }


        public override void BtnOne()
        {
            lock ("BtnOne")
            {
                try
                {
                    Lists.Clear();
                    GlobalValues.AreaTypeList.Clear();
                    var ls = GlobalValues.GetData().Query<AgvAreaTypeInfo>();
                    GlobalValues.AreaTypeList.Add(new Val_Des());
                    foreach (var item in ls)
                    {
                        GlobalValues.AreaTypeList.Add(new Val_Des() { ID = item.id, Val = item.areatype, Description = item.remark });
                    }
                    Lists.AddRange(ls);
                    GrowlModel.Success($"刷新数据成功！");
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"刷新数据报错：{ex.Message}！");
                }
            }
        }

        public override void BtnEleven(object obj)
        {
            lock ("BtnEleven")
            {
                string value = $"{obj}";
                try
                {
                    if (int.TryParse(value, out int result))
                    {
                        Lists.Clear();
                        var querylists = GlobalValues.GetData().Query<AgvAreaTypeInfo>(x => x.areatype == result);
                        Lists.AddRange(querylists);
                        GrowlModel.Success($"模糊查询-{value}成功！");
                    }
                    else
                    {
                        BtnOne();
                    }
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"模糊查询-{value}失败：{ex.Message}！");
                }
            }
        }

    }
}
