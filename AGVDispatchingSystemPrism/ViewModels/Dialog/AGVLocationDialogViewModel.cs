using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Models;
using ImTools;
using Prism.Mvvm;
using Prism.Regions;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace AGVDispatchingSystemPrism.ViewModels
{
    public class AGVLocationDialogViewModel : BaseDialogModel
    {

        private ObservableCollection<HardwarePointInfo> ls;
        public ObservableCollection<HardwarePointInfo> Lists
        {
            get { return ls; }
            set { ls = value; RaisePropertyChanged(); }
        }

        private HardwarePointInfo l;
        public HardwarePointInfo List
        {
            get { return l; }
            set { l = value; RaisePropertyChanged(); }
        }
        private AgvLocationInfo agvlocationinfo;
        public AgvLocationInfo AgvLocationInfo
        {
            get { return agvlocationinfo; }
            set { agvlocationinfo = value; RaisePropertyChanged(); }
        }
        public override void OnDialogOpened(IDialogParameters parameters)
        {
            string key = "Title";
            AgvLocationInfo = parameters.GetValue<AgvLocationInfo>(key);
            Lists = new ObservableCollection<HardwarePointInfo>();
            btn2();
        }
        /// <summary>
        /// 刷新
        /// </summary>
        public override void btn2()
        {

            try
            {
                Lists.Clear();
                var points = GlobalValues.GetPoints(AgvLocationInfo);
                if (points != null)
                {
                    List<HardwarePointInfo> hardwarePointInfos = new List<HardwarePointInfo>();
                    foreach (var point in points)
                    {
                        var h = GlobalValues.GetData().FirstOrDefault<HardwarePointInfo>(x => x.id == point);
                        if (h == null) continue;
                        hardwarePointInfos.Add(h);
                    }
                    Lists.AddRange(hardwarePointInfos);
                }
                GrowlModel.Success($"刷新数据成功！");
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"刷新数据失败：{ex.Message}！");
            }
        }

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
        /// <summary>
        /// 单元格更新
        /// </summary>
        public void DataGrid_CellEditEnding()
        {
            try
            {
                if (!GlobalValues.RollEntity.dataupdatemanagement) { GrowlModel.Warning("当前用户没有修改数据权限！"); return; }
                if (List == null) return;
                bool b = GlobalValues.GetData().Update<HardwarePointInfo>(List);
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"单元格修改报错：{ex.Message}!");
            }
        }
    }
}
