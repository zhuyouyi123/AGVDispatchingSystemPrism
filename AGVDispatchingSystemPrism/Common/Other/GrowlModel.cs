using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Common
{
    /// <summary>
    /// 全局气泡提示封装。
    /// 基于 HandyControl 的 Growl 控件，在界面右下角弹出成功/信息/警告/错误气泡，
    /// 全项目统一用它给操作者反馈结果（避免每个页面各自 MessageBox）。
    /// 内部 try/catch 吞掉异常：提示失败不应影响业务流程。
    /// </summary>
    public class GrowlModel
    {
        /// <summary>
        /// 弹出成功提示（绿色）。
        /// </summary>
        /// <param name="msg">提示内容</param>
        public static void Success(string msg)
        {
            try
            {
                HandyControl.Controls.Growl.Success(msg);
            }
            catch (Exception ex)
            {

            }
        }

        /// <summary>
        /// 弹出信息提示（蓝色）。
        /// </summary>
        /// <param name="msg">提示内容</param>
        public static void Info(string msg)
        {
            try
            {
                HandyControl.Controls.Growl.Info(msg);
            }
            catch (Exception ex)
            {

            }
        }

        /// <summary>
        /// 弹出警告提示（橙色）。
        /// </summary>
        /// <param name="msg">提示内容</param>
        public static void Warning(string msg)
        {
            try
            {
                HandyControl.Controls.Growl.Warning(msg);
            }
            catch (Exception ex)
            {

            }
        }

        /// <summary>
        /// 弹出错误提示（红色）。
        /// </summary>
        /// <param name="msg">提示内容</param>
        public static void Error(string msg)
        {
            try
            {
                HandyControl.Controls.Growl.Error(msg);
            }
            catch (Exception ex)
            {

            }
        }

        /// <summary>
        /// 弹出确认气泡（带"确定/取消"），由用户选择后回调 action 执行后续逻辑。
        /// </summary>
        /// <param name="msg">询问内容</param>
        /// <param name="action">用户确认后执行的回调，返回 bool</param>
        public static void Ask(string msg, Func<bool> action)
        {
            try
            {
                HandyControl.Controls.Growl.Ask(msg, isConfirmed => action());
            }
            catch (Exception ex)
            {

            }
        }

    }
}
