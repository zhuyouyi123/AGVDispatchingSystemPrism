using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using Prism.Regions;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.ViewModels
{
    public class SysConfigurationViewModel : BaseViewModel<SysConfigurationInfo>
    {

        private SettingPara settingPara;

        public SettingPara SettingPara
        {
            get { return settingPara; }
            set { settingPara = value; RaisePropertyChanged(); }
        }
        public SysConfigurationViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }

        public override void BtnOne()
        {
            SettingPara = GlobalValues.GetSetting();
            GrowlModel.Success($"刷新数据成功！");
        }
        public override void BtnTwo()
        {
            bool b = SettingPara.Save();
            if (b) GrowlModel.Success($"保存数据成功！");
            else GrowlModel.Error($"保存数据失败！");
        }
    }
}
