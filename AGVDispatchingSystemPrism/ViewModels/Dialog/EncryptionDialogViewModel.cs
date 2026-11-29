using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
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
    public class EncryptionDialogViewModel : BaseDialogModel
    {
        private string encryption;

        public string Encryption
        {
            get { return encryption; }
            set { encryption = value; RaisePropertyChanged(); }
        }

        /// <summary>
        /// 用户登录验证
        /// </summary>
        public override void btn2()
        {
            try
            {
                bool b = false;
                GlobalValues.GetSetting().Encryption = encryption;
                b=GlobalValues.GetSetting().Save();
                if (b) 
                { 
                    base.btn2 ();
                }
            }
            catch(Exception ex)
            {
                GrowlModel.Error($"出现错误：{ex.Message}!");
            }
        }

        public override void OnDialogOpened(IDialogParameters parameters)
        {
            string key = "Title";
        }

    }
}
