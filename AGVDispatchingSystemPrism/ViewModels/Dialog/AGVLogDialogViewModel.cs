using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Models;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.ViewModels
{
    /// <summary>
    /// 单车运行日志弹窗：在地图上点击某台 AGV 图标后弹出，展示该车的实时状态快照与最近运行日志。
    /// 上半部分 StateMsg 为按车型拼接的状态文本（升降车看顶升/托盘检测，滚筒车看光电/门/充电推杆等）；
    /// 下半部分 Logs 为该车最近若干条日志（由新到旧）。
    /// </summary>
    public class AGVLogDialogViewModel : BaseDialogModel
    {
        private AGVModel agvmodel;
        private string stateMsg;

        /// <summary>
        /// 车辆状态快照文本（多行，供界面 TextBlock 显示）。
        /// </summary>
        public string StateMsg
        {
            get { return stateMsg; }
            set { stateMsg = value; RaisePropertyChanged(); }
        }
        private List<string> logs;
        /// <summary>
        /// 车辆最近日志集合（已按时间倒序，最新在最前）。
        /// </summary>
        public List<string> Logs
        {
            get { return logs; }
            set { logs = value; RaisePropertyChanged(); }
        }

        /// <summary>
        /// 弹窗"刷新"按钮(Btn2)：重新生成状态快照，并把该车日志缓存 ReserveLogs 复制后反转（由新到旧）显示。
        /// </summary>
        public override void btn2()
        {
            //StateMsg = DisplayLog();
            //Logs = agvmodel?.logclass.ReserveLogs;

            StateMsg = DisplayLog();
            // 拷贝一份再反转，避免直接改动原日志缓存顺序
            var lists = agvmodel?.logclass.ReserveLogs.ToList();
            lists.Reverse();
            Logs = lists;
        }
        /// <summary>
        /// 弹窗打开时：从参数 "Title" 取出要查看的 AGVModel，并立即刷新一次状态与日志。
        /// </summary>
        public override void OnDialogOpened(IDialogParameters parameters)
        {
            string key = "Title";
            agvmodel = parameters.GetValue<AGVModel>(key);
            btn2();
        }


        /// <summary>
        /// 按当前车型拼接状态文本：公共项为任务/电量/导航/站点/任务起终点；
        /// 升降车追加扇形雷达、托盘检测、顶升高度与状态；滚筒车追加左右光电、门到位、充电推杆与手自动状态等 PLC 读数。
        /// </summary>
        private string DisplayLog()
        {
            StringBuilder sp = new StringBuilder();
            sp.AppendLine($"搜索停止【{agvmodel?.AGVTask?.IsCompleted}】");
            sp.AppendLine($"AGV编号【{agvmodel?.agvinfo?.devid}】");
            sp.AppendLine($"AGV电量【{agvmodel?.AGVStateServer?.BatteryPower}%】");

            sp.AppendLine($"导航状态【{agvmodel?.AGVStateServer?.AGVNavigatingState}】");
            sp.AppendLine($"AGV所在站点【{agvmodel?.AGVStateServer?.AGVCurrentStation}】");

            sp.AppendLine($"任务号【{agvmodel?.TaskInfo?.taskid}】");
            sp.AppendLine($"起点【{agvmodel?.TaskInfo?.devidget}】终点【{agvmodel?.TaskInfo?.devidput}】");
            sp.AppendLine($"------------------------------------------");

            // 按车型追加各自特有的传感器/机构状态
            if (agvmodel?.agvinfo.agvtype == (int)AGVTypeEnum.LiftAGV)
            {
                sp.AppendLine($"扇形雷达DI_3【{agvmodel?.AGVStateServer?.BReadOnly_DI_3}】");
                sp.AppendLine($"托盘检测DI_5【{agvmodel?.AGVStateServer?.BReadOnly_DI_5}】托盘检测DI_6【{agvmodel?.AGVStateServer?.BReadOnly_DI_6}】");
                sp.AppendLine($"顶升高度【{agvmodel?.AGVStateServer.JackingHeight_Realtime}mm】");
                sp.AppendLine($"顶升状态【{agvmodel?.AGVStateServer?.JackingState}】");
            }
            else if (agvmodel?.agvinfo.agvtype == (int)AGVTypeEnum.RollerAGV)
            {
                sp.AppendLine($"右光电1【{agvmodel?.AGVStateServer?.ReadWrite115_bit9}】右光电2【{agvmodel?.AGVStateServer?.ReadWrite115_bit10}】右光电3【{agvmodel?.AGVStateServer?.ReadWrite115_bit11}】右光电4【{agvmodel?.AGVStateServer?.ReadWrite115_bit12}】");
                sp.AppendLine($"左光电1【{agvmodel?.AGVStateServer?.ReadWrite115_bit13}】左光电2【{agvmodel?.AGVStateServer?.ReadWrite115_bit14}】左光电3【{agvmodel?.AGVStateServer?.ReadWrite115_bit15}】左光电4【{agvmodel?.AGVStateServer?.ReadWrite115_bit16}】");
                sp.AppendLine($"按钮DI_0【{agvmodel?.AGVStateServer?.BReadOnly_DI_0}】");
                sp.AppendLine($"Start_写入agv准备进料/出料【{agvmodel?.AGVStateServer?.BReadOnly109}】");
       
                sp.AppendLine($"Start_写入左进数量【{agvmodel?.AGVStateServer?.ReadWrite119}】写入右进数量【{agvmodel?.AGVStateServer?.ReadWrite120}】");
                sp.AppendLine($"------------------------------------------");
                sp.AppendLine($"1_读左辊可进料【{agvmodel?.AGVStateServer?.BReadOnly119}】");
                sp.AppendLine($"2_写入左辊对接设备可以出料【{agvmodel?.AGVStateServer?.BReadOnly110}】");
                sp.AppendLine($"3_读左辊,单卷进料完成【{agvmodel?.AGVStateServer?.BReadOnly121}】");
                sp.AppendLine($"End写入左辊对接设备_所有_出料完成【{agvmodel?.AGVStateServer?.BReadOnly112}】");
                sp.AppendLine($" ");
                sp.AppendLine($"1_读右辊可进料【{agvmodel?.AGVStateServer?.BReadOnly120}】");
                sp.AppendLine($"2_写入右辊对接设备可以出料【{agvmodel?.AGVStateServer?.BReadOnly111}】");
                sp.AppendLine($"3_读右辊,单卷进料完成【{agvmodel?.AGVStateServer?.BReadOnly122}】");
                sp.AppendLine($"End写入右辊对接设备_所有_出料完成【{agvmodel?.AGVStateServer?.BReadOnly113}】");

                sp.AppendLine($"------------------------------------------");
                sp.AppendLine($"1_读左辊可出料【{agvmodel?.AGVStateServer?.BReadOnly123}】");
                sp.AppendLine($"2_写入左辊对接设备可以进料【{agvmodel?.AGVStateServer?.BReadOnly114}】");
                sp.AppendLine($"3_读左辊,所有卷出料完毕【{agvmodel?.AGVStateServer?.BReadOnly125}】");
                sp.AppendLine($"End写入左辊对接设备进料完成【{agvmodel?.AGVStateServer?.BReadOnly116}】");
                sp.AppendLine($"");
                sp.AppendLine($"1_读右辊可出料【{agvmodel?.AGVStateServer?.BReadOnly124}】");
                sp.AppendLine($"2_写入右辊对接设备可以进料【{agvmodel?.AGVStateServer?.BReadOnly115}】");
                sp.AppendLine($"3_读右辊,所有卷出料完毕【{agvmodel?.AGVStateServer?.BReadOnly126}】");
                sp.AppendLine($"End写入右辊对接设备进料完成【{agvmodel?.AGVStateServer?.BReadOnly117}】");
                sp.AppendLine($"------------------------------------------");
                sp.AppendLine($"进出料状态【0无状态/1出料or进料中/2进料完成or出料完成】-【{agvmodel?.AGVStateServer?.ReadWrite114}】");

                sp.AppendLine($"------------------------------------------");
                sp.AppendLine($"左门开到位【{agvmodel?.AGVStateServer?.ReadWrite115_bit1}】左门关到位【{agvmodel?.AGVStateServer?.ReadWrite115_bit2}】");
                sp.AppendLine($"右门开到位【{agvmodel?.AGVStateServer?.ReadWrite115_bit3}】右门关到位【{agvmodel?.AGVStateServer?.ReadWrite115_bit4}】");
                sp.AppendLine($"中门开到位【{agvmodel?.AGVStateServer?.ReadWrite115_bit5}】中门关到位【{agvmodel?.AGVStateServer?.ReadWrite115_bit6}】");
                sp.AppendLine($"动作【1开左门/2开右门/3开中门/4关左门/5关右门/6关中门/7关所有门且升阻挡】");
                sp.AppendLine($"PLC动作【{agvmodel?.AGVStateServer?.ReadWrite123}】");
                sp.AppendLine($"------------------------------------------");
                sp.AppendLine($"充电伸到位【{agvmodel?.AGVStateServer?.ReadWrite115_bit7}】缩到位【{agvmodel?.AGVStateServer?.ReadWrite115_bit8}】");
                sp.AppendLine($"PLC充电推杆【1伸/2缩】【{agvmodel?.AGVStateServer?.ReadWrite122}】");
                sp.AppendLine($"------------------------------------------");

                sp.AppendLine($"【1手动2故障3自动】");
                sp.AppendLine($"PLC手自动状态【{agvmodel?.AGVStateServer?.ReadWrite110}】");
            }
            string str = sp.ToString();
            return str;
        }
    }
}
