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
    /// <summary>
    /// 系统参数配置 ViewModel（对应 SysConfigurationView，"Sys-系统配置"菜单）。
    /// 页面绑定的是 SettingPara（参数对象，非表格），刷新时从 GlobalValues.GetSetting() 取当前配置，
    /// 保存时调用 SettingPara.Save() 写回配置文件；这里只做参数读写，不做列表增删。
    /// </summary>
    public class SysConfigurationViewModel : BaseViewModel<SysConfigurationInfo>
    {

        private SettingPara settingPara;

        /// <summary>系统参数对象，界面各输入框直接双向绑定到它的属性（如地图偏移/缩放比例、保留条数等）</summary>
        public SettingPara SettingPara
        {
            get { return settingPara; }
            set { settingPara = value; RaisePropertyChanged(); }
        }

        /// <summary>
        /// 构造函数：注入服务后立即加载当前系统参数。
        /// </summary>
        public SysConfigurationViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }

        /// <summary>
        /// 按钮一：刷新/重载。重新读取当前生效的系统参数。
        /// </summary>
        public override void BtnOne()
        {
            SettingPara = GlobalValues.GetSetting();
            GrowlModel.Success($"刷新数据成功！");
        }

        /// <summary>
        /// 按钮二：保存。把界面上修改后的参数对象持久化（改写配置文件）。
        /// </summary>
        public override void BtnTwo()
        {
            bool b = SettingPara.Save();
            if (b) GrowlModel.Success($"保存数据成功！");
            else GrowlModel.Error($"保存数据失败！");
        }
    }
}
