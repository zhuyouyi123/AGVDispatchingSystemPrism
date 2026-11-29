using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using Newtonsoft.Json;
using RCSAlgorithm;
using S7.Net.Types;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.UI.WebControls;
using System.Windows.Documents;

namespace AGVDispatchingSystemPrism.Models
{
    public partial class TaskProcessModel
    {
        #region 线程2
        /// <summary>
        /// 用于处理任务信息和任务日志上传
        /// </summary>
        private void TaskProcess()
        {
            while (GlobalValues.isClosing)
            {
                try
                {
                    //刷新任务自动补充任务
                    RefreshTaskAutomaticType();
                    //刷新区域自动生成任务
                    RefreshAgvAreaAutomaticType();
                    //任务分配机制
                    TaskAssignment();
                    //刷新任务处理
                    IsTssuedTask();
                    //任务日志处理
                    TaskLogProcessing();
                    Task.Delay(PineMath.TwoTime).Wait();
                }
                catch (Exception ex)
                {
                    LogClass.Push($"方法名-TaskProcess：{ex.Message}");
                    Task.Delay(PineMath.MaxTime).Wait();
                }
            }
        }

        #region 任务分配
        private void TaskAssignment()
        {
            int taskcount = GlobalValues.GetSetting().TaskCount;
            var tasks = GlobalValues.GetData().Query<TaskInfo>(x => x.agvdevid == 0 && x.isissued && x.tasktype != (int)TaskTypeEnum.Charge && x.tasktype != (int)TaskTypeEnum.Rest);
            List<TaskTimeOutClass> taskTimeOutClasses = new List<TaskTimeOutClass>();
            foreach (var task in tasks)
            {
                var createtime = StringProcess.RetNowTime(task.createtime);
                bool b = GlobalValues.IsTimeOut(createtime, GlobalValues.GetSetting().TaskTimeOut, out int times);
                TaskTimeOutClass taskTimeOutClass = new TaskTimeOutClass()
                {
                    taskInfo = task,
                    tasktimeout = times,
                    istimeout =b,
                };
                taskTimeOutClasses.Add(taskTimeOutClass);
            }
            //超时任务
            var lists = taskTimeOutClasses.Where(x => x.istimeout).OrderByDescending(x=>x.tasktimeout).ToList();
            foreach(var list in lists)
            {
                var tasktypeinfo = GlobalValues.GetData().FirstOrDefault<TaskTypeInfo>(x => x.tasktype == list.taskInfo.tasktype);
                if (tasktypeinfo == null) continue;
                double meter = 0;
                int agvdevid = TaskAssignmentAgvDevid(list, taskcount-1, tasktypeinfo,ref meter);
                if(agvdevid==0)
                {
                    agvdevid=TaskAssignmentAgvDevid(list, taskcount, tasktypeinfo, ref meter);
                }
                if (agvdevid != 0)
                {
                    list.taskInfo.agvdevid = agvdevid;
                    GlobalValues.GetData().Update<TaskInfo>(list.taskInfo);
                }
            }
            //未超时任务
            lists = taskTimeOutClasses.Where(x => !x.istimeout).ToList();
            foreach (AGVModel agvmodel in AGVModel.AGVModels)
            {
                var taskinfos = GlobalValues.GetData().Query<TaskInfo>(x => x.agvdevid == agvmodel.agvinfo.devid && x.isissued
                && x.tasktype != (int)TaskTypeEnum.Charge && x.tasktype != (int)TaskTypeEnum.Rest);
                if (taskinfos.Count > taskcount) continue;
                var taskinfo = taskinfos.FirstOrDefault();
                //低电量
                ushort electricity = agvmodel.AGVStateServer.BatteryPower;
                if (electricity == 0) continue;
                if (electricity <= GlobalValues.GetSetting().Lowbatteryvalve) continue;
                if (agvmodel.LowBatteryCharging) continue;
                //是否没有启用
                if (!agvmodel.IsWalking || !agvmodel.IsStartUP) continue;
                //存在任务信息
                if (agvmodel.TaskInfo != null) continue;
                //网络断开
                if (!agvmodel.AGVStateServer.Connected) continue;
                TaskTimeOutClass taskTimeOutClass = null;
                double meter = 0;
                foreach (var list in lists)
                {
                    var tasktypeinfo = GlobalValues.GetData().FirstOrDefault<TaskTypeInfo>(x => x.tasktype == list.taskInfo.tasktype);
                    if (tasktypeinfo == null) continue;
                    //AGV类型一致
                    if (tasktypeinfo.agvtype == agvmodel.agvinfo.agvtype || tasktypeinfo.agvtype == (int)AGVTypeEnum.AllAGV)
                    {
                        //区域一致
                        if (list.taskInfo.areatype == agvmodel.agvinfo.areatype || (agvmodel.agvinfo.areatype == 0 && agvmodel.AreaTypes.Contains(list.taskInfo.areatype)))
                        {
                            int station = agvmodel.AGVStateServer.AGVCurrentStation;
                            if (taskinfo != null)
                            {
                                var taskdetailinfo = GlobalValues.GetData().LastOrDefault<TaskActionDetailInfo>(x => x.taskid == taskinfo.taskid);
                                station = taskdetailinfo.station;
                            }
                            if (station == 0) continue;
                            var pathlists = GlobalValues.GetStationNetwork().CalcShortestRoute(station, list.taskInfo.stationget);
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
                            if (taskTimeOutClass == null)
                            {
                                taskTimeOutClass = list;
                                meter = pathlength;
                            }
                            else
                            {
                                if (meter >= pathlength)
                                {
                                    taskTimeOutClass = list;
                                    meter = pathlength;
                                }
                            }
                        }
                    }
                }
                if(taskTimeOutClass!=null)
                {
                    lists.Remove(taskTimeOutClass);
                    taskTimeOutClass.taskInfo.agvdevid = agvmodel.agvinfo.devid;
                    GlobalValues.GetData().Update<TaskInfo>(taskTimeOutClass.taskInfo);
                }
            }

        }
        private int TaskAssignmentAgvDevid(TaskTimeOutClass taskTimeOutClass,int taskcount,TaskTypeInfo tasktypeinfo, ref double meter)
        {
            int agvdevid = 0;
            foreach (AGVModel agvmodel in AGVModel.AGVModels)
            {
                var taskinfos = GlobalValues.GetData().Query<TaskInfo>(x => x.agvdevid == agvmodel.agvinfo.devid && x.isissued
                && x.tasktype != (int)TaskTypeEnum.Charge && x.tasktype != (int)TaskTypeEnum.Rest);
                if (taskinfos.Count > taskcount) continue;
                var taskinfo = taskinfos.FirstOrDefault();
                //低电量
                ushort electricity = agvmodel.AGVStateServer.BatteryPower;
                if (electricity == 0) continue;
                if (electricity <= GlobalValues.GetSetting().Lowbatteryvalve) continue;
                if (agvmodel.LowBatteryCharging) continue;
                //是否没有启用
                if (!agvmodel.IsWalking || !agvmodel.IsStartUP) continue;
                //存在任务信息
                if (agvmodel.TaskInfo != null) continue;
                //网络断开
                if (!agvmodel.AGVStateServer.Connected) continue;
                //AGV类型一致
                if (tasktypeinfo.agvtype == agvmodel.agvinfo.agvtype || tasktypeinfo.agvtype == (int)AGVTypeEnum.AllAGV)
                {
                    //区域一致
                    if (taskTimeOutClass.taskInfo.areatype == agvmodel.agvinfo.areatype || (agvmodel.agvinfo.areatype == 0 && agvmodel.AreaTypes.Contains(taskTimeOutClass.taskInfo.areatype)))
                    {
                        int station = agvmodel.AGVStateServer.AGVCurrentStation;
                        if(taskinfo!=null)
                        {
                            var taskdetailinfo = GlobalValues.GetData().LastOrDefault<TaskActionDetailInfo>(x => x.taskid == taskinfo.taskid);
                            station = taskdetailinfo.station;
                        }
                        if (station == 0) continue;
                        var pathlists = GlobalValues.GetStationNetwork().CalcShortestRoute(station, taskTimeOutClass.taskInfo.stationget);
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
            return agvdevid;
        }
        #endregion

        #region 任务处理
        /// <summary>
        /// 任务处理
        /// </summary>
        private void IsTssuedTask()
        {
            var tasks = GlobalValues.GetData().Query<TaskInfo>(x => x.tasktype != 0 && x.isissued == false);
            foreach (var task in tasks)
            {
                try
                {
                    switch ((ActionTypeEnum)task.actiontype)
                    {
                        case ActionTypeEnum.Action0:
                            ChargeOrRestDetailInfo(task);
                            break;
                        case ActionTypeEnum.Action1://取满放满
                            CommonTaskDetection01(task);
                            break;
                        case ActionTypeEnum.Action2://取空放空
                            CommonTaskDetection02(task);
                            break;
                        case ActionTypeEnum.Action3://取满取空放满放空
                            DoubleLiftTaskDetection01(task);
                            break;
                        case ActionTypeEnum.Action4://取空取满放空放满
                            DoubleLiftTaskDetection02(task);
                            break;
                        default:
                            break;
                    }
                }
                catch (Exception ex)
                {
                    LogClass.Push($"任务号：{task.taskid} 出现异常：{ex.Message}");
                }
            }
        }
        #endregion

        #region 日志处理
        /// <summary>
        /// 日志处理
        /// </summary>
        private void TaskLogProcessing()
        {
            var address = GlobalValues.GetData().FirstOrDefault<SysAddressInfo>(x => x.addresstype == (int)InterfaceEnum.TaskLogUpload && x.isenable);
            if (address == null) return;
            var tasklogs = GlobalValues.GetData().Query<TaskLogInfo>(x => (x.ispickcomplete && !x.ispickup) || (x.isputcomplete && !x.isputup) || (x.isdelete && !x.isdeleteup));
            string message = null;
            bool b = false;
            foreach (var tasklog in tasklogs)
            {
                b = false;
                try
                {
                    TaskLogClass taskLogClass = new TaskLogClass();
                    taskLogClass.taskid = tasklog.taskid;
                    //取料完成任务状态反馈
                    if (tasklog.ispickcomplete && !tasklog.ispickup)
                    {
                        if (address == null || string.IsNullOrEmpty(address.address))
                        {
                            tasklog.ispickup = true;
                            tasklog.ispickuptime = StringProcess.NowTime;
                        }
                        else
                        {
                            taskLogClass.taskstate = (int)SchTaskState.CompleteReclaim;
                            b = GlobalValues.GetInterfaceUseClass().WritePostOrGet(true, (int)InterfaceEnum.TaskLogUpload,taskLogClass, ref message);
                            if (b)
                            {
                                tasklog.ispickup = true;
                                tasklog.ispickuptime = StringProcess.NowTime;
                            }
                            else
                            {
                                return;
                            }
                        }
                    }
                    //放料完成任务状态反馈
                    if (tasklog.isputcomplete && !tasklog.isputup)
                    {
                        if (address == null || string.IsNullOrEmpty(address.address))
                        {
                            tasklog.isputup = true;
                            tasklog.isputuptime = StringProcess.NowTime;
                        }
                        else
                        {
                            taskLogClass.taskstate = (int)SchTaskState.FinishTask;
                            b = GlobalValues.GetInterfaceUseClass().WritePostOrGet(true, (int)InterfaceEnum.TaskLogUpload, taskLogClass, ref message);
                            if (b)
                            {
                                tasklog.isputup = true;
                                tasklog.isputuptime = StringProcess.NowTime;
                            }
                            else
                            {
                                return;
                            }
                        }
                    }
                    //任务删除/取料状态反馈
                    if (tasklog.isdelete && !tasklog.isdeleteup)
                    {
                        if (address == null || string.IsNullOrEmpty(address.address))
                        {
                            tasklog.isdeleteup = true;
                            tasklog.isdeleteuptime = StringProcess.NowTime;
                        }
                        else
                        {
                            taskLogClass.taskstate = (int)SchTaskState.CanceledTask;
                            b = GlobalValues.GetInterfaceUseClass().WritePostOrGet(true, (int)InterfaceEnum.TaskLogUpload, taskLogClass, ref message);
                            if (b)
                            {
                                tasklog.isdeleteup = true;
                                tasklog.isdeleteuptime = StringProcess.NowTime;
                            }
                            else
                            {
                                return;
                            }
                        }
                    }
                    GlobalValues.GetData().Update<TaskLogInfo>(tasklog);
                }
                catch (Exception ex)
                {
                    LogClass.Push($"任务日志进行处理：{tasklog.taskid} 出现异常：{ex.Message}");
                }
            }
        }
        #endregion
        #endregion
    }
}
