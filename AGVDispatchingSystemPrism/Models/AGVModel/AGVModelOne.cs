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
        /// 启动本车的 AGV 时钟线程：上电/恢复调度时调用。
        /// 先检查上一轮线程是否真的结束（AGVTask.IsCompleted），未结束则拒绝重复启动；
        /// 已结束才置 IsStartUP/IsWalking=true 并起一个 LongRunning 的 AGVTimerFun 常驻任务。
        /// 加锁是为了避免界面/定时器/其他调度同时点"启动"时起出两个时钟线程。
        /// </summary>
        public void StartUpAGV()
        {
            lock ("StartUpAGV")
            {
                bool? b = AGVTask?.IsCompleted;
                // b==false 说明旧线程还在跑（例如仍在执行某个车体动作），此时重复启动会让同一台车被两个循环驱动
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
                        // 先过一个调度周期再起线程，避免刚置位就立即进入循环、状态尚未稳定
                        Task.Delay(PineMath.MaxTime).Wait();
                        AGVTask = Task.Factory.StartNew(AGVTimerFun, TaskCreationOptions.LongRunning);
                        logclass.Push($"【启动AGV任务时钟线程】");
                    }
                }
            }
        }

        /// <summary>
        /// 停用本车：把 IsWalking / IsStartUP 置 false，AGVTimerFun 的 while 条件不再成立，
        /// 当前周期的动作执行完后线程自行退出，不会强杀线程（避免动作做到一半被打断）。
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
        /// 本车的 AGV 时钟线程主体（每台车唯一，LongRunning）。
        /// 启动时先做一次初始化：ReturnInitial 把状态机切到"找活"、清空当前任务并释放站点队列；
        /// OccupyDeviceTypeClass 把车当前所在的充电桩/休息位标记为已被本车占用。
        /// 之后每个周期（PineMath.MaxTime 毫秒）：
        ///   1) 车体未连接则跳过（不推进状态机，防止断线时误判到达）；
        ///   2) Exception() 自检：车型是否绑定、是否确认定位、是否被手动导航、是否停在站点上；
        ///   3) 自检通过 -> MessagePush(true) 消警，并在 IsWalking 为真时调用 ExecuteAction（状态机推进一步）；
        ///   4) 自检失败 -> MessagePush(false,msg) 报警，本周期不推进（车停在原地等人工处理）。
        /// 异常只记录不抛出，避免一次异常把整台车的调度线程打死。
        /// </summary>
        private void AGVTimerFun()
        {
            ReturnInitial();
            OccupyDeviceTypeClass();
            while (GlobalValues.isClosing && IsStartUP)
            {
                try
                {
                    // 与车体的通讯中断时不做任何推进：此时读到的站点/导航状态都是旧值或 0，容易误判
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
                // 固定节拍：整个调度逻辑以 MaxTime 为基准周期，而不是事件驱动
                Task.Delay(PineMath.MaxTime).Wait();
            }
            logclass.Push($"AGV任务时钟线程停止：【{agvinfo.devid}】");
        }

        /// <summary>
        /// 每周期自检，返回 true 表示本车当前"不可调度"，调用方只报警不推进状态机。
        /// 检查顺序与含义：
        ///   1) 没绑定车型：无法执行任何车体动作，直接拦截；
        ///   2) 定位状态为 LocateDone 时主动下发"确认定位"指令(车体 API 2003)，下发失败则报警；
        ///   3) 导航状态不在 Arrived/None/Canceled/Failed 之内：说明有人用手持终端手动导航了车，
        ///      此时调度计划已失效，直接 StopAGV 并要求重新搜任务；
        ///   4) AGVCurrentStation==0：车没停在任何站点上（脱轨/被人推走），重置空闲计时并报警。
        /// 参数 msg 用于把失败原因带给 MessagePush 写入报警记录。
        /// </summary>
        /// <param name="msg">自检失败原因，成功时为 null</param>
        /// <returns>true=存在异常需拦截调度；false=一切正常</returns>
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
            //AGV导航状态：只有"已到达/无导航/被取消/失败"这四种才算车处于可控状态
            if (AGVStateServer.AGVNavigatingState != AGVNavigateStateEnum.Arrived
                && AGVStateServer.AGVNavigatingState != AGVNavigateStateEnum.None
                && AGVStateServer.AGVNavigatingState != AGVNavigateStateEnum.Canceled
                && AGVStateServer.AGVNavigatingState != AGVNavigateStateEnum.Failed)
            {
                logclass.Push($"AGV被手动导航，状态异常【{AGVStateServer.AGVNavigatingState}】，请重新搜索任务");
                msg = $"AGV被手动导航，状态异常【{AGVStateServer.AGVNavigatingState}】，请重新搜索任务";
                // 手动导航意味着原规划的剩余站点已不可信，直接停时钟，由人工确认后重新启动/重新派任务
                StopAGV();
                return true;
            }
            //执行的时候没有在站点上 这里需要报错信息显示
            // 站点号为 0 常见于车被推离轨道或定位丢失；此时重置空闲计时，避免一恢复就立刻去充电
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
        /// <summary>
        /// 报警状态上报（带抖动过滤）。
        /// 仅当本周期结果与系统记录的状态 SystemAlarm 不一致（发生翻转）时才写一条 AgvAlarmRecordInfo：
        ///  - 恢复（isalarm=false）时若报警持续时间还不到参数 AlarmTime 秒，则直接丢弃，避免瞬时抖动刷出一堆"报警-恢复"对；
        ///  - 新增报警（isalarm=false->true）不做时间过滤，保证故障第一时间落库。
        /// 无论是否落库，都会刷新 SystemAlarm / AlarmTime，供下一周期比较。
        /// </summary>
        /// <param name="isalarm">true=正常（无报警），false=有报警</param>
        /// <param name="msg">报警内容，仅在报警时传入</param>
        private void MessagePush(bool isalarm, string msg = null)
        {
            if (SystemAlarm != isalarm)
            {
                if (!isalarm)
                {
                    // 报警刚恢复：持续时长不足阈值就当作抖动，不写恢复记录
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
                    // 注意：字段名叫 isnormal，但这里存的是"是否为正常状态"，报警时为 false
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
        /// 把本车状态机还原到初始态（时钟线程启动时、以及任务收尾后调用）：
        /// ExecuteAction 切回 ApplyTask（空闲找活）、清空当前任务、释放本车占用的站点队列、重置空闲计时起点。
        /// </summary>
        private void ReturnInitial()
        {
            ExecuteAction = ApplyTask;
            TaskInfo = null;
            ReleaseAGVQueue();
            RestTime = DateTime.Now;
        }

        /// <summary>
        /// 释放本车在当前站点占用的排队资源：站点的队列分组不再保持本车的位置，
        /// 并释放该站点上所有与本车相关的分组，让后续车辆能进站。
        /// 在开始执行新路径（Walking）和任务结束时都会调用，防止车走了却把队列名额一直占着。
        /// </summary>
        /// <returns>固定返回 true（无失败分支，调用方不据此判断）</returns>
        public bool ReleaseAGVQueue()
        {
           
            if (AGVStateServer.AGVCurrentStation != 0)
            {
                var station = GlobalValues.GetAgvStationInfos().FirstOrDefault(x=>x.station== AGVStateServer.AGVCurrentStation);
                if (station != null)
                {
                    int pos = 0;
                    // 把本车在自己所在站点的分组队列里"挪出去"（true 表示离开/释放方向的操作）
                    GlobalValues.GetQueueModel().QueryPosition_Normal(agvinfo.devid, station.grps, true, ref pos);
                }
                GlobalValues.GetQueueModel().ReleaseAllGroups4Device(agvinfo.devid, AGVStateServer.AGVCurrentStation);
            }
            return true;
        }

        /// <summary>
        /// 把本车"钉"在当前站点对应的设备对象上（充电桩/休息位）：把这些 DeviceModel 的 AgvDevid 写成本车编号。
        /// 这样即使车是人工开上充电桩的，系统也会认为该桩已被占用，不会再派给别的车。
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

        /// <summary>
        /// 人工清除"低电量强制充电"标记，让本车可以重新接普通任务。
        /// 由界面上的手动操作调用，正常流程下标记会在充满后自动清除。
        /// </summary>
        public void ReleaseLowBattery()
        {
            LowBatteryCharging = false;
        }

        /// <summary>
        /// 结束当前任务并更新任务状态（FinishTask / 人工结束都走这里）。
        /// 更新成功后同时重置本车状态机（ReturnInitial -> 回到找活）和路径数据（WalkingModel.ReturnInitial），
        /// 使车能立即开始下一轮调度；失败只记日志，保留现场便于人工排查。
        /// </summary>
        /// <param name="taskState">要写入的任务状态（正常收尾为 Served）</param>
        public void UpdateFinsishTaskTaskState(TaskStateEnum taskState)
        {
            try
            {
                if (TaskInfo == null) return;
                bool b = GlobalValues.GetTaskProcessModel().UpdateTaskState(agvinfo.devid, TaskInfo, taskState);
                if (b)
                {
                    logclass.Push($"手动状态：【{taskState}】-任务编号：【{TaskInfo.taskid}】更新任务状态-【{taskState}】结果为：【{b}】!");
                    // 先清路径再清状态：否则下一轮 Walking 会拿着上一任务的残留站点包继续下发
                    WalkingModel.ReturnInitial();
                    ReturnInitial();
                }

            }
            catch (Exception ex)
            {
                logclass.Push($"任务编号：【{TaskInfo.taskid}】更新任务状态-【{taskState}】报错：【{ex.Message}】!");
            }
        }

        /// <summary>
        /// 找出与指定站点"实际位置重合"的所有站点号（含本身）。
        /// 判定依据是站点坐标落在 DistanceDifference 容差范围内——现场存在多个逻辑站点编号
        /// 对应同一物理位置的情况（换图、多点标定等），判断"车是否已到位"时要把它们都当成同一个点，
        /// 否则会永远判定未到达。
        /// </summary>
        /// <param name="station">目标站点号</param>
        /// <returns>与该站点坐标重合的站点号集合，第一个元素始终是传入的站点号</returns>
        public List<int> GetCoincidenceStation(int station)
        {
            List<int> stations = new List<int>();
            stations.Add(station);
            var stationinfo = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == station);
            if (stationinfo != null)
            {
                // 以站点坐标为圆心、DistanceDifference 为半径构造一个矩形范围，落在范围内的站点视为同一物理位置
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
