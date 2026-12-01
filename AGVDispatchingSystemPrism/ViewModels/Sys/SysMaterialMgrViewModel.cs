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
    public class SysMaterialMgrViewModel : BaseViewModel<SysMaterialInfo>
    {
        public SysMaterialMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }

        public override void BtnFour()
        {
            try
            {
                if (base.List == null) { GrowlModel.Warning("请先选择删除的数据再点击删除按钮！"); return; }
                SysMaterialInfo sysMaterialInfo = base.List as SysMaterialInfo;
                var lists = GlobalValues.GetData().Query<AgvLocationInfo>(x => x.sysmaterialtype == sysMaterialInfo.sysmaterialtype);
                foreach (var list in lists)
                {
                    list.sysmaterialtype = null;
                }
                bool b = GlobalValues.GetData().Update<AgvLocationInfo>(lists);
                if (b)
                {
                    b = GlobalValues.GetData().Delete<SysMaterialInfo>(sysMaterialInfo);
                    if (b) GrowlModel.Success($"删除数据成功！");
                    else GrowlModel.Error($"删除数据失败！");
                }
                else
                {
                    GrowlModel.Error($"解绑信息失败！");
                }
                BtnOne();
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"删除数据报错：{ex.Message}！");
            }
        }
        public override void BtnOne()
        {
            try
            {
                Lists.Clear();
                GlobalValues.MaterialTypes.Clear();
                var list = GlobalValues.GetData().Query<SysMaterialInfo>();
                GlobalValues.MaterialTypes.Add(new Val_Des());
                foreach (var l in list)
                {
                    GlobalValues.MaterialTypes.Add(new Val_Des() { ID = l.id, Vals = l.sysmaterialtype, Description = l.sysmaterialname });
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
                var list = GlobalValues.GetData().Query<SysMaterialInfo>(x => x.sysmaterialtype.Contains(value));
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
