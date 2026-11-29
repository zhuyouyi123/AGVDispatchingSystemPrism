using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Properties;
using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web.Caching;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;

namespace AGVDispatchingSystemPrism.Models
{
    public partial class TaskProcessModel
    {
        public LogClass LogClass { get; set; }
        private Task taskProcess { get; set; }
        private Task refreshTask { get; set; }
        public TaskProcessModel()
        {
            LogClass = new LogClass("任务记录日志",PineMath.LogsNumber);
            refreshTask = Task.Factory.StartNew(RefreshHost, TaskCreationOptions.LongRunning);
            taskProcess = Task.Factory.StartNew(TaskProcess, TaskCreationOptions.LongRunning);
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
        /// <summary>
        /// 更新任务状态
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
            };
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
            task.implementtime = StringProcess.NowTime;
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
            task.completetime = StringProcess.NowTime;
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
            task.finishtime = StringProcess.NowTime;
            //把任务复制拷贝到历史任务库中
            TaskHisInfo taskhisinfo = task.GetHisTaskInfo();
            if (GlobalValues.GetSetting().OccupyTaskTypes.Contains($"{task.tasktype}"))
            {
                TaskInfo OccupyTask = task.Clone();
                var devid1 = GlobalValues.GetData().FirstOrDefault<AgvRestInfo>(x => x.devid == task.devid);
                var devid2 = GlobalValues.GetData().FirstOrDefault<AgvChargeInfo>(x => x.devid == task.devid);
                if (devid1 != null) OccupyTask.agvdevid = devid1.agvdevid;
                if (devid2 != null)
                {
                    OccupyTask.maptype = devid2.maptype;
                    OccupyTask.areatype = devid2.areatype;
                }
                OccupyTask.taskstate = (int)TaskStateEnum.Waiting;
                b = GlobalValues.GetData().DeleteAdd<TaskInfo, TaskHisInfo>(task, OccupyTask, taskhisinfo);
            }
            else
            {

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
            task.finishtime = StringProcess.NowTime;
            //把任务复制拷贝到历史任务库中
            TaskHisInfo taskhisinfo = task.GetHisTaskInfo();
            if (GlobalValues.GetSetting().OccupyTaskTypes.Contains($"{task.tasktype}"))
            {
                var devid1 = GlobalValues.GetData().FirstOrDefault<AgvRestInfo>(x => x.devid == task.devid);
                var devid2 = GlobalValues.GetData().FirstOrDefault<AgvChargeInfo>(x => x.devid == task.devid);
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
    }
}
