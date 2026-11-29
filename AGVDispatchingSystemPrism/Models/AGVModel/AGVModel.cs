using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Properties;
using AGVDispatchingSystemPrism.Views;
using MaterialDesignColors;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Documents;
using System.Xml.Linq;

namespace AGVDispatchingSystemPrism.Models
{
    public partial class AGVModel
    {
        private string applock = "applock";
        public void ApplyTask()
        {
            lock (applock)
            {
                try
                {
                    AGVViewModel.DispatchAlarm = false;
                    //搜索任务
                    SearchTask();
                    if (TaskInfo == null)
                    {
                        //是否低电量
                        ushort electricity = AGVStateServer.BatteryPower;
                        if (electricity == 0) return;
                        //低电量充电
                        if (LowBatteryCharging)
                        {
                            //电量小于充满电量阀门就一直是true
                            LowBatteryCharging = electricity <= GlobalValues.GetSetting().Haverestvalve;
                            SearchChargerTask(DeviceTypeEnum.AGVCharger);
                        }
                        else
                        {
                            //电量大于低电量
                            if (electricity > GlobalValues.GetSetting().Lowbatteryvalve)
                            {
                                //搜索任务
                                SearchTask();
                                if (TaskInfo == null && IsRest)
                                {
                                    //搜索当前设备对象
                                    var deviceModel = DeviceModel.DeviceModels.FirstOrDefault(x => x.AgvDevid == agvinfo.devid &&
                                    x.Station == AGVStateServer.AGVCurrentStation);
                                    //是否满足可充电任务
                                    if (((deviceModel?.DeviceType != DeviceTypeEnum.AGVCharger) && electricity <= GlobalValues.GetSetting().Rechargeablevalve)
                                        || ((deviceModel?.DeviceType == DeviceTypeEnum.AGVCharger) && electricity <= GlobalValues.GetSetting().Leachablevalve))
                                    {
                                        bool b = SearchChargerTask(DeviceTypeEnum.AGVCharger);
                                        if (!b)
                                        {
                                            SearchRestTask(DeviceTypeEnum.AGVRest);
                                        }
                                    }
                                    else
                                    {
                                        SearchRestTask(DeviceTypeEnum.AGVRest);
                                    }
                                }
                            }
                            else
                            {
                                LowBatteryCharging = SearchChargerTask(DeviceTypeEnum.AGVCharger);
                                if (!LowBatteryCharging && IsRest)
                                {
                                    SearchRestTask(DeviceTypeEnum.AGVRest);
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    logclass.Push($"方法名：ApplyTask 报错：{ex.Message}");
                }
            }
        }

 
        /// <summary>
        /// 搜索任务
        /// </summary>
        private void SearchTask()
        {
            var tasks = GlobalValues.GetData().Query<TaskInfo>(x => x.isissued && x.agvdevid == agvinfo.devid && x.tasktype != (int)TaskTypeEnum.Charge && x.tasktype != (int)TaskTypeEnum.Rest).OrderByDescending(x =>x.taskstate);
            foreach (var task in tasks)
            {
                var tasktypeinfo = GlobalValues.GetData().FirstOrDefault<TaskTypeInfo>(x => x.tasktype == task.tasktype);
                if (tasktypeinfo == null) continue;

                if ((tasktypeinfo.agvtype == agvinfo.agvtype || tasktypeinfo.agvtype == (int)AGVTypeEnum.AllAGV)
                      && (task.areatype == agvinfo.areatype || (agvinfo.areatype == 0 && AreaTypes.Contains(task.areatype))))
                {
                    bool b = GlobalValues.GetTaskProcessModel().UpdateTaskState(agvinfo.devid, task, TaskStateEnum.Serving);
                    if (b)
                    {
                        TaskInfo = task;
                        ExecuteAction = Walking;
                        logclass.Push($"已经接受到任务！任务编号：{TaskInfo.taskid}");
                        break;
                    }
                }
            }
        }
        /// <summary>
        /// 搜索充电任务
        /// </summary>
        private bool SearchChargerTask(DeviceTypeEnum deviceTypeEnum)
        {
            bool b=false;
            DeviceModel deviceModel = DeviceModel.DeviceModels.FirstOrDefault(x => x.AgvDevid == agvinfo.devid &&
                                       x.Station == AGVStateServer.AGVCurrentStation && x.DeviceType == deviceTypeEnum);
            if (deviceModel != null)
            {
                Task.Delay(PineMath.TwoTime).Wait();
                b = true;
                return b;
            }
            var lists = DeviceModel.DeviceModels.Where(x => x.DeviceType == deviceTypeEnum && (x.AgvDevid == 0 || x.AgvDevid == agvinfo.devid)
             && (x.MapType == agvinfo.maptype) && (x.AreaType == agvinfo.areatype || x.AreaType == 0)).OrderByDescending(a => a.AgvDevid);
            var tasks = GlobalValues.GetData().Query<TaskInfo>(x =>x.tasktype==(int)TaskTypeEnum.Charge&& x.isissued && (x.agvdevid == agvinfo.devid || x.agvdevid == 0)).OrderByDescending(a => a.agvdevid);
            foreach(var task in tasks)
            {
                var list = lists.FirstOrDefault(x => x.Devid == task.devid);
                if (list == null) continue;
                var agvchargeinfo = GlobalValues.GetData().FirstOrDefault<AgvChargeInfo>(x => x.devid == list.Devid && x.isenable);
                if (agvchargeinfo == null) continue;
                b = GlobalValues.GetTaskProcessModel().UpdateTaskState(agvinfo.devid, task, TaskStateEnum.Serving);
                if (b)
                {
                    TaskInfo = task;
                    ExecuteAction = Walking;
                    list.AgvDevid = agvinfo.devid;
                    logclass.Push($"已经接受到充电任务！任务编号：【{TaskInfo.taskid}】");
                    break;
                }
            }
            return b;
        }
        /// <summary>
        /// 搜索休息任务
        /// </summary>
        private bool SearchRestTask(DeviceTypeEnum deviceTypeEnum)
        {
            bool b = false;
            DeviceModel deviceModel = DeviceModel.DeviceModels.FirstOrDefault(x => x.AgvDevid == agvinfo.devid&&x.Agvdevid== agvinfo.devid &&
            x.Station == AGVStateServer.AGVCurrentStation && x.DeviceType == deviceTypeEnum);
            if (deviceModel != null)
            {
                Task.Delay(PineMath.TwoTime).Wait();
                b = true;
                return b;
            }
            var lists = DeviceModel.DeviceModels.Where(x => x.DeviceType == deviceTypeEnum && x.Agvdevid == agvinfo.devid);
            foreach (var list in lists)
            {
                var task = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.devid == list.Devid && x.isissued && x.agvdevid == agvinfo.devid);
                if (task == null) continue;
                b = GlobalValues.GetTaskProcessModel().UpdateTaskState(agvinfo.devid, task, TaskStateEnum.Serving);
                if (b)
                {
                    TaskInfo = task;
                    ExecuteAction = Walking;
                    list.AgvDevid = agvinfo.devid;
                    logclass.Push($"已经接受到休息任务！任务编号：【{TaskInfo.taskid}】");
                    break;
                }
            }
            return b;
        }

        private void Walking()
        {            
            ReleaseAGVQueue();
            logclass.Push($"开始执行任务！任务号：【{TaskInfo.taskid}】");
            for (int i = 0; i < 5; i++)
            {
               bool b= CloseAudio();
                if (b) break;
            }
            //查找未执行完成动作的动作站点
            var stationActions = GlobalValues.GetData().Query<TaskActionDetailInfo>(x => x.taskid == TaskInfo.taskid && x.iscomplete == false).OrderBy(x => x.index);
            //动作站点都已经完成 意味着任务都已经完成
            if (stationActions == null || stationActions.Count() == 0)
            {
                ExecuteAction = FinishTask;
                logclass.Push($"当前AGV准备结束任务，站点为【{AGVStateServer.AGVCurrentStation}】任务编号：【{TaskInfo.taskid}】");
                return;
            }
            List<int> path = WalkingModel.TaskObjPath(AGVStateServer.AGVCurrentStation, stationActions);
            //没有找到路径报错  这里需要有报错信息显示
            if (path == null)
            {
                IsWalking = false;
                IsStartUP = false;
                AGVViewModel.DispatchAlarm = true;
                Task.Delay(PineMath.MaxTime).Wait();
                return;
            }
            AGVViewModel.DispatchAlarm = false;
            FreedDeviceTypeClass(path);
            WalkIssued();
            WalkAchieve();
        }
        private void FreedDeviceTypeClass(List<int> path)
        {
            var temps = DeviceModel.DeviceModels.Where(x => x.AgvDevid == agvinfo.devid && x.Station != path.Last());
            if (temps != null)
            {
                foreach (var t in temps)
                {
                    t.AgvDevid = 0;
                    logclass.Push($"休息区或充电站设备编号:【{t.Devid}】的对象释放，任务编号：【{TaskInfo.taskid}】");
                }
            }
            var tasks = GlobalValues.GetData().Query<TaskInfo>(x => x.agvdevid == agvinfo.devid && (x.tasktype == (int)TaskTypeEnum.Charge) && x.id != TaskInfo.id);
            foreach (var task in tasks)
            {
                task.agvdevid = 0;
            }
            GlobalValues.GetData().Update<TaskInfo>(tasks);
        }

        /// <summary>
        /// 行走-下发站点
        /// </summary>
        private void WalkIssued()
        {

            float BatteryTemp = AGVStateServer.BatteryTemperature;
            float ControTemp = AGVStateServer.ControllerTemperature;
            int pos = 0;
            bool isAvoid = true;
            bool queueb = false;
            bool isIssued = true;//用于解决因为网络延迟导致下发导航失败-3066
            string taskid = null;
            IEnumerable<StationPackage> stationPackages;
            BackStationStation = new StationPackage() { station = AGVStateServer.AGVCurrentStation };
            logclass.Push($"开始下发规划路径站点！任务编号：【{TaskInfo.taskid}】");
            while (WalkingModel.walkingRoutePackage.Count(x => x.isIssue == false) > 0 && IsWalking)
            {
                if ((TaskInfo.tasktype == (int)TaskTypeEnum.Charge && !LowBatteryCharging) || TaskInfo.tasktype == (int)TaskTypeEnum.Rest)
                {
                    var task = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.isissued && x.agvdevid == agvinfo.devid && x.tasktype != (int)TaskTypeEnum.Charge && x.tasktype != (int)TaskTypeEnum.Rest);
                    if (task != null)
                    {
                        return;
                    }
                }
                if ((BatteryTemp > GlobalValues.GetSetting().BatteryTemp) || (ControTemp > GlobalValues.GetSetting().ControllerTemp))
                {
                    logclass.Push($"【AGV电池温度】-【{BatteryTemp}】;【AGV控制器温度】-【{ControTemp}】;待冷却后再下发站点；");
                    Task.Delay(PineMath.MaxMaxTime).Wait();
                    continue;
                }
                stationPackages = WalkingModel.walkingRoutePackage.Where(x => x.isIssue == true && x.isRelease == false);
                if (stationPackages == null || stationPackages.Count() >= GlobalValues.GetSetting().StationNumberDifference)
                { 
                    Task.Delay(PineMath.MaxTime).Wait(); 
                    continue; 
                }
                //获取第一个没有下发的站点
                CurrentStationPackage = WalkingModel.walkingRoutePackage.FirstOrDefault(x => x.isIssue == false);
                AgvStationInfo agvStationInfo = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == CurrentStationPackage.station);
                if (agvStationInfo == null) 
                { 
                    Task.Delay(PineMath.MaxTime).Wait(); 
                    continue; 
                }
                string grps = StringProcess.CombinationI(agvStationInfo.grps);
                logclass.Push($"申请站点【{agvStationInfo.station}】 申请队列【{grps}】任务编号：【{TaskInfo.taskid}】"); 
                //bool isdetet
                queueb = GlobalValues.GetQueueModel().QueryPositionOne(agvStationInfo.grps, agvinfo.devid);
                #region 避让逻辑  20240717
                if (!queueb)
                {
                    if (isAvoid)
                    {
                        //判断是否有冲突对象 查看组是否冲突，避让站点不能在这个组中和包含冲突AGV当前站点
                        if (GlobalValues.GetQueueModel().SolveConflict(agvinfo.devid, CurrentStationPackage.station, BackStationStation.station, out int nextstation, out List<int> path1, out List<int> path2))
                        {
                            logclass.Push($"当前AGV所在站点-{BackStationStation.station},下一个站点-{CurrentStationPackage.station},避让点-{nextstation}！");
                            //添加避让路线到行走集合中
                            if (path1.Count != 0)
                            {
                                isAvoid = false;
                                WalkingModel.ADDPath(WalkingModel.walkingRoutePackage.IndexOf(CurrentStationPackage), WalkingModel.Path_Left.IndexOf(CurrentStationPackage.station), path1, path2);
                                //如果可以提前避让就把这一块屏蔽掉
                                logclass.Push($"等待避让车子到达站点位置！");
                                agvStationInfo = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == BackStationStation.station);
                                List<int> stations = GetCoincidenceStation(BackStationStation.station);
                                while (GlobalValues.isClosing && IsWalking)
                                {
                                    if ((stations.Contains(AGVStateServer.AGVCurrentStation)) && (AGVStateServer.AGVNavigatingState == AGVNavigateStateEnum.Arrived))
                                    {
                                        break;
                                    }
                                    Task.Delay(PineMath.MaxTime).Wait();
                                    continue;
                                }
                                logclass.Push($"避让车子已到达站点位置-{AGVStateServer.AGVCurrentStation}，导航状态-{(int)AGVStateServer.AGVNavigatingState}！");
                            }
                        }
                    }
                    Task.Delay(PineMath.MaxTime).Wait();
                    continue;
                }
                #endregion
                //站点已经占有
                logclass.Push($"准备下发站点【{CurrentStationPackage.station}-{BackStationStation.station}】任务编号：【{TaskInfo.taskid}】");
                isIssued = WalkedStatus(CurrentStationPackage.station, BackStationStation.station, ref taskid);
                if (isIssued)
                {
                    taskid = null;
                    isAvoid = true;
                    WalkingModel.Enqueue(CurrentStationPackage);//20240702  新版添加
                    PathViewModel.Path_Queued(CurrentStationPackage.station);
                    BackStationStation = CurrentStationPackage;
                    if (!CurrentStationPackage.isComplete && CurrentStationPackage.taskActionDetails.Count > 0)
                    {
                        List<int> stations = GetCoincidenceStation(BackStationStation.station);
                        var isplace = CurrentStationPackage.taskActionDetails.First().isplace;
                        while (GlobalValues.isClosing && IsWalking)
                        {
                            if (!isplace || ((stations.Contains(AGVStateServer.AGVCurrentStation)) && (AGVStateServer.AGVNavigatingState == AGVNavigateStateEnum.Arrived)))
                            {
                                CurrentStationPackage.isComplete = true;
                                foreach (var taskActionDetail in CurrentStationPackage.taskActionDetails)
                                {
                                    if (taskActionDetail.iscomplete) continue;
                                    var val_Des = GlobalValues.AGVActionEnumList.FirstOrDefault(x => x.Val == (int)taskActionDetail.action);
                                    string actionname = val_Des == null ? $"{taskActionDetail.action}" : val_Des.Description;
                                    logclass.Push($"执行方法【{actionname}】任务编号：【{TaskInfo.taskid}】高度信息：【{taskActionDetail.height}】前置高度：【{taskActionDetail.frontheight}】");
                                    for (int i = 0; i < 5; i++)
                                    {
                                        if (!GlobalValues.isClosing || !IsWalking) break;
                                        taskActionDetail.iscomplete = taskActionDetail.action == 0 ? false : WalkingModel.LoadAction(taskActionDetail);
                                        if (taskActionDetail.iscomplete) break;
                                        Task.Delay(PineMath.MidTime).Wait();
                                    }
                                    taskActionDetail.completetime = StringProcess.NowTime;
                                    logclass.Push($"执行方法【{actionname}】结束，结果-【{taskActionDetail.iscomplete}】任务编号：【{TaskInfo.taskid}】");
                                    if (!taskActionDetail.iscomplete && taskActionDetail.action != 0)
                                    {
                                        IsWalking = false;
                                        IsStartUP = false;
                                        AGVViewModel.DispatchAlarm = true;
                                        OpenAudio(GlobalValues.GetSetting().AudioName, true);
                                        break;
                                    }
                                    GlobalValues.GetData().Update<TaskActionDetailInfo>(taskActionDetail);
                                    Task.Delay(PineMath.MidTime).Wait();
                                }
                                break;
                            }
                            Task.Delay(PineMath.MidTime).Wait();
                        }
                    }

                    if (!string.IsNullOrEmpty(agvStationInfo.actions))
                    {
                        List<int> stations = GetCoincidenceStation(BackStationStation.station);
                        while (GlobalValues.isClosing && IsWalking)
                        {
                            if (!agvStationInfo.isplace || ((stations.Contains(AGVStateServer.AGVCurrentStation)) && (AGVStateServer.AGVNavigatingState == AGVNavigateStateEnum.Arrived)))
                            {
                                bool b = false;
                                string[] lists = StringProcess.Split(agvStationInfo.actions);
                                foreach (string s in lists)
                                {
                                    b = false;
                                    while (GlobalValues.isClosing && IsWalking)
                                    {
                                        if (int.TryParse(s, out int result))
                                        {
                                            switch ((StationActionEnum)result)
                                            {
                                                //提前避让
                                                case StationActionEnum.EarlyAvoidance:
                                                    b = EarlyAvoidance(agvStationInfo);
                                                    break;
                                                case StationActionEnum.ReleaseAGVQueue:
                                                    b=ReleaseAGVQueue();
                                                    logclass.Push($"执行方法【释放队列】");
                                                    Task.Delay(PineMath.MaxTime).Wait();//延时，吹风  20240613
                                                    break;
                                                default:
                                                    break;
                                            }
                                        }
                                        if (b) break;
                                        Task.Delay(PineMath.MidTime).Wait();
                                    }
                                }
                                if (b) break;
                            }
                            Task.Delay(PineMath.MaxTime).Wait();
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 指定动作报错，播放音频  20240910
        /// </summary>
        /// <param name="isloop">true循环播放，false不循环</param>
        /// <returns></returns>
        public bool OpenAudio(string audioname, bool isloop)
        {
            if (!string.IsNullOrEmpty(audioname))
            {
                return AGVStateServer.AGVWebAPI.OpenAudio(audioname, isloop);
            }
            return true;
        }
        /// <summary>
        /// 不播放音频  20240910
        /// </summary>
        /// <returns></returns>
        public bool CloseAudio()
        {
            return AGVStateServer.AGVWebAPI.OpenAudio("", false);
        }
        #region 站点方法
        /// <summary>
        /// 提前避让
        /// </summary>
        /// <param name="agvStationInfo"></param>
        private bool EarlyAvoidance(AgvStationInfo agvStationInfo)
        {
            bool b = false;
            try
            {
                logclass.Push($"执行方法【提前避让】");
                if (TaskInfo.tasktype == (int)TaskTypeEnum.Charge || TaskInfo.tasktype == (int)TaskTypeEnum.Rest)
                {
                    b = true;
                }
                else
                {
                    string devid = (TaskInfo.taskstate < (int)TaskStateEnum.PickServed) ? TaskInfo.devidget : TaskInfo.devidput;
                    var list = GlobalValues.GetAgvLocationInfos().FirstOrDefault(x => x.devid == devid);
                    if (list == null)
                    {
                        logclass.Push($"站点方法：EarlyAvoidance-未找到编号-{devid}数据信息!");
                    }
                    else
                    {
                        var lists = StringProcess.Split(agvStationInfo.availablestring1);//查询站点
                        if (lists.Contains($"{list.fullstation}"))//若查询站点包括动作站点
                        {
                            var stationinfo = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == list.fullstation);
                            if (stationinfo == null)
                            {
                                logclass.Push($"站点方法：EarlyAvoidance-未找到站点-{list.fullstation}数据信息!");
                            }
                            else
                            {
                                b = GlobalValues.GetQueueModel().QueryPositionOne(stationinfo.grps, agvinfo.devid);
                            }
                        }
                        else
                        {
                            b = true;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：EarlyAvoidance-{ex.Message}!");
            }
            return b;
        }

       
        #endregion
        /// <summary>
        /// 行走-下发站点
        /// </summary>
        public bool WalkedStatus(int currentstation, int oldstation, ref string taskid)
        {
            if (currentstation == oldstation) return true;
            if (string.IsNullOrEmpty(taskid))
            {
                taskid = $"{TaskInfo.taskid}-{StringProcess.NowTime}";
            }
            string log = $"{agvinfo.devid} 小车已下发站点-【{currentstation}】,起点【{BackStationStation?.station}】，任务号【{taskid}】任务编号：【{TaskInfo.taskid}】";
            logclass.Push(log);
            return AGVStateServer.AGVWebAPI.SendPath(currentstation, oldstation, taskid);
        }
        /// <summary>
        /// 行走-到达目标站点
        /// </summary>
        private void WalkAchieve()
        {

            List<int> stations = GetCoincidenceStation(BackStationStation.station);
            while (GlobalValues.isClosing && IsWalking)
            {
                if ((stations.Contains(AGVStateServer.AGVCurrentStation)) && (AGVStateServer.AGVNavigatingState == AGVNavigateStateEnum.Arrived))
                {
                    ExecuteAction = FinishTask;
                    logclass.Push($"当前AGV准备结束任务 站点为【{BackStationStation.station}】任务编号：【{TaskInfo.taskid}】");
                    break;
                }
                Task.Delay(PineMath.MaxTime).Wait();
            }
        }
        public void FinishTask()
        {
            UpdateFinsishTaskTaskState(TaskStateEnum.Served);
        }
    }
}
