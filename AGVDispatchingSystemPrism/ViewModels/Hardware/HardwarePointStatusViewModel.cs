using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Model;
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
    /// PLC 点位实时值监视 ViewModel（对应 HardwarePointStatusView，"Hard-PLC点位状态"菜单）。
    /// 列表元素不是数据库实体，而是 HardwarePointResult（点位配置 + 本次读到的值 + 读取时间）。
    /// 每次刷新都逐点调用所属 PLC 对象实时读取，属于"轮询监视"页面；还提供向点位写值的入口。
    /// </summary>
    public class HardwarePointStatusViewModel : BaseViewModel<HardwarePointResult>
    {
        /// <summary>
        /// 构造函数：注入服务。此处不预加载列表，由用户点击刷新后再向 PLC 实时取值。
        /// </summary>
        public HardwarePointStatusViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            //BtnOne();
        }
        //public override void BtnOne()
        //{
        //    try
        //    {
        //        Lists.Clear();
        //        GrowlModel.Success($"刷新数据成功！");
        //    }
        //    catch (Exception ex)
        //    {
        //        GrowlModel.Error($"刷新数据报错：{ex.Message}！");
        //    }
        //}

        /// <summary>
        /// 按钮一：默认刷新查询。取出所有启用的点位，逐个找到其所属 PLC 对象并实时读取当前值。
        /// </summary>
        public override void BtnOne()
        {
            try
            {
                Lists.Clear();
                //只监视启用的点位，避免读无意义的地址
                var hps = GlobalValues.GetData().Query<HardwarePointInfo>(x => x.isenable); //20250101
                List<HardwarePointResult> querylists = new List<HardwarePointResult>();
                string time = StringProcess.NowTime;
                foreach (var hp in hps)
                {
                    HardwarePointResult hardwarePointResult = new HardwarePointResult();
                    hardwarePointResult.HardwarePointInfo = hp;
                    hardwarePointResult.updatetime = time;
                    //按点位归属的 PLC 主键在已建立的 PLC 连接对象里查找；找不到说明该 PLC 尚未连接
                    var pLCParentServer = PLCServerModel.pLCParentServers.FirstOrDefault(x => x.hardwarePLCInfo.id == hp.hardwareplcinfoid);
                    if (pLCParentServer == null)
                    {
                        hardwarePointResult.result = $"PLC未建立对象/PLC未连接-【{hp.hardwareplcinfoid}】";
                        continue;
                    }
                    pLCParentServer.ReadValue(hp, null, out object result);
                    hardwarePointResult.result = result;
                    querylists.Add(hardwarePointResult);
                }
                Lists.AddRange(querylists);
                GrowlModel.Success($"刷新成功！");
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"{ex.Message}！");
            }
        }


        /// <summary>
        /// 按钮三：向选中点位写入数据。弹出 HardwarePointDialog 让用户填写要写入的值。
        /// </summary>
        public override void BtnThree()
        {
            try
            {
                if (List == null) { GrowlModel.Info("请先选择修改的数据再点击修改按钮！"); return; }
                DialogParameters keys = new DialogParameters();
                //传点位配置本身（而非选中行），弹窗需要拿到地址与数据类型才能写
                keys.Add("Title", List.HardwarePointInfo);
                dialogService.ShowDialog("HardwarePointDialog", keys, callback =>
                {
                });
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"新增数据报错：{ex.Message}!");
            }
        }



        /// <summary>
        /// 按钮十一：按点位编号(devid)模糊查询，并同样实时读取命中点位的当前值。
        /// </summary>
        /// <param name="obj">搜索框输入的点位编号关键字</param>
        public override void BtnEleven(object obj)
        {
            try
            {
                Lists.Clear();
                string value = $"{obj}";
                var hps = GlobalValues.GetData().Query<HardwarePointInfo>(x => x.devid.Contains(value));
                List<HardwarePointResult> querylists = new List<HardwarePointResult>();
                string time = StringProcess.NowTime;
                foreach (var hp in hps)
                {
                    HardwarePointResult hardwarePointResult = new HardwarePointResult();
                    hardwarePointResult.HardwarePointInfo = hp;
                    hardwarePointResult.updatetime = time;
                    //同刷新逻辑：先找 PLC 连接对象，找不到则标记为未连接
                    var pLCParentServer = PLCServerModel.pLCParentServers.FirstOrDefault(x => x.hardwarePLCInfo.id == hp.hardwareplcinfoid);
                    if (pLCParentServer == null)
                    {
                        hardwarePointResult.result = $"PLC未建立对象-{hp.hardwareplcinfoid}";
                        continue;
                    }
                    pLCParentServer.ReadValue(hp, null, out object result);
                    hardwarePointResult.result = result;
                    querylists.Add(hardwarePointResult);
                }
                Lists.AddRange(querylists);
                GrowlModel.Success($"模糊查询-{obj}成功！");
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"模糊查询-{obj}失败：{ex.Message}！");
            }
        }
    }

    /// <summary>
    /// 点位监视表格的行模型：把"点位配置"与"本次读取结果"捆绑在一起，作为列表的数据源。
    /// </summary>
    public class HardwarePointResult
    {
        /// <summary>点位配置（所属 PLC、地址、数据类型等）</summary>
        public HardwarePointInfo HardwarePointInfo { get; set; }
        /// <summary>本次从 PLC 读到的值；未连接时为提示文字</summary>
        public object result { get; set; }
        /// <summary>读取时间（yyyy/M/d H:mm:ss 之类的字符串）</summary>
        public string updatetime { get; set; }
    }
}
