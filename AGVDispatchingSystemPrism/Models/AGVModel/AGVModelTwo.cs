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
using System.Linq.Expressions;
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
                                GlobalValues.GetTaskProcessModel().TaskAllocation();
                                //搜索任务
                                SearchTask();
                                if (TaskInfo == null && IsRest)
                                {
                                    //搜索当前设备对象
                                    var deviceModel = DeviceModel.DeviceModels.FirstOrDefault(x => x.AgvDevid == agvinfo.devid && x.Station == AGVStateServer.AGVCurrentStation);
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
            var tasks = GlobalValues.GetData().Query<TaskInfo>(x => x.isissued && x.agvdevid == agvinfo.devid
                     && x.tasktype != (int)TaskTypeEnum.Charge && x.tasktype != (int)TaskTypeEnum.Rest).OrderBy(x => x.id);
            // && x.tasktype != (int)TaskTypeEnum.task101 && x.tasktype != (int)TaskTypeEnum.task103

            //20260804,任务优先级
            //var tasks = GlobalValues.GetData().Query<TaskInfo>(x => x.isissued && x.agvdevid == agvinfo.devid
            //    && x.tasktype != (int)TaskTypeEnum.Charge && x.tasktype != (int)TaskTypeEnum.Rest).OrderByDescending(x => x.priority);

            foreach (var task in tasks)
            {
                var tasktypeinfo = GlobalValues.GetData().FirstOrDefault<TaskTypeInfo>(x => x.tasktype == task.tasktype);
                if (tasktypeinfo == null) continue;
                //var taskinfo2 = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.taskid == task.bindtaskid);
                //if (taskinfo2 != null) 
                //{
                //    taskinfo2.agvdevid = agvinfo.devid;
                //    GlobalValues.GetData().Update(taskinfo2);
                //}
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
            bool b = false;
            DeviceModel deviceModel = DeviceModel.DeviceModels.FirstOrDefault(x => x.AgvDevid == agvinfo.devid &&
                                       x.Station == AGVStateServer.AGVCurrentStation && x.DeviceType == deviceTypeEnum);
            if (deviceModel != null)
            {
                Task.Delay(PineMath.TwoTime).Wait();
                b = true;
                return b;
            }

            //if (AGVStateServer.BatteryPower > GlobalValues.GetSetting().Lowbatteryvalve)//该车电量大于低电量
            //{
            //    Task.Delay(PineMath.MaxMaxTime).Wait();
            //    var agvNow = GlobalValues.GetData().FirstOrDefault<AgvInfo>(x => x.devid == agvinfo.devid);
            //    var queryAgvList = AGVModel.AGVModels.Where(x => x.AGVStateServer.BatteryPower > 0 && x.agvinfo.maptype == agvNow.maptype
            //                && x.agvinfo.devid != agvNow.devid && x.AGVStateServer.BatteryPower <= GlobalValues.GetSetting().Lowbatteryvalve).ToList();// && x.TaskInfo == null
            //    foreach (var other_agvmodel in queryAgvList)
            //    {
            //        logclass.Push($"queryAgvList数量【{queryAgvList.Count()}】other_agvmodel【{other_agvmodel.agvinfo.devid}】");
            //        //其他占用充电桩的车，
            //        DeviceModel deviceModelCharge = DeviceModel.DeviceModels.FirstOrDefault(x => x.AgvDevid == other_agvmodel.agvinfo.devid && x.Station == other_agvmodel.AGVStateServer.AGVCurrentStation && x.DeviceType == deviceTypeEnum);
            //        //其他低电量车不在充电桩，那这台车就不充电
            //        if (deviceModelCharge == null) return b;
            //    }
            //}
            //if (AGVStateServer.BReadOnly_DI_3 == true) return b;

            var lists = DeviceModel.DeviceModels.Where(x => x.DeviceType == deviceTypeEnum && (x.AgvDevid == 0 || x.AgvDevid == agvinfo.devid)
                        && (x.MapType == agvinfo.maptype) && (x.AreaType == agvinfo.areatype || x.AreaType == 0)).OrderByDescending(a => a.AgvDevid);

            var tasks = GlobalValues.GetData().Query<TaskInfo>(x => x.tasktype == (int)TaskTypeEnum.Charge && x.isissued && (x.agvdevid == agvinfo.devid || x.agvdevid == 0)).OrderByDescending(a => a.agvdevid);
            foreach (var task in tasks)
            {
                //20260616,充电任务如果被禁用，车就不能接这个任务
                var chargeInfo = GlobalValues.GetData().FirstOrDefault<AgvChargeInfo>(x => x.devid == task.devid && x.isenable);
                if (chargeInfo == null) continue;

                var list = lists.FirstOrDefault(x => x.Devid == task.devid);
                if (list == null) continue;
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
            DeviceModel deviceModel = DeviceModel.DeviceModels.FirstOrDefault(x => x.AgvDevid == agvinfo.devid &&
                             x.Station == AGVStateServer.AGVCurrentStation && x.DeviceType == deviceTypeEnum);
            if (deviceModel != null)
            {
                Task.Delay(PineMath.TwoTime).Wait();
                b = true;
                return b;
            }
            //var lists = DeviceModel.DeviceModels.Where(x => x.DeviceType == deviceTypeEnum && x.Agvdevid == agvinfo.devid);

            var lists = DeviceModel.DeviceModels.Where(x => x.DeviceType == deviceTypeEnum && (x.AgvDevid == 0 || x.AgvDevid == agvinfo.devid)
               && (x.MapType == agvinfo.maptype) && (x.AreaType == agvinfo.areatype || x.AreaType == 0)).OrderByDescending(a => a.AgvDevid);


            foreach (var list in lists)
            {
                //20260616,休息任务如果被禁用，车就不能接这个任务
                var chargeInfo = GlobalValues.GetData().FirstOrDefault<AgvRestInfo>(x => x.devid == list.Devid && x.isenable);
                if (chargeInfo == null) continue;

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
            logclass.Push($"开始执行任务！任务号【{TaskInfo.taskid}】");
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
            logclass.Push($"开始下发规划路径站点！任务编号【{TaskInfo.taskid}】");
            while (WalkingModel.walkingRoutePackage.Count(x => x.isIssue == false) > 0 && IsWalking)
            {
                #region 20260617   中止充电休息任务，接其他任务
                if ((TaskInfo.tasktype == (int)TaskTypeEnum.Charge && !LowBatteryCharging) || TaskInfo.tasktype == (int)TaskTypeEnum.Rest)
                {
                    GlobalValues.GetTaskProcessModel().TaskAllocation();
                    Task.Delay(PineMath.MaxTime).Wait();
                    var searchtask = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.isissued && x.agvdevid == agvinfo.devid && x.tasktype != (int)TaskTypeEnum.Charge && x.tasktype != (int)TaskTypeEnum.Rest);
                    if (searchtask != null)
                    {
                        //WalkAchieve_InAdvance();//20250620测试  
                        return;
                    }
                }
                #endregion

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
                queueb = GlobalValues.GetQueueModel().QueryPosition_Normal(agvinfo.devid, agvStationInfo.grps, true, ref pos);
                if (pos != 1)
                {
                    logclass.Push($"队列中...");
                }
                #region 避让逻辑  20240717
                if (pos != 1)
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
                //logclass.Push($"准备下发站点【{CurrentStationPackage.station}-{BackStationStation.station}】任务编号【{TaskInfo.taskid}】");
                logclass.Push($"准备下发站点【{BackStationStation.station}-{CurrentStationPackage.station}】任务编号【{TaskInfo.taskid}】");

                isIssued = WalkedStatus(CurrentStationPackage.station, BackStationStation.station, ref taskid);
                if (isIssued)
                {
                    taskid = null;
                    isAvoid = true;
                    WalkingModel.Enqueue(CurrentStationPackage);//20240702  新版添加
                    PathViewModel.Path_Queued(CurrentStationPackage.station);
                    //标记站点已经下发
                    CurrentStationPackage.isIssue = true;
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
                                    //logclass.Push($"执行方法【{actionname}】任务编号：【{TaskInfo.taskid}】高度信息：【{taskActionDetail.height}】前置高度：【{taskActionDetail.frontheight}】");
                                    logclass.Push($"执行方法【{actionname}】任务编号【{TaskInfo.taskid}】");

                                    for (int i = 0; i < 3; i++)
                                    {
                                        if (!GlobalValues.isClosing || !IsWalking) break;
                                        taskActionDetail.iscomplete = taskActionDetail.action == 0 ? false : WalkingModel.LoadAction(taskActionDetail);
                                        if (taskActionDetail.iscomplete) break;
                                        Task.Delay(PineMath.MidTime).Wait();
                                    }
                                    taskActionDetail.completetime = StringProcess.NowTime3;

                                    logclass.Push($"执行方法【{actionname}】结束，结果【{taskActionDetail.iscomplete}】任务编号【{TaskInfo.taskid}】");
                                    if (!taskActionDetail.iscomplete && taskActionDetail.action != 0)
                                    {
                                        IsWalking = false;
                                        IsStartUP = false;
                                        AGVViewModel.DispatchAlarm = true;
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
                                                    //b = EarlyAvoidance(agvStationInfo);
                                                    if (CurrentStationPackage.station == AGVStateServer.AGVCurrentStation)
                                                    {
                                                        logclass.Push($"执行方法【1-提前避让】");
                                                        b = EarlyAvoidance(agvStationInfo);
                                                        Task.Delay(PineMath.TwoTime).Wait();
                                                    }
                                                    break;
                                                case StationActionEnum.ReleaseAGVQueue:
                                                    if (CurrentStationPackage.station == AGVStateServer.AGVCurrentStation)
                                                    {
                                                        b = ReleaseAGVQueue();
                                                        logclass.Push($"执行方法【2-释放队列】");
                                                        //Task.Delay(PineMath.MaxTime).Wait();//延时，吹风
                                                        Task.Delay(PineMath.MaxTime).Wait();//延时，吹风

                                                    }
                                                    break;
                                                case StationActionEnum.IsCloseCallFloor:
                                                    b = IsCloseCallFloor(agvStationInfo, CurrentStationPackage.index);
                                                    break;
                                                case StationActionEnum.WriteTargetFloor:
                                                    b = WriteTargetFloor(agvStationInfo, CurrentStationPackage.index);
                                                    break;
                                                case StationActionEnum.CloseDoor:
                                                    b = CloseDoor(agvStationInfo, CurrentStationPackage.index);
                                                    break;
                                                case StationActionEnum.OpenDoor:
                                                    b = OpenDoor(agvStationInfo, CurrentStationPackage.index);
                                                    break;
                                                case StationActionEnum.WriteNextFloor:
                                                    b = WriteNextFloor(CurrentStationPackage.index);
                                                    break;
                                                case StationActionEnum.SwitchMap:
                                                    b = SwitchMap(CurrentStationPackage.index);
                                                    break;
                                                case StationActionEnum.ReleaseCloseDoor:
                                                    b = ReleaseCloseDoor(agvStationInfo);
                                                    break;
                                                case StationActionEnum.ReleaseOpenDoor:
                                                    b = ReleaseOpenDoor(agvStationInfo);
                                                    break;
                                                case StationActionEnum.CloseCallFloor:
                                                    b = CloseCallFloor(agvStationInfo);
                                                    break;
                                                case StationActionEnum.OpenDoorOne:
                                                    b = OpenDoorOne(agvStationInfo);
                                                    break;
                                                case StationActionEnum.CloseDoorOne:
                                                    b = CloseDoorOne(agvStationInfo);
                                                    break;
                                                case StationActionEnum.ApplyDt:
                                                    b = ApplyDt(agvStationInfo, CurrentStationPackage.index);
                                                    break;
                                                case StationActionEnum.LeaveRest://15-离开充电区
                                                    //b = LeaveRest(agvStationInfo);
                                                    //Task.Delay(PineMath.MaxTime).Wait();//延时
                                                    if (CurrentStationPackage.station == AGVStateServer.AGVCurrentStation)
                                                    {
                                                        logclass.Push($"执行方法【15-离开充电区】");
                                                        b = LeaveRest(agvStationInfo);
                                                        Task.Delay(PineMath.MaxTime).Wait();//延时
                                                    }
                                                    break;
                                                case StationActionEnum.StationStop://16-站点停顿
                                                    if (CurrentStationPackage.station == AGVStateServer.AGVCurrentStation)
                                                    {
                                                        logclass.Push($"执行方法【16-站点停顿】");
                                                        b = true;
                                                        //Task.Delay(PineMath.MaxTime).Wait();
                                                    }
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
        /// 播放音频（报错/提示/报警）
        /// </summary>
        /// <param name="audioName">音频名称</param>
        /// <param name="isLoop">是否循环</param>
        /// <returns>是否成功</returns>
        public bool OpenAudio_202605(string audioName, bool isLoop)
        {
            try
            {
                // 1. 空值判断
                if (string.IsNullOrWhiteSpace(audioName))
                {
                    logclass.Push($"播放音频失败：音频名称为空");
                    return false;
                }

                // 2. 异步/超时安全调用
                var result = Task.Run(() =>
                    AGVStateServer.AGVWebAPI.OpenAudio(audioName, isLoop)
                ).Wait(TimeSpan.FromMilliseconds(500)); // 500ms 超时

                // 3. 记录日志
                logclass.Push($"播放音频【{audioName}】，循环={isLoop}，结果={result}");

                return result;
            }
            catch (Exception ex)
            {
                // 4. 异常不上抛
                logclass.Push($"播放音频异常：{ex.Message}");
                return false;
            }
        }

        /// <summary>
        ///  音频  20250714
        /// </summary>
        /// <param name="isloop"></param>
        /// <returns></returns>
        public bool openAudio(bool isloop)
        {
            var names = GlobalValues.GetSetting().AudioName;
            return AGVStateServer.AGVWebAPI.OpenAudio(names, isloop);
        }
 

        /// <summary>
        /// 不播放音频  20240910
        /// </summary>
        /// <returns></returns>
        private bool open_Audio_cancel()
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
                //var nextpackage = WalkingModel.walkingRoutePackage.FirstOrDefault(x => x.isIssue == false);
                //var nextstation = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == nextpackage.station);
                //if (nextstation == null) return b;
                //if (nextstation.station == 148)
                //{
                //    b = true;
                //}

                if (TaskInfo.tasktype == (int)TaskTypeEnum.Charge || TaskInfo.tasktype == (int)TaskTypeEnum.Rest || TaskInfo.tasktype != (int)TaskTypeEnum.out_kt)
                {
                    b = true;
                }
                else
                {
                    string devid = TaskInfo.devidput;
                    var list = GlobalValues.GetAgvLocationInfos().FirstOrDefault(x => x.devid == devid);
                    if (list == null)
                    {
                        logclass.Push($"站点方法：EarlyAvoidance-未找到编号-{devid}数据信息!");
                    }
                    else
                    {
                        var lists = StringProcess.Split(agvStationInfo.availablestring1);//查询站点
                        if (lists.Contains($"{list.station}"))//若查询站点包括动作站点
                        {
                            var stationinfo = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == list.station);
                            if (stationinfo == null)
                            {
                                logclass.Push($"站点方法：EarlyAvoidance-未找到站点-{list.station}数据信息!");
                            }
                            else
                            {
                                int pos = 0; 
                                GlobalValues.GetQueueModel().QueryPosition_Normal(agvinfo.devid, stationinfo.grps, true, ref pos);
                                b = pos == 1;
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
        /// <summary>
        /// 是否关闭点位信号
        /// </summary>
        /// <param name="agvStationInfo"></param>
        /// <returns></returns>
        private bool IsCloseCallFloor(AgvStationInfo agvStationInfo,int index)
        {
            bool b = false;
            try
            {
                logclass.Push($"执行方法【是否关闭点位信号】");

                //根据当前站点绑定的设备编号找到电梯数据
                var l = GlobalValues.GetAgvLocationInfos().FirstOrDefault(x => x.devid == agvStationInfo.availablestring1);
                if(l == null)
                {
                    logclass.Push($"未找到设备编号为：{agvStationInfo.availablestring1} 相关信息!");
                    return b;
                }
                index++;
                var item = WalkingModel.walkingRoutePackage.FirstOrDefault(x => x.index == index);
                if(item == null)
                {
                    logclass.Push($"路线规格异常未找到序号为：{index} 信息!");
                    return b;
                }
                if(item.station!=l.station)
                {
                    b=true;
                    return b;
                }
                if (string.IsNullOrEmpty(l.points))
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                var ps = StringProcess.SplitInt(l.points);
                if (ps.Count < l.pointscount)
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                bool? b1 = GlobalValues.ProcessPoint(ps[4], ReadOrWriteType.WriteOrRead, false, out object retvalue);
                bool? b2 = GlobalValues.ProcessPoint(ps[5], ReadOrWriteType.WriteOrRead, false, out retvalue);
                b = b1 == true && b2 == true;
            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：IsCloseCallFloor-{ex.Message}!");
            }
            return b;
        }

        /// <summary>
        /// 关闭点位信号
        /// </summary>
        /// <param name="agvStationInfo"></param>
        /// <returns></returns>
        private bool CloseCallFloor(AgvStationInfo agvStationInfo)
        {
            bool b = false;
            try
            {
                logclass.Push($"执行方法【关闭楼层点位】");

                //根据当前站点绑定的设备编号找到电梯数据
                var l = GlobalValues.GetAgvLocationInfos().FirstOrDefault(x => x.devid == agvStationInfo.availablestring1);
                if (l == null)
                {
                    logclass.Push($"未找到设备编号为：{agvStationInfo.availablestring1} 相关信息!");
                    return b;
                }
                if (string.IsNullOrEmpty(l.points))
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                var ps = StringProcess.SplitInt(l.points);
                if (ps.Count < l.pointscount)
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                bool? b1 = GlobalValues.ProcessPoint(ps[4], ReadOrWriteType.WriteOrRead, false, out object retvalue);
                bool? b2 = GlobalValues.ProcessPoint(ps[5], ReadOrWriteType.WriteOrRead, false, out retvalue);
                b = b1 == true && b2 == true;
            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：CallFloor-{ex.Message}!");
            }
            return b;
        }
        /// <summary>
        /// 写入目标楼层
        /// </summary>
        /// <param name="agvStationInfo"></param>
        /// <returns></returns>
        private bool WriteTargetFloor(AgvStationInfo agvStationInfo, int index)
        {
            bool b = false;
            try
            {
                logclass.Push($"执行方法【写入目标楼层】");
                //根据当前站点绑定的设备编号找到电梯数据
                var l = GlobalValues.GetAgvLocationInfos().FirstOrDefault(x => x.devid == agvStationInfo.availablestring1);
                if (l == null)
                {
                    logclass.Push($"未找到设备编号为：{agvStationInfo.availablestring1} 相关信息!");
                    return b;
                }
                index++;
                var item = WalkingModel.walkingRoutePackage.FirstOrDefault(x => x.index == index);
                if (item == null)
                {
                    logclass.Push($"路线规格异常未找到序号为：{index} 信息!");
                    return b;
                }
                if (item.station != l.station)
                {
                    b = true;
                    return b;
                }
                if (string.IsNullOrEmpty(l.points))
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                var ps = StringProcess.SplitInt(l.points);
                if (ps.Count < l.pointscount)
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                //写入目标楼层
                bool? b1 = GlobalValues.ProcessPoint(ps[agvStationInfo.availableint2], ReadOrWriteType.WriteOrRead, true, out object retvalue);
                if (b1 == true)
                {
                    b = true;
                    Task.Delay(PineMath.MaxMaxTime).Wait();
                }
            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：WriteTargetFloor-{ex.Message}!");
            }
            return b;
        }
        /// <summary>
        /// 关闭电梯门
        /// </summary>
        /// <param name="agvStationInfo"></param>
        /// <returns></returns>
        private bool  CloseDoor(AgvStationInfo agvStationInfo, int index)
        {
            bool b = false;
            try
            {
                logclass.Push($"执行方法【关闭电梯门】");
                //根据当前站点绑定的设备编号找到电梯数据
                var l = GlobalValues.GetAgvLocationInfos().FirstOrDefault(x => x.devid == agvStationInfo.availablestring1);
                if (l == null)
                {
                    logclass.Push($"未找到设备编号为：{agvStationInfo.availablestring1} 相关信息!");
                    return b;
                }
                index++;
                var item = WalkingModel.walkingRoutePackage.FirstOrDefault(x => x.index == index);
                if (item == null)
                {
                    logclass.Push($"路线规格异常未找到序号为：{index} 信息!");
                    return b;
                }
                if (item.station != l.station)
                {
                    b = true;
                    return b;
                }
                if (string.IsNullOrEmpty(l.points))
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                var ps = StringProcess.SplitInt(l.points);
                if (ps.Count < l.pointscount)
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                //关闭开门信号
                bool? b2 = GlobalValues.ProcessPoint(ps[0], ReadOrWriteType.WriteOrRead, false, out object retvalue);
                //打开关门信号
                bool? b1 = GlobalValues.ProcessPoint(ps[1], ReadOrWriteType.WriteOrRead, true, out retvalue);
                bool? b3 = GlobalValues.ProcessPoint(ps[3], ReadOrWriteType.Read, true, out retvalue);
                b = b2 == true && b1 == true && b3 == true;
            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：CloseDoor-{ex.Message}!");
            }
            return b;
        }

        /// <summary>
        /// 无条件关闭电梯门
        /// </summary>
        /// <param name="agvStationInfo"></param>
        /// <returns></returns>
        private bool CloseDoorOne(AgvStationInfo agvStationInfo)
        {
            bool b = false;
            try
            {
                logclass.Push($"执行方法【无条件关闭电梯门】");
                //根据当前站点绑定的设备编号找到电梯数据
                var l = GlobalValues.GetAgvLocationInfos().FirstOrDefault(x => x.devid == agvStationInfo.availablestring1);
                if (l == null)
                {
                    logclass.Push($"未找到设备编号为：{agvStationInfo.availablestring1} 相关信息!");
                    return b;
                }
                if (string.IsNullOrEmpty(l.points))
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                var ps = StringProcess.SplitInt(l.points);
                if (ps.Count < l.pointscount)
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                //关闭开门信号
                bool? b2 = GlobalValues.ProcessPoint(ps[0], ReadOrWriteType.WriteOrRead, false, out object retvalue);
                //打开关门信号
                bool? b1 = GlobalValues.ProcessPoint(ps[1], ReadOrWriteType.WriteOrRead, true, out retvalue);
                bool? b3 = GlobalValues.ProcessPoint(ps[3], ReadOrWriteType.Read, true, out retvalue);
                b = b2 == true && b1 == true && b3 == true;
            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：CloseDoorOne-{ex.Message}!");
            }
            return b;
        }
        /// <summary>
        /// 打开电梯门
        /// </summary>
        /// <param name="agvStationInfo"></param>
        /// <returns></returns>
        private bool OpenDoor(AgvStationInfo agvStationInfo, int index)
        {
            bool b = false;
            try
            {
                logclass.Push($"执行方法【打开电梯门】");
                //根据当前站点绑定的设备编号找到电梯数据
                var l = GlobalValues.GetAgvLocationInfos().FirstOrDefault(x => x.devid == agvStationInfo.availablestring1);
                if (l == null)
                {
                    logclass.Push($"未找到设备编号为：{agvStationInfo.availablestring1} 相关信息!");
                    return b;
                }
                index++;
                var item = WalkingModel.walkingRoutePackage.FirstOrDefault(x => x.index == index);
                if (item == null)
                {
                    logclass.Push($"路线规格异常未找到序号为：{index} 信息!");
                    return b;
                }
                if (item.station != l.station)
                {
                    b = true;
                    return b;
                }
                if (string.IsNullOrEmpty(l.points))
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                var ps = StringProcess.SplitInt(l.points);
                if (ps.Count < l.pointscount)
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                //关闭关门信号
                bool? b2 = GlobalValues.ProcessPoint(ps[1], ReadOrWriteType.WriteOrRead, false, out object retvalue);
                //打开开门信号
                bool? b1 = GlobalValues.ProcessPoint(ps[0], ReadOrWriteType.WriteOrRead, true, out retvalue);
                bool? b3 = GlobalValues.ProcessPoint(ps[2], ReadOrWriteType.Read, true, out retvalue);
                b = b2 == true && b1 == true && b3 == true;

            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：OpenDoor-{ex.Message}!");
            }
            return b;
        }
        /// <summary>
        /// 无条件打开电梯门
        /// </summary>
        /// <param name="agvStationInfo"></param>
        /// <returns></returns>
        private bool OpenDoorOne(AgvStationInfo agvStationInfo)
        {
            bool b = false;
            try
            {
                logclass.Push($"执行方法【无条件打开电梯门】");
                //根据当前站点绑定的设备编号找到电梯数据
                var l = GlobalValues.GetAgvLocationInfos().FirstOrDefault(x => x.devid == agvStationInfo.availablestring1);
                if (l == null)
                {
                    logclass.Push($"未找到设备编号为：{agvStationInfo.availablestring1} 相关信息!");
                    return b;
                }
                if (string.IsNullOrEmpty(l.points))
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                var ps = StringProcess.SplitInt(l.points);
                if (ps.Count < l.pointscount)
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                //关闭关门信号
                bool? b2 = GlobalValues.ProcessPoint(ps[1], ReadOrWriteType.WriteOrRead, false, out object retvalue);
                //打开开门信号
                bool? b1 = GlobalValues.ProcessPoint(ps[0], ReadOrWriteType.WriteOrRead, true, out retvalue);
                bool? b3 = GlobalValues.ProcessPoint(ps[2], ReadOrWriteType.Read, true, out retvalue);
                b = b2 == true && b1 == true && b3 == true;

            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：OpenDoorOne-{ex.Message}!");
            }
            return b;
        }
        /// <summary>
        /// 释放关闭电梯门
        /// </summary>
        /// <param name="agvStationInfo"></param>
        /// <returns></returns>
        private bool ReleaseCloseDoor(AgvStationInfo agvStationInfo)
        {
            bool b = false;
            try
            {
                logclass.Push($"执行方法【释放关闭电梯门】");
                //根据当前站点绑定的设备编号找到电梯数据
                var l = GlobalValues.GetAgvLocationInfos().FirstOrDefault(x => x.devid == agvStationInfo.availablestring1);
                if (l == null)
                {
                    logclass.Push($"未找到设备编号为：{agvStationInfo.availablestring1} 相关信息!");
                    return b;
                }
                if (string.IsNullOrEmpty(l.points))
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                var ps = StringProcess.SplitInt(l.points);
                if (ps.Count < l.pointscount)
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                //关闭关门信号
                bool? b1 = GlobalValues.ProcessPoint(ps[1], ReadOrWriteType.WriteOrRead, false, out object retvalue);
                b = b1 == true;
            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：ReleaseCloseDoor-{ex.Message}!");
            }
            return b;
        }
        /// <summary>
        /// 释放打开电梯门
        /// </summary>
        /// <param name="agvStationInfo"></param>
        /// <returns></returns>
        private bool ReleaseOpenDoor(AgvStationInfo agvStationInfo)
        {
            bool b = false;
            try
            {
                logclass.Push($"执行方法【释放打开电梯门】");
                //根据当前站点绑定的设备编号找到电梯数据
                var l = GlobalValues.GetAgvLocationInfos().FirstOrDefault(x => x.devid == agvStationInfo.availablestring1);
                if (l == null)
                {
                    logclass.Push($"未找到设备编号为：{agvStationInfo.availablestring1} 相关信息!");
                    return b;
                }
                if (string.IsNullOrEmpty(l.points))
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                var ps = StringProcess.SplitInt(l.points);
                if (ps.Count < l.pointscount)
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                //关闭开门信号
                bool? b1 = GlobalValues.ProcessPoint(ps[0], ReadOrWriteType.WriteOrRead, false, out object retvalue);
                b = b1 == true;
            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：ReleaseOpenDoor-{ex.Message}!");
            }
            return b;
        }
        /// <summary>
        /// 写入下一个站点楼层
        /// </summary>
        /// <param name="agvStationInfo"></param>
        /// <returns></returns>
        private bool WriteNextFloor(int index)
        {
            bool b = false;
            try
            {
                logclass.Push($"执行方法【写入下一个站点楼层】");
                //根据当前站点绑定的设备编号找到电梯数据
                index++;
                var item = WalkingModel.walkingRoutePackage.FirstOrDefault(x => x.index == index);
                var agvStationInfo=GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == item?.station);
                var l = GlobalValues.GetAgvLocationInfos().FirstOrDefault(x => x.devid == agvStationInfo?.availablestring1);
                if (l == null)
                {
                    logclass.Push($"未找到设备编号为：{agvStationInfo.availablestring1} 相关信息!");
                    return b;
                }
                if (string.IsNullOrEmpty(l.points))
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                var ps = StringProcess.SplitInt(l.points);
                if (ps.Count < l.pointscount)
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                //写入目标楼层
                bool? b1 = GlobalValues.ProcessPoint(ps[agvStationInfo.availableint2], ReadOrWriteType.WriteOrRead, true, out object retvalue);
                if (b1 == true)
                {
                    b = true;
                    Task.Delay(PineMath.MaxMaxTime).Wait();
                }
            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：WriteNextFloor-{ex.Message}!");
            }
            return b;
        }
        /// <summary>
        /// 切换地图
        /// </summary>
        /// <param name="index"></param>
        /// <returns></returns>
        private bool SwitchMap(int index)
        {
            bool b = false;
            try
            {
                logclass.Push($"执行方法【切换地图】");
                //根据当前站点绑定的设备编号找到电梯数据
                index++;
                var item = WalkingModel.walkingRoutePackage.FirstOrDefault(x => x.index == index);
                var agvStationInfo = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == item?.station);
                if (agvStationInfo == null)
                {
                    logclass.Push($"未找到下一个站点信息为：{agvStationInfo.availablestring1} 相关信息!");
                    return b;
                }
                logclass.Push($"执行方法【切换地图】-当前地图名称：{AGVStateServer.CurrentMapName}-当前地图载入状态：{AGVStateServer.AGVMapLoadState}");
                if (AGVStateServer.CurrentMapName== agvStationInfo.availableint1&& AGVStateServer.AGVMapLoadState== AGVMapLoadStateEnum.LoadMapSucceed)
                {
                    b = true;
                }
                else
                {
                    if(AGVStateServer.CurrentMapName != agvStationInfo.availableint1)
                    {
                        AGVStateServer.ModbusPine.WriteUshort(28, new ushort[] { (ushort)agvStationInfo.availableint1 });
                    }
                }
            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：SwitchMap-{ex.Message}!");
            }
            return b;
        }
        /// <summary>
        /// 如果进入电梯需要申请最终站点里面的组
        /// </summary>
        /// <param name="agvStationInfo"></param>
        /// <returns></returns>
        private bool ApplyDt(AgvStationInfo agvStationInfo, int index)
        {
            bool b = false;
            try
            {
                logclass.Push($"执行方法【如果进入电梯需要申请最终站点里面的组】");
                int number = 10+ index;
                var item=WalkingModel.walkingRoutePackage.FirstOrDefault(x => x.index>= index&&x.index<= number && x.station== agvStationInfo.finalsite);
                if (item == null)
                {
                    logclass.Push($"不进入设定最终站点-{agvStationInfo.finalsite}");
                    b = true;
                    return b;
                }

                var list = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == agvStationInfo.finalsite);
                if(list == null)
                {
                    logclass.Push($"未找到最终站点-{agvStationInfo.finalsite}相关数据信息");
                    return b;
                }
                int pos = 0;
                GlobalValues.GetQueueModel().QueryPosition_Normal(agvinfo.devid, list.grps, true, ref pos);
                b = pos==1;
                logclass.Push($"最终站点-{agvStationInfo.finalsite}组申请结果-{b}");
            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：ApplyDt-{ex.Message}!");
            }
            return b;
        }

        /// <summary>
        /// 15-离开充电区
        /// </summary>
        /// <param name="agvStationInfo"></param>
        /// <returns></returns>
        private bool LeaveRest(AgvStationInfo agvStationInfo)
        {
            bool b = false;
            try
            {
                var nextpackage = WalkingModel.walkingRoutePackage.FirstOrDefault(x => x.isIssue == false);
                var nextstation = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == nextpackage.station);
                if (nextstation == null) return b;

                var chargePoint = GlobalValues.GetData().FirstOrDefault<AgvChargeInfo>(x => x.station == nextstation.station);//下个站点是充电桩
                if (chargePoint != null)
                {
                    logclass.Push($"AGV准备进入充电桩");
                    b = agvsuperclass.W_four123(1);
                    logclass.Push($"充电推杆伸出到位");
                    return b;
                }
                else
                {
                    logclass.Push($"AGV准备离开充电桩");
                    b = agvsuperclass.W_four123(2);
                    logclass.Push($"充电推杆缩回到位");
                    return b;
                }
            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：ApplyDt-{ex.Message}!");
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
            //string log = $"{agvinfo.devid} 小车已下发站点-【{currentstation}】,起点【{BackStationStation?.station}】，任务号【{taskid}】任务编号：【{TaskInfo.taskid}】";
            string log = $"【{agvinfo.devid}号AGV】，起点【{BackStationStation?.station}】，已下发站点【{currentstation}】,任务编号【{TaskInfo.taskid}】";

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
                if (stations.Contains(AGVStateServer.AGVCurrentStation) && (AGVStateServer.AGVNavigatingState == AGVNavigateStateEnum.Arrived))
                {
                    ExecuteAction = FinishTask;
                    logclass.Push($"AGV准备结束任务 站点【{BackStationStation.station}】任务编号【{TaskInfo.taskid}】");
                    break;
                }
                Task.Delay(PineMath.MaxTime).Wait();
            }
        }

        /// <summary>
        /// 提前结束[休息/充电]任务  20250620
        /// </summary>
        private void WalkAchieve_InAdvance()
        {
            while (GlobalValues.isClosing && IsWalking)
            {
                ExecuteAction = FinishTask;
                logclass.Push($"【检索到新任务, AGV电量充足，提前中止休息/充电任务】");
                break;
            }
        }

        public void FinishTask()
        {
            UpdateFinsishTaskTaskState(TaskStateEnum.Served);
        }
    }
}
