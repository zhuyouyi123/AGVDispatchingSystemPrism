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
    /// AGV 车辆管理页面（对应 agvinfo 表）。
    /// 维护车辆编号、车型、IP、地图类型等基础档案，是调度系统识别每台车的前提。
    /// 打开页面即刷新列表并重建 GlobalValues.AGVList 车辆下拉源；支持按车辆编号搜索、单元格编辑、新增/复制/删除（删除沿用基类）。
    /// 左上角图标按钮：刷新(BtnOne)、复制(BtnTwo)、新增(BtnThree)、删除(BtnFour)；搜索框走 BtnEleven。
    /// </summary>
    public class AGVMgrViewModel : BaseViewModel<AgvInfo>
    {
        /// <summary>
        /// 构造函数：基类绑定命令后立即调用 BtnOne 加载全部车辆档案。
        /// </summary>
        public AGVMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }

        /// <summary>
        /// 刷新按钮(BtnOne)：重新查询 agvinfo 填充列表，并重建 GlobalValues.AGVList 下拉数据源（值为车辆编号）。
        /// </summary>
        public override void BtnOne()
        {
            lock ("BtnOne")
            {
                try
                {
                    Lists.Clear();
                    GlobalValues.AGVList.Clear();
                    var ls = GlobalValues.GetData().Query<AgvInfo>();
                    // 下拉项 ID 用主键，Val/Description 都用车辆编号，便于其他页面按编号选择车辆
                    foreach (var item in ls)
                    {
                        GlobalValues.AGVList.Add(new Val_Des() { ID = item.id, Val = item.devid, Description = $"{item.devid}" });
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

        /// <summary>
        /// 搜索框(BtnEleven)：按车辆编号精确查询；输入非数字时回退调用 BtnOne 全量刷新。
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
                        var querylists = GlobalValues.GetData().Query<AgvInfo>(x => x.devid == result);
                        Lists.AddRange(querylists);
                        GrowlModel.Success($"模糊查询-{value}成功！");
                    }
                    else
                    {
                        // 车辆编号为整数，非数字输入无法匹配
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
