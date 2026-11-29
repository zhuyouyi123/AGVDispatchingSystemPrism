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
    /// 消息确认弹窗ViewModel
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
        /// 重写取消按钮命令
        /// </summary>
        public override void btn1()
        {
            base.btn1(); 
        }

        /// <summary>
        /// 重写确认按钮命令
        /// </summary>
        public override void btn2()
        {
            base.btn2(); 
        }

        /// <summary>
        /// 重写第三个按钮命令
        /// </summary>
        public override void btn3()
        {

        }

        #endregion

    }
}
