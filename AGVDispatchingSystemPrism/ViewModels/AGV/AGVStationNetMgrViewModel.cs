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
    /// 站间路线管理页面（对应 agvstationnetinfo 表）。
    /// 维护站点之间的可达关系（起点站 station0 → 终点站 station1），是 AGV 寻路与地图导入生成路线的基础数据。
    /// 打开页面即刷新列表（沿用基类全量查询）；支持按起点站编号搜索、单元格编辑、新增/复制/删除。
    /// 左上角图标按钮：刷新(BtnOne)、复制(BtnTwo)、新增(BtnThree)、删除(BtnFour)；搜索框走 BtnEleven。
    /// </summary>
    public class AGVStationNetMgrViewModel : BaseViewModel<AgvStationNetInfo>
    {
        /// <summary>
        /// 构造函数：基类绑定命令后立即调用基类 BtnOne 加载全部站间路线。
        /// </summary>
        public AGVStationNetMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }


        /// <summary>
        /// 搜索框(BtnEleven)：按起点站编号 station0 精确查询该站的全部出边路线；输入非数字时回退调用 BtnOne。
        /// </summary>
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
                        var querylists = GlobalValues.GetData().Query<AgvStationNetInfo>(x => x.station0 == result);
                        Lists.AddRange(querylists);
                        GrowlModel.Success($"模糊查询-{value}成功！");
                    }
                    else
                    {
                        // 站点编号为整数，非数字输入无法匹配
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
