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
using System.Windows;

namespace AGVDispatchingSystemPrism.ViewModels
{
    /// <summary>
    /// 任务信息管理 ViewModel（对应 TaskMgrView，"Task-任务信息"菜单）。
    /// 管理 TaskInfo 任务主表，是调度系统里最核心的数据：任务号、任务类型(TaskTypeEnum)、
    /// 任务状态(TaskStateEnum：等待/执行中/取料完成/完成/放弃)等。支持按任务号模糊查询、删除任务。
    /// 单元格直接编辑的保存由 TaskMgrView 触发 DataGrid_CellEditEnding → DataGrid_CellEditEnding() 完成。
    /// </summary>
    public class TaskMgrViewModel : BaseViewModel<TaskInfo>
    {
        /// <summary>
        /// 构造函数：注入服务后立即刷新任务列表。
        /// </summary>
        public TaskMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }

        /// <summary>
        /// 按钮十一：任务号搜索。按传入关键字对 taskid 做模糊匹配（Contains），结果直接替换当前列表。
        /// </summary>
        /// <param name="obj">搜索框输入的任务号关键字</param>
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

        /// <summary>
        /// 按钮四：删除选中任务。需 datadeletemanagement 权限，删除前弹出确认框，确认后交由任务处理模型删除并刷新列表。
        /// </summary>
        public override void BtnFour()
        {

            lock ("BtnFour")
            {
                try
                {
                    // 1. 删除验证
                    if (!GlobalValues.RollEntity.datadeletemanagement) { GrowlModel.Warning("当前用户没有删除数据权限！"); return; }
                    if (List == null) { GrowlModel.Warning("请先选择删除的数据再点击删除按钮！"); return; }

                    // 2. 构造弹窗参数
                    var dialogParams = new DialogParameters
                    {
                        { "PromptText", "删除后将无法恢复，请确认是否删除？" },
                        { "Title", "消息提示" }
                    };

                    // 3. 调用提示弹窗
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        dialogService.ShowDialog("PopUpDialog", dialogParams, result =>
                        {
                            if (result.Result == ButtonResult.OK)
                            {
                                bool b = GlobalValues.GetTaskProcessModel().DeleteState(List);
                                if (b) GrowlModel.Success($"删除数据成功！");
                                else GrowlModel.Error($"删除数据失败！");
                                BtnOne();
                            }
                        });
                    });
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"删除数据报错：{ex.Message}!");
                }
            }
        }
    }
}
