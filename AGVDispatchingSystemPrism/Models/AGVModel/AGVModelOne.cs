using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Interop;

namespace AGVDispatchingSystemPrism.Models
{
    public partial class AGVModel
    {
        /// <summary>
        /// 启用
        /// </summary>
        public void StartUpAGV()
        {
            lock ("StartUpAGV")
            {
                bool? b = AGVTask?.IsCompleted;
                if (b == false)
                {
                    logclass.Push($"当前AGV时钟未结束，请等待AGV线程结束！");
                    GrowlModel.Warning("当前AGV时钟未结束，请等待AGV线程结束！");
                }
                else
                {
                    if (!IsStartUP)
                    {
                        IsStartUP = true;
                        IsWalking = true;
                        Task.Delay(PineMath.MaxTime).Wait();
                        AGVTask = Task.Factory.StartNew(AGVTimerFun, TaskCreationOptions.LongRunning);
                        logclass.Push($"【启动AGV任务时钟线程】");
                    }
                }
            }
        }

        /// <summary>
        /// 停用，终止AGV任务时钟线程
        /// </summary>
        public void StopAGV()
        {
            lock ("StartUpAGV")
            {
                if (IsStartUP)
                {
                    IsWalking = false;
                    IsStartUP = false;
                    Task.Delay(PineMath.MaxTime).Wait();
                    logclass.Push($"【终止AGV任务时钟线程】");
                }
            }
        }

        /// <summary>
        /// AGV线程
        /// </summary>
        private void AGVTimerFun()
        {
            ReturnInitial();
            OccupyDeviceTypeClass();
            while (GlobalValues.isClosing && IsStartUP)
            {
                try
                {
                    if (AGVStateServer.Connected)
                    {
                        if (!Exception(out string msg))
                        {
                            MessagePush(true);
                            if (IsWalking)
                            {
                                ExecuteAction?.Invoke();
                            }
                        }
                        else
                        {
                            MessagePush(false,msg);
                        }
                    }
                }
                catch (Exception ex)
                {
                    logclass.Push($"AGV线程出现错误：【{ex.Message}】");
                }
                Task.Delay(PineMath.MaxTime).Wait();
            }
            logclass.Push($"AGV任务时钟线程停止：【{agvinfo.devid}】");
        }

        private bool Exception(out string msg)
        {
            msg = null;
            //对应AGV类型
            if (agvsuperclass == null)
            {
                logclass.Push($"AGV没有绑定AGV类型!");
                AGVViewModel.DispatchAlarm = true;
                msg = "AGV没有绑定AGV类型!";
                return true;
            }
            //var AGVInofo = GlobalValues.GetData().FirstOrDefault<AgvInfo>(x => x.devid == agvinfo.devid);
            //if (AGVInofo == null)
            //{
            //    logclass.Push($"未找到AGV编号：{agvinfo.devid}数据信息!");
            //    AGVViewModel.DispatchAlarm = true;
            //    msg = $"未找到AGV编号：{agvinfo.devid}数据信息!";
            //    return true;
            //}
            //else
            //{
            //    agvinfo = AGVInofo;
            //}

            //高度对比容易导致报错
            //bool islift = agvsuperclass.IsForkLift((float)agvinfo.currentheight, agvinfo.iscurrentlift);
            //if(!islift)
            //{
            //    logclass.Push($"当前AGV举升状态与AGV记录数据不一致!");
            //    AGVViewModel.DispatchAlarm = true;
            //    msg = "当前AGV举升状态与AGV记录数据不一致!";
            //    return true;
            //}
            //AGV是否确认定位
            if (AGVStateServer.AGVLocatingState == AGVLocateStateEnum.LocateDone)
            {
                bool b = AGVStateServer.QueHome();
                if (!b)
                {
                    logclass.Push($"AGV确认定位!");
                    AGVViewModel.DispatchAlarm = true;
                    msg = "AGV确认定位!";
                    return true;
                }
            }
            //AGV导航状态
            if (AGVStateServer.AGVNavigatingState != AGVNavigateStateEnum.Arrived
                && AGVStateServer.AGVNavigatingState != AGVNavigateStateEnum.None
                && AGVStateServer.AGVNavigatingState != AGVNavigateStateEnum.Canceled
                && AGVStateServer.AGVNavigatingState != AGVNavigateStateEnum.Failed)
            {
                logclass.Push($"AGV被手动导航，状态异常【{AGVStateServer.AGVNavigatingState}】，请重新搜索任务");
                msg = $"AGV被手动导航，状态异常【{AGVStateServer.AGVNavigatingState}】，请重新搜索任务";
                StopAGV();
                return true;
            }
            //执行的时候没有在站点上 这里需要报错信息显示
            if (AGVStateServer.AGVCurrentStation == 0)
            {
                logclass.Push($"【AGV没有停在站点上】");
                AGVViewModel.DispatchAlarm = true;
                RestTime = DateTime.Now;
                msg = "【AGV没有停在站点上】";
                return true;
            }
            return false;
        }
        private void MessagePush(bool isalarm, string msg = null)
        {
            if (SystemAlarm != isalarm)
            {
                if (!isalarm)
                {
                    var ts = DateTime.Now - AlarmTime;
                    int alarmtime = ts.Minutes * 60 + ts.Seconds;
                    if (GlobalValues.GetSetting().AlarmTime >= alarmtime)
                    {
                        return;
                    }
                }
                AgvAlarmRecordInfo agvAlarmRecordInfo = new AgvAlarmRecordInfo()
                {
                    devid = agvinfo.devid,
                    agvip = agvinfo.agvip,
                    systemtype = (int)SystemType.Two,
                    isnormal = isalarm,
                    msg = msg,
                    createtime = StringProcess.NowTime,
                };
                GlobalValues.GetData().Insert<AgvAlarmRecordInfo>(agvAlarmRecordInfo);
            }
            SystemAlarm = isalarm;
            AlarmTime = DateTime.Now;
        }
        /// <summary>
        /// 还原状态
        /// </summary>
        private void ReturnInitial()
        {
            ExecuteAction = ApplyTask;
            TaskInfo = null;
            ReleaseAGVQueue();
            RestTime = DateTime.Now;
        }

        /// <summary>
        /// 清空AGV队列信息
        /// </summary>
        /// <returns></returns>
        public bool ReleaseAGVQueue()
        {
           
            if (AGVStateServer.AGVCurrentStation != 0)
            {
                var station = GlobalValues.GetAgvStationInfos().FirstOrDefault(x=>x.station== AGVStateServer.AGVCurrentStation);
                if (station != null)
                {
                    int pos = 0;
                    GlobalValues.GetQueueModel().QueryPosition_Normal(agvinfo.devid, station.grps, true, ref pos);
                }
                GlobalValues.GetQueueModel().ReleaseAllGroups4Device(agvinfo.devid, AGVStateServer.AGVCurrentStation);
            }
            return true;
        }

        /// <summary>
        /// 提前占有设备(休息区以及充电站)
        /// </summary>
        public void OccupyDeviceTypeClass()
        {
            var deviceTypeClasses = DeviceModel.DeviceModels.Where(x => x.Station == AGVStateServer.AGVCurrentStation);
            if (deviceTypeClasses == null) return;
            foreach (var deviceTypeClass in deviceTypeClasses)
            {
                deviceTypeClass.AgvDevid = agvinfo.devid;
            }
        }

        public void ReleaseLowBattery()
        {
            LowBatteryCharging = false;
        }

        /// <summary>
        /// 更新任务状态
        /// </summary>
        /// <param name="taskState"></param>
        public void UpdateFinsishTaskTaskState(TaskStateEnum taskState)
        {
            try
            {
                if (TaskInfo == null) return;
                bool b = GlobalValues.GetTaskProcessModel().UpdateTaskState(agvinfo.devid, TaskInfo, taskState);
                if (b)
                {
                    logclass.Push($"手动状态：【{taskState}】-任务编号：【{TaskInfo.taskid}】更新任务状态-【{taskState}】结果为：【{b}】!");
                    WalkingModel.ReturnInitial();
                    ReturnInitial();
                }

            }
            catch (Exception ex)
            {
                logclass.Push($"任务编号：【{TaskInfo.taskid}】更新任务状态-【{taskState}】报错：【{ex.Message}】!");
            }
        }

        public List<int> GetCoincidenceStation(int station)
        {
            List<int> stations = new List<int>();
            stations.Add(station);
            var stationinfo = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == station);
            if (stationinfo != null)
            {
                double xminvalue = stationinfo.x - GlobalValues.GetSetting().DistanceDifference;
                double xmaxvalue = stationinfo.x + GlobalValues.GetSetting().DistanceDifference;
                double yminvalue = stationinfo.y - GlobalValues.GetSetting().DistanceDifference;
                double ymaxvalue = stationinfo.y + GlobalValues.GetSetting().DistanceDifference;
                var stationinfos = GlobalValues.GetAgvStationInfos().Where(x => x.x >= xminvalue && x.x <= xmaxvalue && x.y >= yminvalue && x.y <= ymaxvalue);
                foreach (var item in stationinfos)
                {
                    if (stations.Contains(item.station)) continue;
                    stations.Add(item.station);
                }
            }
            return stations;
        }
    }
}
