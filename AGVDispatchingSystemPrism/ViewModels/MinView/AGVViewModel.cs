using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Models;
using Prism.Commands;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Documents;

namespace AGVDispatchingSystemPrism.ViewModels
{
    public class AGVViewModel:BaseMinViewModelTemplate
    {
       
        public readonly IDialogService dialogService;
        public DelegateCommand StartServerCommand { get; set; }
        public DelegateCommand StopServerCommand { get; set; }
        public DelegateCommand StartCommand { get; set; }
        public DelegateCommand StopCommand { get; set; }
        public DelegateCommand FinishTaskCommand { get; set; }
        public DelegateCommand GiveUpTaskCommand { get; set; }
        public DelegateCommand DisplayLogCommand { get; set; }
        public DelegateCommand ReleaseLowBatteryCommand { get; set; }
        public DelegateCommand CloseOrderCommand { get; set; }

        public AGVModel AGVModel { get; set; }
        
        public AGVViewModel(IDialogService dialogService)
        {
            this.dialogService = dialogService;
            StartServerCommand=new DelegateCommand(StartServer);
            StopServerCommand=new DelegateCommand(StopServer);
            StartCommand = new DelegateCommand(Start);
            StopCommand = new DelegateCommand(Stop);
            FinishTaskCommand = new DelegateCommand(FinishTask);
            GiveUpTaskCommand = new DelegateCommand(GiveUpTask);
            DisplayLogCommand = new DelegateCommand(DisplayLog);
            ReleaseLowBatteryCommand = new DelegateCommand(ReleaseLowBattery);
            CloseOrderCommand=new DelegateCommand(CloseOrder);
        }
        private void CloseOrder()
        {
            try
            {
                if (!GlobalValues.RollEntity.loginmanagement) { GrowlModel.Warning("当前用户没有登录权限！"); return; }
                AGVModel.agvsuperclass.Reset();
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"手动放弃AGV任务执行出现错误：{ex.Message}!");
            }
        }
        private void ReleaseLowBattery()
        {
            if (!GlobalValues.RollEntity.loginmanagement) { GrowlModel.Warning("当前用户没有登录权限！"); return; }
            AGVModel.ReleaseLowBattery();
        }

        /// <summary>
        /// 日志信息
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        private void DisplayLog()
        {
            try
            {
                DialogParameters keys = new DialogParameters();
                keys.Add("Title", AGVModel);
                dialogService.ShowDialog("AGVLogDialog", keys, callback => { });
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"查看任务日志信息出现错误：{ex.Message}!");
            }
        }

        /// <summary>
        ///任务放弃
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        private void GiveUpTask()
        {
            try
            {
                if (!GlobalValues.RollEntity.loginmanagement) { GrowlModel.Warning("当前用户没有登录权限！"); return; }
                AGVModel.UpdateFinsishTaskTaskState(TaskStateEnum.Delete);
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"手动放弃AGV任务执行出现错误：{ex.Message}!");
            }
        }

        /// <summary>
        /// 任务完成
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        private void FinishTask()
        {
            try
            {
                if (!GlobalValues.RollEntity.loginmanagement) { GrowlModel.Warning("当前用户没有登录权限！"); return; }
                AGVModel.UpdateFinsishTaskTaskState(TaskStateEnum.Served);
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"手动完成AGV任务执行出现错误：{ex.Message}!");
            }
        }

        /// <summary>
        ///停止任务搜索
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        private void Stop()
        {
            try
            {
                if (!GlobalValues.RollEntity.loginmanagement) { GrowlModel.Warning("当前用户没有登录权限！"); return; }
                AGVModel.StopAGV();
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"关闭AGV任务执行出现错误：{ex.Message}!");
            }
        }

        /// <summary>
        /// 启动任务搜索
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        private void Start()
        {
            try
            {
                if (!GlobalValues.RollEntity.loginmanagement) { GrowlModel.Warning("当前用户没有登录权限！"); return; }
                AGVModel.StartUpAGV();
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"开启AGV任务执行出现错误：{ex.Message}!");
            }
        }
        /// <summary>
        ///关闭服务
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        private void StopServer()
        {
            try
            {
                if (!GlobalValues.RollEntity.loginmanagement) { GrowlModel.Warning("当前用户没有登录权限！"); return; }
                AGVModel.StopAGV();
                AGVModel.AGVStateServer.StopService();
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"关闭AGV服务连接出现错误：{ex.Message}!");
            }
        }

        /// <summary>
        /// 启动服务
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        private void StartServer()
        {
            try
            {
                if (!GlobalValues.RollEntity.loginmanagement) { GrowlModel.Warning("当前用户没有登录权限！"); return; }
                AGVModel.AGVStateServer.StartService();
            }
            catch(Exception ex)
            {
                GrowlModel.Error($"启动AGV服务连接出现错误：{ex.Message}!");
            }
        }
    }
}
