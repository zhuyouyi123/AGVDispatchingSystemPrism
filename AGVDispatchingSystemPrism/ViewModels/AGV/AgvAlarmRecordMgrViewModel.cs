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
    /// 故障记录查询页面（对应 agvalarmrecordinfo 表）。
    /// 用于追溯 AGV 历史故障：默认只加载最近若干条（条数由系统参数 ShowNumber 控制，按 id 倒序），避免数据量过大。
    /// 打开页面即刷新；支持按设备编号搜索；页面以查询为主，删除等操作沿用基类默认实现。
    /// 左上角图标按钮：刷新(BtnOne)、复制(BtnTwo)、新增(BtnThree)、删除(BtnFour)；搜索框走 BtnEleven。
    /// </summary>
    public class AgvAlarmRecordMgrViewModel : BaseViewModel<AgvAlarmRecordInfo>
    {
        /// <summary>
        /// 构造函数：基类绑定命令后立即调用 BtnOne 加载最近的故障记录。
        /// </summary>
        public AgvAlarmRecordMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }

        /// <summary>
        /// 刷新按钮(BtnOne)：按 id 倒序取最近 GetSetting().ShowNumber 条故障记录填充列表（只查最近记录以控制加载量）。
        /// </summary>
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

        /// <summary>
        /// 搜索框(BtnEleven)：按 AGV 设备编号 devid 精确查询该车全部故障记录；输入非数字时回退调用 BtnOne。
        /// </summary>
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
                    // 设备编号为整数，非数字输入无法匹配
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

