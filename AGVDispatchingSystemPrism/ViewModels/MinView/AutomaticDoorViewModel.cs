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

namespace AGVDispatchingSystemPrism.ViewModels
{
    /// <summary>
    /// 首页地图上的"自动门"图元 ViewModel（对应 AutomaticDoorView）。
    /// 显示一扇自动门及其开关状态配色，提供手动开门/关门指令；真正的开门/关门协议由 AutomaticDoorModel 完成。
    /// </summary>
    public class AutomaticDoorViewModel : BaseMinViewModelTemplate
    {
        /// <summary>该门对应的数据库配置（编号、备注等），来自 AgvAutomaticDoorInfo</summary>
        public AgvAutomaticDoorInfo agvAutomaticDoorInfo { get; set; }

        /// <summary>该门的运行时模型，负责与 PLC 交互完成实际开关门</summary>
        public AutomaticDoorModel automaticDoorModel { get; set; }

        /// <summary>开门的菜单命令</summary>
        public DelegateCommand OpenCommand { get; set; }
        /// <summary>关门的菜单命令</summary>
        public DelegateCommand CloseCommand { get; set; }

        /// <summary>
        /// 构造函数：把开门/关门命令绑定到对应处理方法。
        /// </summary>
        /// <param name="dialogService">弹窗服务（此处未使用，由基类模板统一构造签名）</param>
        public AutomaticDoorViewModel(IDialogService dialogService)
        {
            OpenCommand = new DelegateCommand(Open);
            CloseCommand = new DelegateCommand(Close);
        }


        /// <summary>
        /// 开门：调用门模型执行开门动作，并按返回结果提示成功/失败。
        /// </summary>
        private void Open()
        {
            bool b = automaticDoorModel.OpenDoor();

            if (b)
            {
                GrowlModel.Info($"开门成功！");
            }
            else
            {
                GrowlModel.Info($"开门失败！");
            }
        }

        /// <summary>
        /// 关门：调用门模型执行关门动作，并按返回结果提示成功/失败。
        /// </summary>
        private void Close()
        {
            bool b = automaticDoorModel.CloseDoor();
            if (b)
            {
                GrowlModel.Info($"关门成功！");
            }
            else
            {
                GrowlModel.Info($"关门失败！");
            }
        }
    }
}
