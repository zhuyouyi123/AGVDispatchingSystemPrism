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
    public class SysAddressMgrViewModel : BaseViewModel<SysAddressInfo>
    {
        public SysAddressMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }

        public override void BtnOne()
        {
            lock ("BtnOne")
            {
                try
                {
                    Lists.Clear();
                    foreach (var list in GlobalValues.InterfaceEnumList)
                    {
                        AddSysAddressInfo(list);
                    }
                    var lists =GlobalValues.GetData().Query<SysAddressInfo>();
                    Lists.AddRange(lists);
                    GrowlModel.Success($"刷新数据成功！");
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"刷新数据报错：{ex.Message}！");
                }
            }
        }


        private void AddSysAddressInfo(Val_Des val_Des)
        {
            SysAddressInfo sysAddressInfo = GlobalValues.GetData().FirstOrDefault<SysAddressInfo>(x => x.addresstype == val_Des.Val);
            if (sysAddressInfo == null)
            {
                sysAddressInfo = new SysAddressInfo()
                {
                    addresstype = val_Des.Val,
                    remark = val_Des.Description,
                };
                GlobalValues.GetData().Insert<SysAddressInfo>(sysAddressInfo);
            }
        }
    }
}
