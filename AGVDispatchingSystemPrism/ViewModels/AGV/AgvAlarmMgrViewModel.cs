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
    /// 故障码管理页面（对应 agvalarminfo 表）。
    /// 维护 AGV 故障码与处理说明字典，调度与车载上报故障时按码查询显示。
    /// 打开页面即刷新列表；支持按故障码搜索、单元格编辑、新增/复制/删除（删除等沿用基类默认实现）。
    /// 左上角图标按钮：刷新(BtnOne)、复制(BtnTwo)、新增(BtnThree)、删除(BtnFour)；搜索框走 BtnEleven。
    /// </summary>
    public class AgvAlarmMgrViewModel : BaseViewModel<AgvAlarmInfo>
    {
        /// <summary>
        /// 构造函数：基类绑定命令后立即调用 BtnOne 加载全部故障码。
        /// </summary>
        public AgvAlarmMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }


        /// <summary>
        /// 刷新按钮(BtnOne)：重新从 agvalarminfo 查询全部故障码并刷新列表。
        /// </summary>
        public override void BtnOne()
        {

            try
            {
                Lists.Clear();
                var ls = GlobalValues.GetData().Query<AgvAlarmInfo>(); ;
                Lists.AddRange(ls);
                GrowlModel.Success($"刷新数据成功！");
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"刷新数据报错：{ex.Message}！");
            }

        }

        /// <summary>
        /// 搜索框(BtnEleven)：按故障码 alarmcode 精确查询；输入非数字时回退调用 BtnOne 全量刷新。
        /// </summary>
        public override void BtnEleven(object obj)
        {
            string value = $"{obj}";
            try
            {
                if (int.TryParse(value, out int result))
                {
                    Lists.Clear();
                    var querylists = GlobalValues.GetData().Query<AgvAlarmInfo>(x => x.alarmcode == result);
                    Lists.AddRange(querylists);
                    GrowlModel.Success($"模糊查询-{value}成功！");
                }
                else
                {
                    // 故障码为整数，非数字输入无法匹配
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
