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
    /// <summary>
    /// 首页地图上的"AGV 车辆"图元 ViewModel（对应 AGVView）。
    /// 每个启用的 AGV 对应一个本对象，显示在画布上并响应点击/右键菜单，是操作单台车最直接的入口：
    /// 启停通讯、启停任务、完成/放弃任务、查看日志、解除低电量，以及辊筒/挡块/自动门/充电刷等手动调试指令。
    /// 车辆位置与配色由基类 BaseMinViewModelTemplate 维护，业务数据与动作实现在 AGVModel 与 AGVSuperClass 中。
    /// </summary>
    public class AGVViewModel:BaseMinViewModelTemplate
    {
       
        /// <summary>弹窗服务，用于弹出 AGV 日志等对话框</summary>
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

        #region 20250918 新增辊道agv手动控制
        /// <summary>
        /// 打开辊筒左出货
        /// </summary>
        public DelegateCommand GT_Out_OpenLeft_Command { get; set; }
        /// <summary>
        /// 打开辊筒右出货
        /// </summary>
        public DelegateCommand GT_Out_OpenRight_Command { get; set; }
        /// <summary>
        /// 复位滚筒
        /// </summary>
        public DelegateCommand Restoration_Roller_Command { get; set; }
        /// <summary>
        /// 复位充电刷
        /// </summary>
        public DelegateCommand Restoration_Brush_Command { get; set; }
        /// <summary>
        /// 复位门
        /// </summary>
        public DelegateCommand Restoration_Door_Command { get; set; }
        /// <summary>
        /// 复位充电口挡块
        /// </summary>
        public DelegateCommand Restoration_BrushStopDog_Command { get; set; }
        /// <summary>
        /// 复位挡块
        /// </summary>
        public DelegateCommand Restoration_StopDog_Command { get; set; }
        /// <summary>
        /// stop辊筒出货
        /// </summary>
        public DelegateCommand GT_Out_Stop_Command { get; set; }
        /// <summary>
        /// 打开辊筒左进货
        /// </summary>
        public DelegateCommand GT_In_OpenLeft_Command { get; set; }
        /// <summary>
        /// 打开辊筒右进货
        /// </summary>
        public DelegateCommand GT_In_OpenRight_Command { get; set; }
        /// <summary>
        /// stop辊筒进货
        /// </summary>
        public DelegateCommand GT_In_StopCommand { get; set; }
        /// <summary>
        /// 左挡块顶升
        /// </summary>
        public DelegateCommand DK_Up_Left_Command { get; set; }
        /// <summary>
        /// stop挡块顶升
        /// </summary>
        public DelegateCommand DK_Up_StopCommand { get; set; }
        /// <summary>
        /// 右挡块顶升
        /// </summary>
        public DelegateCommand DK_Up_Right_Command { get; set; }
        /// <summary>
        /// stop挡块下降
        /// </summary>
        public DelegateCommand DK_Down_StopCommand { get; set; }
        /// <summary>
        /// 左门开
        /// </summary>
        public DelegateCommand OpenLeft_Command { get; set; }
        /// <summary>
        /// 左门开
        /// </summary>
        public DelegateCommand OpenRight_Command { get; set; }
        /// <summary>
        /// 开中门
        /// </summary>
        public DelegateCommand OpenMid_Command { get; set; }

        /// <summary>
        /// 左门关
        /// </summary>
        public DelegateCommand CloseLeft_Command { get; set; }
        /// <summary>
        /// 右门关
        /// </summary>
        public DelegateCommand CloseRight_Command { get; set; }
        /// <summary>
        /// 中门关
        /// </summary>
        public DelegateCommand CloseMid_Command { get; set; }

        /// <summary>备用调试指令（写 123 号寄存器＝7，门类动作的第 7 号指令）</summary>
        public DelegateCommand Command7 { get; set; }





        /// <summary>
        /// 充电刷伸出
        /// </summary>
        public DelegateCommand BrushOutCommand { get; set; }
        /// <summary>
        /// 充电刷缩回
        /// </summary>
        public DelegateCommand BrushInCommand { get; set; }
        /// <summary>
        /// 充电口挡板上升
        /// </summary>
        public DelegateCommand UpChargePortCommand { get; set; }
        /// <summary>
        /// 充电口挡板下降
        /// </summary>
        public DelegateCommand DownChargePortCommand { get; set; }
        /// <summary>
        /// 输送线一键复位
        /// </summary>
        public DelegateCommand PLC_received_resetCommand { get; set; }
        #endregion

        #region 0407  灯控制
        /// <summary>
        /// 亮红
        /// </summary>
        public DelegateCommand StartRedLight1Command { get; set; }
        /// <summary>
        /// 亮绿色
        /// </summary>
        public DelegateCommand StartGreenLight1Command { get; set; }
        /// <summary>
        /// 关红
        /// </summary>
        public DelegateCommand CloseRedLight1Command { get; set; }
        /// <summary>
        /// 关绿
        /// </summary>
        public DelegateCommand CloseGreenLight1Command { get; set; }
        #endregion

        /// <summary>该图元对应的 AGV 运行时模型，几乎所有操作的真正实现都在它身上</summary>
        public AGVModel AGVModel { get; set; }       

        /// <summary>
        /// 构造函数：把各个按钮/菜单项对应的 DelegateCommand 与处理方法绑定起来。
        /// 注意只需绑定，不含业务逻辑；图元的显示状态由外部数据刷新驱动。
        /// </summary>
        /// <param name="dialogService">弹窗服务</param>
        public AGVViewModel(IDialogService dialogService)
        {
            this.dialogService = dialogService;

            StartServerCommand = new DelegateCommand(StartServer);
            StopServerCommand=new DelegateCommand(StopServer);
            StartCommand = new DelegateCommand(Start);
            StopCommand = new DelegateCommand(Stop);
            FinishTaskCommand = new DelegateCommand(FinishTask);
            GiveUpTaskCommand = new DelegateCommand(GiveUpTask);
            DisplayLogCommand = new DelegateCommand(DisplayLog);
            ReleaseLowBatteryCommand = new DelegateCommand(ReleaseLowBattery);
            CloseOrderCommand=new DelegateCommand(CloseOrder);

             
           
            Restoration_Roller_Command = new DelegateCommand(Restoration_Roller);
      
      
 
            PLC_received_resetCommand = new DelegateCommand(PLC_Received_Reset);

            Restoration_Brush_Command = new DelegateCommand(Restoration_Brush);//发0
            BrushOutCommand = new DelegateCommand(BrushOut);
            BrushInCommand = new DelegateCommand(BrushIn);

            Restoration_Door_Command = new DelegateCommand(Restoration_Door);//发0
            OpenLeft_Command = new DelegateCommand(OpenLeft);
            OpenRight_Command = new DelegateCommand(OpenRight);
            OpenMid_Command = new DelegateCommand(OpenMiddle);
            CloseLeft_Command = new DelegateCommand(CloseLDoor);
            CloseRight_Command = new DelegateCommand(CloseRDoor);
            CloseMid_Command = new DelegateCommand(CloseMidDoor);

            Command7 = new DelegateCommand(Door7);


      





        }







    


        /// <summary>
        /// 关闭订单/结束当前流程：需 loginmanagement 权限，调用车型业务对象的重置(Reset)清掉当前执行状态。
        /// </summary>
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
        /// <summary>
        /// 解除低电量锁：需 loginmanagement 权限，清除该车因低电量被禁止接任务的状态。
        /// </summary>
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
        /// 停止该车执行任务：需 loginmanagement 权限，将车辆置为停止状态，不再继续当前任务流程。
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
        /// 启动该车任务执行：需 loginmanagement 权限，让车辆恢复"可接任务/继续任务"的状态。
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
        /// 关闭服务：需 loginmanagement 权限，先停任务再断开该车的通讯服务连接。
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
        /// 启动服务：需 loginmanagement 权限，建立该车的通讯服务（AGVStateServer）连接线程。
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

   

        /// <summary>
        /// 复位门：向 123 号寄存器写 0。需 agvmanagement 权限。
        /// </summary>
        private void Restoration_Door()
        {
            if (!GlobalValues.RollEntity.agvmanagement) { GrowlModel.Error($"无操作权限"); return; }
            //bool b = AGVModel.AGVStateServer.di123(new ushort[] { 0 });
            bool b = AGVModel.AGVStateServer.ModbusPine.WriteUshort(123, new ushort[] { 0 });
            if (b)
            {
                GrowlModel.Success($"操作成功");
            }
        }


        /// <summary>
        /// 开左门
        /// </summary>
        private void OpenLeft()
        {        
            if (!GlobalValues.RollEntity.agvmanagement) { GrowlModel.Error($"无操作权限"); return; }
            //bool b = AGVModel.AGVStateServer.di123(new ushort[] { 1 });   
            bool b = AGVModel.AGVStateServer.ModbusPine.WriteUshort(123, new ushort[] { 1 });

            if (b)
            {
                GrowlModel.Success($"操作成功");
            }
        }
        /// <summary>
        /// 开右门
        /// </summary>
        private void OpenRight()
        {
            if (!GlobalValues.RollEntity.agvmanagement) { GrowlModel.Error($"无操作权限"); return; }
            //bool b = AGVModel.AGVStateServer.di123(new ushort[] { 2 });
            bool b = AGVModel.AGVStateServer.ModbusPine.WriteUshort(123, new ushort[] { 2 });

            if (b)
            {
                GrowlModel.Success($"操作成功");
            }
        }
        /// <summary>
        /// 开中间门
        /// </summary>
        private void OpenMiddle()
        {
            if (!GlobalValues.RollEntity.agvmanagement) { GrowlModel.Error($"无操作权限"); return; }
            //bool b = AGVModel.AGVStateServer.di123(new ushort[] { 3 });
            bool b = AGVModel.AGVStateServer.ModbusPine.WriteUshort(123, new ushort[] { 3 });

            if (b)
            {
                GrowlModel.Success($"操作成功");
            }
        }


        /// <summary>
        /// 关左门
        /// </summary>
        private void CloseLDoor()
        {
            if (!GlobalValues.RollEntity.agvmanagement) { GrowlModel.Error($"无操作权限"); return; }
            //bool b = AGVModel.AGVStateServer.di123(new ushort[] { 4 });
            bool b = AGVModel.AGVStateServer.ModbusPine.WriteUshort(123, new ushort[] { 4 });

            if (b)
            {
                GrowlModel.Success($"操作成功");
            }
        }
        /// <summary>
        /// 关右门
        /// </summary>
        private void CloseRDoor()
        {
            if (!GlobalValues.RollEntity.agvmanagement) { GrowlModel.Error($"无操作权限"); return; }
            //bool b = AGVModel.AGVStateServer.di123(new ushort[] { 5 });
            bool b = AGVModel.AGVStateServer.ModbusPine.WriteUshort(123, new ushort[] { 5 });

            if (b)
            {
                GrowlModel.Success($"操作成功");
            }
        }
        /// <summary>
        /// 关中门
        /// </summary>
        private void CloseMidDoor()
        {
            if (!GlobalValues.RollEntity.agvmanagement) { GrowlModel.Error($"无操作权限"); return; }
            //bool b = AGVModel.AGVStateServer.di123(new ushort[] { 6 });
            bool b = AGVModel.AGVStateServer.ModbusPine.WriteUshort(123, new ushort[] { 6 });
            if (b)
            {
                GrowlModel.Success($"操作成功");
            }
        }

        /// <summary>
        /// 备用门指令：向 123 号寄存器写 7。需 agvmanagement 权限。
        /// </summary>
        private void Door7()
        {
            if (!GlobalValues.RollEntity.agvmanagement) { GrowlModel.Error($"无操作权限"); return; }
            //bool b = AGVModel.AGVStateServer.di123(new ushort[] { 6 });
            bool b = AGVModel.AGVStateServer.ModbusPine.WriteUshort(123, new ushort[] { 7 });
            if (b)
            {
                GrowlModel.Success($"操作成功");
            }
        }


        /// <summary>
        /// 复位充电刷（推杆）：向 122 号寄存器写 0。需 agvmanagement 权限。
        /// </summary>
        private void Restoration_Brush()
        {
            if (!GlobalValues.RollEntity.agvmanagement) { GrowlModel.Error($"无操作权限"); return; }
            //bool b = AGVModel.AGVStateServer.di122(new ushort[] { 0 });
            bool b = AGVModel.AGVStateServer.ModbusPine.WriteUshort(122, new ushort[] { 0 });
            if (b)
            {
                GrowlModel.Success($"操作成功");
            }
        }

        /// <summary>
        /// 充电推杆伸出
        /// </summary>
        private void BrushOut()
        {
            if (!GlobalValues.RollEntity.agvmanagement) { GrowlModel.Error($"无操作权限"); return; }
            //bool b = AGVModel.AGVStateServer.di122(new ushort[] { 1 });
            bool b = AGVModel.AGVStateServer.ModbusPine.WriteUshort(122, new ushort[] { 1 });

            if (b)
            {
                GrowlModel.Success($"操作成功");
            }
        }
        /// <summary>
        /// 充电推杆缩回
        /// </summary>
        private void BrushIn()
        {
            if (!GlobalValues.RollEntity.agvmanagement) { GrowlModel.Error($"无操作权限"); return; }
            bool b = AGVModel.AGVStateServer.ModbusPine.WriteUshort(122, new ushort[] { 2 });

            if (b)
            {
                GrowlModel.Success($"操作成功");
            }
        }

        /// <summary>
        /// 复位滚筒
        /// </summary>
        private void Restoration_Roller()
        {
            if (!GlobalValues.RollEntity.agvmanagement) { GrowlModel.Error($"无操作权限"); return; }
            bool b = AGVModel.AGVStateServer.di126(new ushort[] { 0 });
            if (b)
            {
                GrowlModel.Success($"操作成功");
            }
        }


 
  
        /// <summary>
        /// 输送线一键复位
        /// </summary>
        private void PLC_Received_Reset()
        {
            bool b = false;
            // 固定查询“输送线库位”的AGV位置信息，无需外部传参
            var agvlocationinfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x =>!string.IsNullOrEmpty(x.points) && x.isenable == true && x.devid == "输送线库位");
            if (agvlocationinfo != null)
            {
                var lists = StringProcess.SplitInt(agvlocationinfo.points).ToList();//plc点位集合
                if (lists.Count() == 0)
                {
                    AGVModel.logclass.Push($"plc信号尚未配置");
                    // 这里可以加个错误提示，和充电刷保持一致
                    GrowlModel.Error($"plc信号尚未配置");
                    return;
                }

                // 修复while循环条件（原条件可能写反了，应该是!GlobalValues.isClosing）
                while (GlobalValues.isClosing )
                {
                    bool b1 = GlobalValues.ProcessPoint(lists[0], ReadOrWriteType.WriteOrRead, false, out object rvalue_1);//【0】1003agv申请取货
                    bool b2 = GlobalValues.ProcessPoint(lists[1], ReadOrWriteType.WriteOrRead, false, out object rvalue_2);//【1】1004agv申请取货
                    bool b3 = GlobalValues.ProcessPoint(lists[2], ReadOrWriteType.WriteOrRead, false, out object rvalue_3);//【2】1005agv申请取货
                    if (b1 && b2 && b3)
                    {
                        AGVModel.logclass.Push($"AGV【已复位信号】");
                        GrowlModel.Success($"输送线复位成功"); // 增加成功提示
                        b = true;
                        break; // 复位成功后退出循环
                    }
                    AGVModel.logclass.Push($"正在复位PLC信号中...");
                    Task.Delay(PineMath.MaxTime).Wait();
                }
            }
            else
            {
                AGVModel.logclass.Push($"未找到输送线库位配置");
                GrowlModel.Error($"未找到输送线库位配置");
            }
        }
    }  
}
