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
    public class AGVDoorMgrViewModel : BaseViewModel<DoorStatusClass>
    {
      
        public AGVDoorMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }
        public override void BtnOne()
        {
            try
            {
                List<DoorStatusClass> DoorStatusClasses = new List<DoorStatusClass>();
                var lists = GlobalValues.GetData().Query<AgvAutomaticDoorInfo>(x=>x.openio>0);
                foreach (var list in lists)
                {
                    DoorStatusClass DoorStatusClass = new DoorStatusClass();
                    DoorStatusClass.devid = list.devid;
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
                hisls.Clear();
                hisls.AddRange(DoorStatusClasses);
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"刷新-失败：{ex.Message}！");
            }
        }

        public override void BtnEleven(object obj)
        {
            try
            {
                string value = $"{obj}";
                if (int.TryParse(value, out int result))
                {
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
