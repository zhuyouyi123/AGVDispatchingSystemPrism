using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Models;
using ImTools;
using Prism.Mvvm;
using Prism.Regions;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace AGVDispatchingSystemPrism.ViewModels
{
    public class HardwarePointDialogViewModel : BaseDialogModel
    {

        private bool isupdate { get; set; }
        private HardwarePointInfo hardwarepointinfo;

        public HardwarePointInfo HardwarePointInfo
        {
            get { return hardwarepointinfo; }
            set { hardwarepointinfo = value; RaisePropertyChanged(); }
        }

       public string WriteValue { get; set; }

        /// <summary>
        /// 用户登录验证
        /// </summary>
        public override void btn2()
        {
            try
            {
              
                if (!GlobalValues.RollEntity.dataupdatemanagement) { GrowlModel.Warning("当前用户没有修改数据权限！"); return; }
                var pLCParentServer = PLCServerModel.pLCParentServers.FirstOrDefault(x => x.hardwarePLCInfo.id == HardwarePointInfo.hardwareplcinfoid);
                if (pLCParentServer != null)
                {
                    pLCParentServer.WriteValue(HardwarePointInfo, WriteValue);
                }
                base.btn2();
            }
            catch(Exception ex)
            {
                GrowlModel.Error($"出现错误：{ex.Message}!");
            }
        }

        public override void OnDialogOpened(IDialogParameters parameters)
        {
            string key = "Title";
            HardwarePointInfo =  parameters.GetValue<HardwarePointInfo>(key) ;
        }

    }
}
