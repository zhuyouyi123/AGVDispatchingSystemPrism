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
    public class BaseDialogModel : BindableBase, IDialogAware
    {
        public string Title { get; set; }

        public event Action<IDialogResult> RequestClose;

        public DelegateCommand btn1Command { get; set; }
        public DelegateCommand btn2Command { get; set; }
        public DelegateCommand btn3Command { get; set; }
        public DelegateCommand BtnOneCommand { get; set; }
        public DelegateCommand<object> BtnElevenCommand { get; set; }

        public BaseDialogModel() 
        {
            btn1Command = new DelegateCommand(btn1);
            btn2Command = new DelegateCommand(btn2);
            btn3Command = new DelegateCommand(btn3);
            BtnElevenCommand = new DelegateCommand<object>(BtnEleven);
        }
        /// <summary>
        /// 搜索框
        /// </summary>
        /// <param name="obj"></param>
        public virtual void BtnEleven(object obj)
        {

        }
        public virtual void btn3()
        {

        }
        /// <summary>
        /// 返回失败
        /// </summary>
        public virtual void btn1()
        {
            RequestClose?.Invoke(new DialogResult(ButtonResult.No));
        }
        /// <summary>
        /// 返回成功
        /// </summary>
        public virtual void btn2()
        {
            RequestClose?.Invoke(new DialogResult(ButtonResult.OK));
        }

      

        public virtual bool CanCloseDialog()
        {
            return true;
        }

        public virtual void OnDialogClosed()
        {
            
        }

        public virtual void OnDialogOpened(IDialogParameters parameters)
        {
          
        }
    }
}
