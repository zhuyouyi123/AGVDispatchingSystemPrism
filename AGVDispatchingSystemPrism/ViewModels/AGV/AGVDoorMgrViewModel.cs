using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Models;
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
    /// 自动门实时状态监控页面（读取 agvautomaticdoorinfo 中已配置开门点位 openio>0 的门）。
    /// 逐门读取 PLC 点位，展示通讯是否正常、系统是否请求开门、开门是否到位；页面只读。
    /// 刷新(BtnOne) 重新采集实时状态，搜索框(BtnEleven) 在本次快照中按门设备编号过滤。
    /// </summary>
    public class AGVDoorMgrViewModel : BaseViewModel<DoorStatusClass>
    {
      
        /// <summary>
        /// 构造函数：基类绑定命令后立即调用 BtnOne 采集一次自动门实时状态。
        /// </summary>
        public AGVDoorMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }
        /// <summary>
        /// 刷新按钮(BtnOne)：查询配置了开门点位(openio>0)的自动门，读取"开门"与"开门到位"两路信号
        /// 并检测通讯状态，结果写入界面列表 Lists 与快照 hisls（供搜索使用）。
        /// </summary>
        public override void BtnOne()
        {
            try
            {
                List<DoorStatusClass> DoorStatusClasses = new List<DoorStatusClass>();
                // 只监控已配置开门点位的门，未配置点位的记录无法读取状态
                var lists = GlobalValues.GetData().Query<AgvAutomaticDoorInfo>(x=>x.openio>0);
                foreach (var list in lists)
                {
                    DoorStatusClass DoorStatusClass = new DoorStatusClass();
                    DoorStatusClass.devid = list.devid;
                    // openio 兼作通讯检测点与开门请求点位
                    bool isdoconnect = GlobalValues.IsConnected(list.openio);
                    DoorStatusClass.isconnect = isdoconnect == true ? "正常" : "通讯异常";
                    bool? isopen = GlobalValues.ProcessPoint(list.openio, ReadOrWriteType.Read, true, out object v1);
                    DoorStatusClass.isopen = isopen == true ? "系统请求开门" : "_";
                    bool? isopendoor = GlobalValues.ProcessPoint(list.opendi, ReadOrWriteType.Read, true, out object v2);
                    DoorStatusClass.isopendoor = isopendoor == true ? "开门已到位" : "";
                    DoorStatusClasses.Add(DoorStatusClass);
                }
                Lists.Clear();
                Lists.AddRange(DoorStatusClasses);
                // 保存快照，搜索时本地过滤，避免重复读 PLC
                hisls.Clear();
                hisls.AddRange(DoorStatusClasses);
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"刷新-失败：{ex.Message}！");
            }
        }

        /// <summary>
        /// 搜索框(BtnEleven)：在快照 hisls 中按门设备编号精确匹配过滤；输入非数字时不做处理。
        /// </summary>
        public override void BtnEleven(object obj)
        {
            try
            {
                string value = $"{obj}";
                if (int.TryParse(value, out int result))
                {
                    // 按设备编号精确匹配（不做模糊匹配）
                    var querylists = hisls.Where(x => x.devid==result);
                    Lists.Clear();
                    Lists.AddRange(querylists);
                    GrowlModel.Success($"模糊查询-{obj}成功！");
                }
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"模糊查询-{obj}失败：{ex.Message}！");
            }
        }
    }

    /// <summary>
    /// 自动门行视图模型：把一道门的通讯状态、开门请求与开门到位信号转换为界面文案。
    /// </summary>
    public class DoorStatusClass
    {
        /// <summary>
        /// 设备编号
        /// </summary>
        public int devid { get; set; }
        /// <summary>
        /// 是否连接
        /// </summary>
        public string isconnect { get; set; }
        /// <summary>
        /// 开门点位
        /// </summary>
        public string isopen { get; set; }
        /// <summary>
        /// 开门到位点位
        /// </summary>
        public string isopendoor { get; set; }
      
       
    }
}
