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
    public class SysUserMgrViewModel : BaseViewModel<SysUserInfo>
    {
        public SysUserMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }


        /// <summary>
        /// 修改
        /// </summary>
        public override void BtnTwo()
        {
            lock ("BtnTwo")
            {
                try
                {
                    if (List == null) { GrowlModel.Info("请先选择修改的数据再点击修改按钮！"); return; }
                    DialogParameters keys = new DialogParameters();
                    keys.Add("Title", List);
                    dialogService.ShowDialog("SysUserDialog", keys, callback =>
                    {
                        BtnOne();
                    });
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"修改数据报错：{ex.Message}!");
                }
            }
        }

        /// <summary>
        /// 添加
        /// </summary>
        public override void BtnThree()
        {
            lock ("BtnThree")
            {
                try
                {
                    dialogService.ShowDialog("SysUserDialog", callback =>
                    {
                        BtnOne();
                    });
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"新增数据报错：{ex.Message}!");
                }
            }
        }
    }
}
