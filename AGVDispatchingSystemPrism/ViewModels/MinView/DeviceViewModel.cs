using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Models;
using Prism.Commands;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;

namespace AGVDispatchingSystemPrism.ViewModels
{
    /// <summary>
    /// 首页地图上的"设备"图元 ViewModel（对应 DeviceView），用于休息站与充电站。
    /// 显示设备编号/名称及占用状态（颜色由 BackgroundBrush 决定：占用/未占用两套配色），
    /// 并提供右键"释放 AGV"把占用该设备的车辆清空（仅改运行时模型，不写库）。
    /// </summary>
    public class DeviceViewModel:BaseMinViewModelTemplate
    {
        /// <summary>右键菜单"释放AGV"命令，把设备上的 AgvDevid 清零</summary>
        public DelegateCommand RemoveAGVIDCmd { get; set; }
        /// <summary>设备运行时模型，保存占用状态与占用车辆编号</summary>
        public DeviceModel DeviceModel { get; set; }
        private int station;
        /// <summary>设备所在站点号</summary>
        public int Station
        {
            get { return station; }
            set { station = value; RaisePropertyChanged(); }
        }
        private int agvDevid;
        /// <summary>当前占用该设备的 AGV 编号（外部绑定用）</summary>
        public int AgvDevid
        {
            get { return agvDevid; }
            set { agvDevid = value; RaisePropertyChanged(); }
        }
        private int agvdevid;
        /// <summary>占用该设备的 AGV 编号（与 AgvDevid 仅大小写不同，为历史遗留的重复属性，两者都需同步维护）</summary>
        public int Agvdevid
        {
            get { return agvdevid; }
            set { agvdevid = value; RaisePropertyChanged(); }
        }
        private string devicestatus = "未占用";
        /// <summary>占用状态文字，界面直接显示"已占用/未占用"</summary>
        public string DeviceStatus
        {
            get { return devicestatus; }
            set { devicestatus = value; RaisePropertyChanged(); }
        }
        private Brush backgroundbrush = ColorProcess.UnOccupyed;
        /// <summary>图元背景画刷，占用时为 Occupyed 配色、未占用时为 UnOccupyed 配色</summary>
        public Brush BackgroundBrush
        {
            get { return backgroundbrush; }
            set { backgroundbrush = value; RaisePropertyChanged(); }
        }

        /// <summary>
        /// 构造函数：绑定"释放AGV"命令。
        /// </summary>
        public DeviceViewModel()
        {
            RemoveAGVIDCmd = new DelegateCommand(RemoveAGVID);
        }

        /// <summary>
        /// 设置占用状态：true 时切换为占用配色并显示"已占用"，false 时恢复未占用配色。只写不读。
        /// </summary>
        public bool isOccupy
        {
            set
            {
                if (value)
                {
                    BackgroundBrush = ColorProcess.Occupyed;
                    DeviceStatus = "已占用";
                }
                else
                {
                    BackgroundBrush = ColorProcess.UnOccupyed;
                    DeviceStatus = "未占用";
                }
            }
        }

        /// <summary>
        /// 释放 AGV：把设备模型上的占用车辆编号清 0，设备回到未占用状态。
        /// </summary>
        private void RemoveAGVID()
        {
            try
            {
                DeviceModel.AgvDevid = 0;
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"释放失败：{ex.Message}!");
            }
        }
    }
}
