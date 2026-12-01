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
    /// PLC 连接配置 ViewModel（对应 HardwarePLCInfoView，"Hard-PLC管理"菜单）。
    /// 管理 HardwarePLCInfo：每台 PLC 的通讯参数。协议由 CommunicationType 决定（S7 / ModbusTcp /
    /// 三菱-MC / 基恩士-MC / 欧姆龙 FINS 等），不同类型的地址格式与读取方式不同。
    /// 刷新时同步重建 GlobalValues.PLCDevids 下拉缓存，供点位配置页选择所属 PLC。
    /// </summary>
    public class HardwarePLCInfoViewModel : BaseViewModel<HardwarePLCInfo>
    {
        /// <summary>
        /// 构造函数：注入服务后立即加载 PLC 列表。
        /// </summary>
        public HardwarePLCInfoViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }


        /// <summary>
        /// 按钮一：刷新。加载全部 PLC 配置，并重建 PLC 下拉缓存（首项为空项）。
        /// </summary>
        public override void BtnOne()
        {
            try
            {
                Lists.Clear();
                //点位配置页要用这份 PLC 下拉缓存，刷新时一并重建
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

        /// <summary>
        /// 按钮十一：按 PLC 编号(devid)模糊查询。
        /// </summary>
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
