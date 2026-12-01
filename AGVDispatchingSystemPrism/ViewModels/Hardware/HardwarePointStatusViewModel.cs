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
    public class HardwarePointStatusViewModel : BaseViewModel<HardwarePointResult>
    {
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
        /// 默认刷新查询 20241223
        /// </summary>
        public override void BtnOne()
        {
            try
            {
                Lists.Clear();
                var hps = GlobalValues.GetData().Query<HardwarePointInfo>(x => x.isenable); //20250101
                List<HardwarePointResult> querylists = new List<HardwarePointResult>();
                string time = StringProcess.NowTime;
                foreach (var hp in hps)
                {
                    HardwarePointResult hardwarePointResult = new HardwarePointResult();
                    hardwarePointResult.HardwarePointInfo = hp;
                    hardwarePointResult.updatetime = time;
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
        /// 写入数据
        /// </summary>
        public override void BtnThree()
        {
            try
            {
                if (List == null) { GrowlModel.Info("请先选择修改的数据再点击修改按钮！"); return; }
                DialogParameters keys = new DialogParameters();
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
        /// 模糊查询
        /// </summary>
        /// <param name="obj"></param>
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

    public class HardwarePointResult
    {
        public HardwarePointInfo HardwarePointInfo { get; set; }
        public object result { get; set; }
        public string updatetime { get; set; }
    }
}
