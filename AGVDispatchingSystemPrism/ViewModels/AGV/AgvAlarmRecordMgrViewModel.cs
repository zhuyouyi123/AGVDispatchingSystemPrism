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
    public class AgvAlarmRecordMgrViewModel : BaseViewModel<AgvAlarmRecordInfo>
    {
        public AgvAlarmRecordMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }

        public override void BtnOne()
        {
            try
            {
                Lists.Clear();
                var ls = GlobalValues.GetData().QueryByDescendingTake<AgvAlarmRecordInfo, int>(x => x.id, GlobalValues.GetSetting().ShowNumber);
                Lists.AddRange(ls);
                GrowlModel.Success($"刷新数据成功！");
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"刷新数据报错：{ex.Message}！");
            }

        }

        public override void BtnEleven(object obj)
        {
            string value = $"{obj}";
            try
            {
                if (int.TryParse(value, out int result))
                {
                    Lists.Clear();
                    var querylists = GlobalValues.GetData().Query<AgvAlarmRecordInfo>(x => x.devid == result);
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

