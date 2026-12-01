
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
    /// <summary>
    /// PLC 点位配置 ViewModel（对应 HardwarePointInfoView，"Hard-PLC点位"菜单）。
    /// 管理 HardwarePointInfo：每个点位的归属 PLC(hardwareplcinfoid)、地址、数据类型(PLCDataType：Bool/Word 等)。
    /// 列表加载沿用基类 BtnOne（无需重写），本页只额外提供点位编号模糊查询。
    /// </summary>
    public class HardwarePointInfoViewModel : BaseViewModel<HardwarePointInfo>
    {
        /// <summary>
        /// 构造函数：注入服务后立即加载点位列表。
        /// </summary>
        public HardwarePointInfoViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }

        /// <summary>
        /// 按钮十一：按点位编号(devid)模糊查询。
        /// </summary>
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
