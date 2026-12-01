using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Model;
using AGVDispatchingSystemPrism.Properties;
using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.Entity.Core.Objects;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web.Caching;
using System.Web.Http.Results;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;

namespace AGVDispatchingSystemPrism.Models
{
    public partial class TaskProcessModel
    {
        #region 属性

        /// <summary>
        /// // 日志类
        /// </summary>
        public LogClass LogClass { get; set; }

        /// <summary>
        /// 任务处理线程
        /// </summary>
        private Task taskProcess { get; set; }

        /// <summary>
        /// 设备心跳线程
        /// </summary>
        private Task refreshTask { get; set; }

        private Task refreshIsRob { get; set; }

        #endregion

        #region 构造函数
        public TaskProcessModel()
        {
            LogClass = new LogClass("任务记录日志");
            refreshTask = Task.Factory.StartNew(RefreshHost, TaskCreationOptions.LongRunning);
            taskProcess = Task.Factory.StartNew(TaskProcess, TaskCreationOptions.LongRunning);
        }
        #endregion

        #region 任务分配

        /// <summary>
        /// 任务分配，休息充电中途结任务
        /// </summary>
        public void TaskAllocation()
        {
            lock ("TaskAllocation")
            {
                //var tasks = GlobalValues.GetData().Query<TaskInfo>(x => x.agvdevid == 0 && x.isissued && x.tasktype != (int)TaskTypeEnum.Charge && x.tasktype != (int)TaskTypeEnum.Rest);
                var tasks = GlobalValues.GetData().Query<TaskInfo>(x => x.agvdevid == 0 && x.isissued
                        && x.tasktype != (int)TaskTypeEnum.Charge && x.tasktype != (int)TaskTypeEnum.Rest
                        && x.tasktype != (int)TaskTypeEnum.task101
                        && x.tasktype != (int)TaskTypeEnum.out_kt
                         && x.tasktype != (int)TaskTypeEnum.task301);
                foreach (var task in tasks)
                {
                    try
                    {

                        //20261130
                        if (task.tasktype == (int)TaskTypeEnum.out_mt)//立库室外满托任务
                        {
                            var locaKt = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.station1 == task.stationget);
                            if (locaKt != null)
                            {
                                var ps = StringProcess.SplitInt(locaKt.points);
                                if (ps.Count < locaKt.pointscount) continue;
                                bool b8 = GlobalValues.ProcessPoint(ps[8], ReadOrWriteType.Read, true, out object result);
                                bool b9 = GlobalValues.ProcessPoint(ps[9], ReadOrWriteType.Read, true, out object result5);

                                if (b8 && b9)
                                {
                                    var taskKt = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.devidput == locaKt.devid);
                                    if (taskKt != null && taskKt.agvdevid != 0)
                                    {
                                        task.agvdevid = taskKt.agvdevid;
                                        GlobalValues.GetData().Update<TaskInfo>(task);
                                        continue;
                                    }
                                }
                            }
                        }

                        //后续任务-AGV编号为0就放弃
                        var tasktypeinfo = GlobalValues.GetData().FirstOrDefault<TaskTypeInfo>(x => x.tasktype == task.tasktype);
                        if (tasktypeinfo == null) continue;
                        double meter = 0;
                        int agvdevid = 0;
                        foreach (AGVModel agvmodel in AGVModel.AGVModels)
                        {
                            ///20260804
                            if ((agvmodel.AGVStateServer.BReadOnly_DI_6 == true || agvmodel.AGVStateServer.BReadOnly_DI_5 == true)
                                && agvmodel.agvinfo.agvtype == (int)AGVTypeEnum.LiftAGV) continue;
                            //是否没有启用
                            if (!agvmodel.IsWalking || !agvmodel.IsStartUP) continue;
                            //存在任务信息
                            if (agvmodel.TaskInfo != null && agvmodel.TaskInfo.tasktype != (int)TaskTypeEnum.Charge && agvmodel.TaskInfo.tasktype != (int)TaskTypeEnum.Rest) continue;

                            //网络断开
                            if (!agvmodel.AGVStateServer.Connected) continue;
                            //低电量
                            ushort electricity = agvmodel.AGVStateServer.BatteryPower;
                            if (electricity == 0) continue;
                            if (electricity <= GlobalValues.GetSetting().Lowbatteryvalve) continue;
                            if (agvmodel.LowBatteryCharging) continue;

                            //20260512  要大于充满电阀门
                            var deviceModel_agv = DeviceModel.DeviceModels.FirstOrDefault(x => x.DeviceType == DeviceTypeEnum.AGVCharger && x.Station == agvmodel.AGVStateServer.AGVCurrentStation);
                            if ((deviceModel_agv != null && electricity < GlobalValues.GetSetting().Haverestvalve)) continue;

                            //20240404
                            var taskinfo = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.agvdevid == agvmodel.agvinfo.devid && x.isissued
                            && x.tasktype != (int)TaskTypeEnum.Charge && x.tasktype != (int)TaskTypeEnum.Rest);
                            if (taskinfo != null) continue;
                            //AGV类型一致
                            if (tasktypeinfo.agvtype == agvmodel.agvinfo.agvtype || tasktypeinfo.agvtype == (int)AGVTypeEnum.AllAGV)
                            {
                                //区域一致
                                if (task.areatype == agvmodel.agvinfo.areatype || (agvmodel.agvinfo.areatype == 0 && agvmodel.AreaTypes.Contains(task.areatype)))
                                {
                                    int station = agvmodel.AGVStateServer.AGVCurrentStation;
                                    if (station == 0) continue;
                                    var pathlists = GlobalValues.GetStationNetwork().CalcShortestRoute(station, task.stationget);
                                    int length = pathlists.Count - 1;
                                    double pathlength = 0;
                                    for (int i = 0; i < length; i++)
                                    {
                                        var station1 = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == pathlists[i]);
                                        var station2 = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == pathlists[i + 1]);
                                        double stationx = PineMath.GetDifference(station1.x, station2.x);
                                        double stationy = PineMath.GetDifference(station1.y, station2.y);
                                        pathlength = pathlength + stationx + stationy;
                                    }
                                    if (agvdevid == 0)
                                    {
                                        agvdevid = agvmodel.agvinfo.devid;
                                        meter = pathlength;
                                    }
                                    else
                                    {
                                        if (meter >= pathlength)
                                        {
                                            agvdevid = agvmodel.agvinfo.devid;
                                            meter = pathlength;
                                        }
                                    }
                                }
                            }
                        }
                        if (agvdevid != 0)
                        {
                            task.agvdevid = agvdevid;
                            GlobalValues.GetData().Update<TaskInfo>(task);
                        }
                    }
                    catch (Exception ex)
                    {
                        LogClass.Push($"任务号：{task.taskid}分配出现异常：{ex.Message}");
                    }
                }
            }

        }

 

        /// <summary>
        /// 创建休息站点和充电站点任务
        /// </summary>
        /// <param name="tasktype"></param>
        /// <param name="devid"></param>
        /// <param name="maptype"></param>
        /// <param name="areatype"></param>
        /// <param name="station"></param>
        /// <param name="agvdevid"></param>
        public void CreatTask(int tasktype, string devid, int maptype, int areatype, int station, int agvdevid = 0)
        {
            try
            {
                var tasktypeinfo = GlobalValues.GetData().FirstOrDefault<TaskTypeInfo>(x => x.tasktype == tasktype);
                if (tasktypeinfo == null) return;
                var task = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.tasktype == tasktype && x.devid == devid);
                if (task != null) return;
                string time = StringProcess.NowTime;
                TaskInfo task_EF = new TaskInfo()
                {
                    taskid = $"{devid}",
                    tasktype = tasktype,
                    actiontype = (int)ActionTypeEnum.Action100,//20251014
                    maptype = maptype,
                    areatype = areatype,
                    stationget = station,
                    devidget = devid,
                    taskstate = (int)TaskStateEnum.Waiting,
                    devid = $"{devid}",
                    agvdevid = agvdevid,
                    createtime = time,
                    isissued = false,
                };
                bool b = GlobalValues.GetData().Insert<TaskInfo>(task_EF);
                LogClass.Push($"设备编号：{devid}-生成任务结果：{b}");
            }
            catch (Exception ex)
            {
                LogClass.Push($"设备编号：{devid}-生成任务报错：{ex.Message}");
            }
        }

        #endregion

        #region 任务状态更新

        /// <summary>
        /// 更新物料状态
        /// </summary>
        /// <param name="AGVID"></param>
        /// <param name="id"></param>
        /// <param name="taskState"></param>
        /// <returns></returns>
        public bool UpdateTaskState(int AGVID, TaskInfo taskInfo, TaskStateEnum taskState)
        {
            if (taskInfo == null) { return false; }
            taskInfo.agvdevid = AGVID;
            taskInfo.taskstate = (int)taskState;
            bool b = false;
            switch (taskState)
            {
                //等待中
                case TaskStateEnum.Waiting:
                    b = PlacServingState(taskInfo);
                    break;
                //执行中
                case TaskStateEnum.Serving:
                    b = PlacServingState(taskInfo);
                    break;
                //取料完成
                case TaskStateEnum.PickServed:
                    b = PickServedState(taskInfo);
                    break;
                //放料完成
                case TaskStateEnum.Served:
                    b = ServedState(taskInfo);
                    break;
                //任务放弃
                case TaskStateEnum.Delete:
                    b = DeleteState(taskInfo);
                    break;

                default:
                    break;
            }
            ;
            return b;
        }

        /// <summary>
        /// 执行中状态变更
        /// </summary>
        /// <param name="task"></param>
        /// <returns></returns>
        private bool PlacServingState(TaskInfo task)
        {
            bool b = false;
            //task.implementtime = StringProcess.NowTime;
            if (string.IsNullOrEmpty(task.implementtime))
            {
                task.implementtime = StringProcess.NowTime3;
            }
            b = GlobalValues.GetData().Update<TaskInfo>(task);
            return b;
        }

        /// <summary>
        /// 取料完成状态变更
        /// </summary>
        /// <param name="task"></param>
        /// <returns></returns>
        private bool PickServedState(TaskInfo task)
        {
            bool b = false;
            //task.completetime = StringProcess.NowTime;
            task.completetime = StringProcess.NowTime3;

            
            TaskLogInfo taskLogInfo = GlobalValues.GetData().FirstOrDefault<TaskLogInfo>(x => x.taskid == task.taskid);
            if (taskLogInfo == null)
            {
                #region 取料完成后，车间内部任务，指定agv衔接     20250725

                //【进出风淋室不指定agv：原材料送风淋/涂布上料口上满料后空车送风淋/风淋送出车间/涂布下料口下满料送风淋】
                var taskinfoNow = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.taskid == task.taskid && (!string.IsNullOrEmpty(x.bindtaskid))
                                                                    && x.tasktype != 4 && x.tasktype != 11 && x.tasktype != 12 && x.tasktype != 13 && x.tasktype != 19);
                if (taskinfoNow != null)
                {
                    var taskinfo_Next = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.taskid == taskinfoNow.bindtaskid);
                    if (taskinfo_Next != null)
                    {
                        taskinfo_Next.agvdevid = taskinfoNow.agvdevid;
                        GlobalValues.GetData().Update<TaskInfo>(taskinfo_Next);
                    }
                }

                #endregion 取料完成后，车间内部任务，指定agv衔接     20250725

                taskLogInfo = new TaskLogInfo()
                {
                    taskid = task.taskid,
                    actiontype = task.actiontype,
                    devidget = task.devidget,
                    devidput = task.devidput,
                    agvdevid = task.agvdevid,
                    devid = task.devid,
                    ispickcomplete = true,
                    ispickcompletetime = task.completetime
                };
                b = GlobalValues.GetData().UpdateAdd<TaskInfo, TaskLogInfo>(task, taskLogInfo);
            }
            else
            {
                taskLogInfo.ispickcomplete = true;
                taskLogInfo.ispickcompletetime = task.completetime;
                b = GlobalValues.GetData().Updates<TaskInfo, TaskLogInfo>(task, taskLogInfo);
            }
            return b;
        }

        /// <summary>
        /// 放料完成
        /// </summary>
        /// <param name="task"></param>
        /// <returns></returns>
        private bool ServedState(TaskInfo task)
        {
            bool b = false;
            //task.finishtime = StringProcess.NowTime;
            task.finishtime = StringProcess.NowTime3;


            //把任务复制拷贝到历史任务库中
            TaskHisInfo taskhisinfo = task.GetHisTaskInfo();
            if (GlobalValues.GetSetting().OccupyTaskTypes.Contains($"{task.tasktype}"))
            {
                TaskInfo OccupyTask = task.Clone();
                var devid1 = GlobalValues.GetData().FirstOrDefault<AgvRestInfo>(x => x.devid == task.devid && x.isenable);//20260616 &&x.isenable
                var devid2 = GlobalValues.GetData().FirstOrDefault<AgvChargeInfo>(x => x.devid == task.devid && x.isenable);//20260616 &&x.isenable
                if (devid1 != null)
                {
                    OccupyTask = task.Clone();
                    OccupyTask.agvdevid = devid1.agvdevid;
                }
                if (devid2 != null)
                {
                    OccupyTask = task.Clone();
                    OccupyTask.maptype = devid2.maptype;
                    OccupyTask.areatype = devid2.areatype;
                }
                OccupyTask.taskstate = (int)TaskStateEnum.Waiting;
                b = GlobalValues.GetData().DeleteAdd<TaskInfo, TaskHisInfo>(task, OccupyTask, taskhisinfo);
            }
            else
            {
                #region 放料完成后， 下发给其他区域的agv
                ////【衔接另一台agv：原材料送风淋 / 涂布上料口，上满料后空车送风淋 / 风淋室送拆包 / 涂布下料口，下满料送风淋】
                //var taskinfoNow = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.taskid == task.taskid && (!string.IsNullOrEmpty(x.bindtaskid))
                //                                                      && x.tasktype == 4 && x.tasktype == 11 && x.tasktype == 12 && x.tasktype == 13 && x.tasktype == 19);
                //if (taskinfoNow != null)
                //{
                //    var taskinfo_Next = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.taskid == taskinfoNow.bindtaskid);
                //    if (taskinfo_Next != null)
                //    {
                //        var agvID = GlobalValues.GetData().FirstOrDefault<AgvInfo>(x => x.devid != taskinfoNow.agvdevid);
                //        if (agvID != null)
                //        {
                //            taskinfo_Next.agvdevid = agvID.devid;
                //            GlobalValues.GetData().Update<TaskInfo>(taskinfo_Next);
                //        }
                //    }
                //}
                #endregion 放料完成后， 下发给其他区域的agv

                TaskLogInfo taskLogInfo = GlobalValues.GetData().FirstOrDefault<TaskLogInfo>(x => x.taskid == task.taskid);
                if (taskLogInfo == null)
                {
                    taskLogInfo = new TaskLogInfo()
                    {
                        taskid = task.taskid,
                        actiontype = task.actiontype,
                        devidget = task.devidget,
                        devidput = task.devidput,
                        agvdevid = task.agvdevid,
                        devid = task.devid,
                        ispickcomplete = true,
                        ispickcompletetime = task.completetime,
                        isputcomplete = true,
                        isputcompletetime = task.finishtime,
                    };
                    b = GlobalValues.GetData().DeleteAddAdd<TaskInfo, TaskLogInfo, TaskHisInfo>(task, taskLogInfo, taskhisinfo);
                }
                else
                {
                    taskLogInfo.isputcomplete = true;
                    taskLogInfo.isputcompletetime = task.finishtime;
                    b = GlobalValues.GetData().DeleteUpdateAdd<TaskInfo, TaskLogInfo, TaskHisInfo>(task, taskLogInfo, taskhisinfo);
                }
            }
            return b;
        }

        /// <summary>
        /// 任务放弃
        /// </summary>
        /// <param name="task"></param>
        /// <returns></returns>
        public bool DeleteState(TaskInfo task)
        {
            bool b = false;
            //task.finishtime = StringProcess.NowTime;
            task.finishtime = StringProcess.NowTime3;

            //把任务复制拷贝到历史任务库中
            TaskHisInfo taskhisinfo = task.GetHisTaskInfo();
            if (GlobalValues.GetSetting().OccupyTaskTypes.Contains($"{task.tasktype}"))
            {
                var devid1 = GlobalValues.GetData().FirstOrDefault<AgvRestInfo>(x => x.devid == task.devid );//20260616 &&x.isenable
                var devid2 = GlobalValues.GetData().FirstOrDefault<AgvChargeInfo>(x => x.devid == task.devid );//20260616 &&x.isenable
                if (devid1 == null && devid2 == null)
                {
                    b = GlobalValues.GetData().DeleteAdd<TaskInfo, TaskHisInfo>(task, taskhisinfo);
                }
                else
                {
                    TaskInfo OccupyTask = task.Clone();
                    OccupyTask.taskstate = (int)TaskStateEnum.Waiting;
                    if (devid1 != null)
                    {
                        OccupyTask.stationget = devid1.station;
                        OccupyTask.agvdevid = devid1.agvdevid;
                    }
                    if (devid2 != null)
                    {
                        OccupyTask.stationget = devid2.station;
                        OccupyTask.maptype = devid2.maptype;
                        OccupyTask.areatype = devid2.areatype;
                    }
                    b = GlobalValues.GetData().DeleteAdd<TaskInfo, TaskHisInfo>(task, OccupyTask, taskhisinfo);
                }
            }
            else
            {
                task.taskstate = (int)TaskStateEnum.Delete;
                TaskLogInfo taskLogInfo = GlobalValues.GetData().FirstOrDefault<TaskLogInfo>(x => x.taskid == task.taskid);
                if (taskLogInfo == null)
                {
                    taskLogInfo = new TaskLogInfo()
                    {
                        taskid = task.taskid,
                        actiontype = task.actiontype,
                        devidget = task.devidget,
                        devidput = task.devidput,
                        agvdevid = task.agvdevid,
                        devid = task.devid,
                        isdelete = true,
                        isdeletetime = task.finishtime,
                    };
                    b = GlobalValues.GetData().DeleteAddAdd<TaskInfo, TaskLogInfo, TaskHisInfo>(task, taskLogInfo, taskhisinfo);
                }
                else
                {
                    taskLogInfo.isdelete = true;
                    taskLogInfo.isdeletetime = task.finishtime;
                    b = GlobalValues.GetData().DeleteUpdateAdd<TaskInfo, TaskLogInfo, TaskHisInfo>(task, taskLogInfo, taskhisinfo);
                }
            }
            return b;
        }

        /// <summary>
        /// 重新开始
        /// </summary>
        /// <param name="task"></param>
        /// <returns></returns>
        private bool RestartState(TaskInfo task)
        {
            bool b = false;
            task.finishtime = StringProcess.NowTime;
            //把任务复制拷贝到历史任务库中
            TaskHisInfo taskhisinfo = task.GetHisTaskInfo();
            var taskActionDetailInfos = GlobalValues.GetData().Query<TaskActionDetailInfo>(x => x.taskid == task.taskid && x.iscomplete == true);
            foreach (var taskActionDetailInfo in taskActionDetailInfos)
            {
                taskActionDetailInfo.iscomplete = false;
            }
            b = GlobalValues.GetData().Update<TaskActionDetailInfo>(taskActionDetailInfos);
            if (b)
            {
                task.taskstate = (int)TaskStateEnum.Waiting;
                b = GlobalValues.GetData().UpdateAdd(task, taskhisinfo);
            }
            return b;
        }

        #endregion

    }
}