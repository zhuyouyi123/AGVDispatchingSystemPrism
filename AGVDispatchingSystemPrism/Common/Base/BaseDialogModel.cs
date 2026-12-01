using ImTools;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Common
{
    /// <summary>
    /// 弹窗 ViewModel 基类。
    /// 实现 Prism 的 IDialogAware，供项目内所有对话框继承：统一提供标题、三个按钮命令
    /// （btn1=取消/返回失败，btn2=确定/返回成功，btn3=页面特有的第三个操作）以及关闭回调。
    /// </summary>
    public class BaseDialogModel : BindableBase, IDialogAware
    {
        /// <summary>弹窗标题</summary>
        public string Title { get; set; }

        /// <summary>请求关闭弹窗的事件，由 Prism 弹窗服务订阅，触发时把 DialogResult 回传给调用方</summary>
        public event Action<IDialogResult> RequestClose;

        /// <summary>按钮一：取消（返回 No）</summary>
        public DelegateCommand btn1Command { get; set; }
        /// <summary>按钮二：确定（返回 OK）</summary>
        public DelegateCommand btn2Command { get; set; }
        /// <summary>按钮三：页面特有的第三个操作，基类空实现</summary>
        public DelegateCommand btn3Command { get; set; }

        /// <summary>构造函数：把三个按钮命令绑定到对应方法</summary>
        public BaseDialogModel() 
        {
            btn1Command = new DelegateCommand(btn1);
            btn2Command = new DelegateCommand(btn2);
            btn3Command = new DelegateCommand(btn3);
        }
        /// <summary>
        /// 按钮三：第三个操作钩子，基类空实现，子类按需重写。
        /// </summary>
        public virtual void btn3()
        {

        }
        /// <summary>
        /// 返回失败：以 ButtonResult.No 关闭弹窗，调用方据此判定为取消。
        /// </summary>
        public virtual void btn1()
        {
            RequestClose?.Invoke(new DialogResult(ButtonResult.No));
        }
        /// <summary>
        /// 返回成功：以 ButtonResult.OK 关闭弹窗，调用方据此判定为确认。
        /// </summary>
        public virtual void btn2()
        {
            RequestClose?.Invoke(new DialogResult(ButtonResult.OK));
        }

      

        /// <summary>
        /// 是否允许关闭弹窗，默认允许；子类可重写做"未保存确认"等拦截。
        /// </summary>
        /// <returns>true 表示允许关闭</returns>
        public virtual bool CanCloseDialog()
        {
            return true;
        }

        /// <summary>
        /// 弹窗关闭后的回调，基类无额外处理。
        /// </summary>
        public virtual void OnDialogClosed()
        {
            
        }

        /// <summary>
        /// 弹窗打开时的回调，可通过 parameters 接收调用方传入的参数，基类无额外处理。
        /// </summary>
        /// <param name="parameters">调用方传入的弹窗参数</param>
        public virtual void OnDialogOpened(IDialogParameters parameters)
        {
          
        }
    }
}
