using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Model;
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
    /// <summary>
    /// 硬件点位操作弹窗：在硬件/PLC 点位列表上双击某个点位后弹出，用于对单点位做手动写入（调试或强制置位）。
    /// 弹窗内显示所选点位信息，用户输入写入值后点确认，即通过对应 PLC 服务把值写到点位。
    /// </summary>
    public class HardwarePointDialogViewModel : BaseDialogModel
    {

        private bool isupdate { get; set; }
        private HardwarePointInfo hardwarepointinfo;

        /// <summary>
        /// 当前要操作的点位配置（由打开弹窗时传入）。
        /// </summary>
        public HardwarePointInfo HardwarePointInfo
        {
            get { return hardwarepointinfo; }
            set { hardwarepointinfo = value; RaisePropertyChanged(); }
        }

        /// <summary>
        /// 用户输入的写入值（字符串形式，交给 PLC 服务按点位类型转换）。
        /// </summary>
       public string WriteValue { get; set; }

        /// <summary>
        /// 弹窗"确认"按钮(Btn2)：校验修改权限后，找到点位所属 PLC 连接，把 WriteValue 写入该点位；成功后关闭弹窗。
        /// </summary>
        public override void btn2()
        {
            try
            {
              
                if (!GlobalValues.RollEntity.dataupdatemanagement) { GrowlModel.Warning("当前用户没有修改数据权限！"); return; }
                // 根据点位的 PLC 外键找到对应的 PLC 连接实例，找不到说明点位未绑定或 PLC 未启动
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

        /// <summary>
        /// 弹窗打开时：从参数 "Title" 取出要操作的点位配置赋给 HardwarePointInfo。
        /// </summary>
        public override void OnDialogOpened(IDialogParameters parameters)
        {
            string key = "Title";
            HardwarePointInfo =  parameters.GetValue<HardwarePointInfo>(key) ;
        }

    }
}
