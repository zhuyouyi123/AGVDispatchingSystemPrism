using AGVDispatchingSystemPrism.Common;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.ViewModels
{

    /// <summary>
    /// 通用消息确认弹窗：被各管理页面的"删除/清空/下发"等危险操作调用（ShowDialog("PopUpDialog", ...)）。
    /// 通过参数 PromptText 显示提示内容、Title 显示标题；用户点确认返回 OK，调用方再执行真正业务；点取消返回 No。
    /// </summary>
    public class PopUpDialogViewModel : BaseDialogModel
    {

        #region 属性

        private string _promptText = "请确认是否执行此操作？";

        /// <summary>
        /// 弹窗提示文本
        /// </summary>
        public string PromptText
        {
            get => _promptText;
            set { _promptText = value; RaisePropertyChanged(); }
        }

        private string _title = "消息提示";
        /// <summary>
        /// 弹窗标题
        /// </summary>
        public new string Title
        {
            get => _title;
            set { _title = value; RaisePropertyChanged(); }
        }

        #endregion

        #region 构造函数

        public PopUpDialogViewModel()
        {
            // 初始化弹窗默认标题
            Title = "消息提示";
        }

        #endregion

        #region 重写基类方法

        /// <summary>
        /// 重写弹窗打开时的参数接收方法
        /// </summary>
        /// <param name="parameters">弹窗参数</param>
        public override void OnDialogOpened(IDialogParameters parameters)
        {
            base.OnDialogOpened(parameters);

            // 接收外部传递的提示文本
            if (parameters.ContainsKey("PromptText"))
            {
                PromptText = parameters.GetValue<string>("PromptText");
            }

            // 接收外部传递的弹窗标题
            if (parameters.ContainsKey("Title"))
            {
                Title = parameters.GetValue<string>("Title");
            }
        }

        /// <summary>
        /// 重写取消按钮：关闭弹窗并返回 ButtonResult.No，调用方据此判定用户放弃操作。
        /// </summary>
        public override void btn1()
        {
            base.btn1(); 
        }

        /// <summary>
        /// 重写确认按钮：关闭弹窗并返回 ButtonResult.OK，调用方在回调中执行实际的增删改。
        /// </summary>
        public override void btn2()
        {
            base.btn2(); 
        }

        /// <summary>
        /// 第三个按钮：本通用提示弹窗不使用，留空不做任何处理。
        /// </summary>
        public override void btn3()
        {

        }

        #endregion

    }
}
