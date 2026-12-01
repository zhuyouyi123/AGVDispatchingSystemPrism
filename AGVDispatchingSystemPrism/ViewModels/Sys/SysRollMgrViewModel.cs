using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using Prism.Regions;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.ViewModels
{
    public class SysRollMgrViewModel : BaseViewModel<SysRollInfo>
    {
        public SysRollMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }

        /// <summary>
        /// 刷新
        /// </summary>
        public override void BtnOne()
        {
            lock ("BtnOne")
            {
                try
                {
                    Lists.Clear();
                    GlobalValues.SysRollList.Clear();
                    var ls = GlobalValues.GetData().Query<SysRollInfo>();
                    foreach (var item in ls)
                    {
                        GlobalValues.SysRollList.Add(new Val_Des() { ID = item.id, Val = item.id, Description = item.rollname });
                    }
                    Lists.AddRange(ls);
                    GrowlModel.Success($"刷新数据成功！");
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"刷新数据报错：{ex.Message}！");
                }
            }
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
                    dialogService.ShowDialog("SysRollDialog", keys, callback =>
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
                    dialogService.ShowDialog("SysRollDialog", callback =>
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
