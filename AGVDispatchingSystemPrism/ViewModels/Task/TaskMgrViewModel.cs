using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Models;
using Newtonsoft.Json;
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
    public class TaskMgrViewModel : BaseViewModel<TaskInfo>
    {
        public TaskMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
           
        }

        /// <summary>
        /// 任务号搜索
        /// </summary>
        /// <param name="obj"></param>
        public override void BtnEleven(object obj)
        {
            lock ("BtnEleven")
            {
                string value = $"{obj}";
                try
                {
                    Lists.Clear();
                    var querylists = GlobalValues.GetData().Query<TaskInfo>(x=>x.taskid.Contains(value));
                    Lists.AddRange(querylists);
                    GrowlModel.Success($"模糊查询-{value}成功！");
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"模糊查询-{value}失败：{ex.Message}！");
                }
            }
        }
        public override void BtnFour()
        {

            lock ("BtnFour")
            {
                try
                {
                    if (!GlobalValues.RollEntity.datadeletemanagement) { GrowlModel.Warning("当前用户没有删除数据权限！"); return; }//20240528
                    if (List == null) { GrowlModel.Warning("请先选择删除的数据再点击删除按钮！"); return; }
                   
                    bool b = GlobalValues.GetTaskProcessModel().DeleteState(List);
                    if (b) GrowlModel.Success($"删除数据成功！");
                    else GrowlModel.Error($"删除数据失败！");
                    BtnOne();
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"删除数据报错：{ex.Message}!");
                }
            }
           
        }
        public override void BtnThree()
        {
            try
            {
                DialogParameters keys = new DialogParameters();
                dialogService.ShowDialog("TaskDialog", keys, callback =>
                {
                });
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"打开数据报错：{ex.Message}!");
            }
        }
    }
}
