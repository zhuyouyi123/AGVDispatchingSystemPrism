using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    public partial class TaskProcessModel
    {
        #region 线程1
        /// <summary>
        /// 刷新设备信息,心跳
        /// </summary>
        private void RefreshHost()
        {
            while (GlobalValues.isClosing)
            {
                try
                {
                    RefreshHostOne();
                    RefreshHostTwo();
                    Task.Delay(PineMath.MaxTime).Wait();
                }
                catch (Exception ex)
                {
                    LogClass.Push($"方法名-RefreshHost：{ex.Message}");
                    Task.Delay(PineMath.MaxTime).Wait();
                }
            }
        }
        /// <summary>
        /// 刷新心跳
        /// </summary>
        private void RefreshHostOne()
        {
            try
            {
                var lists = GlobalValues.GetData().Query<HardwarePointInfo>(x => x.isheartbeat);
                foreach (var list in lists)
                {
                    var b=GlobalValues.ProcessPoint(list.id, ReadOrWriteType.Read, list.hearvalue1, out object retvalue);
                    string value = b == true ? list.hearvalue2 : list.hearvalue1;
                    GlobalValues.ProcessPoint(list.id, ReadOrWriteType.Write, value, out retvalue);
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"方法名-RefreshHostOne：{ex.Message}");
            }
        }
        /// <summary>
        /// 刷新三色灯
        /// </summary>
        private void RefreshHostTwo()
        {
            try
            {
                var lists = GlobalValues.GetData().Query<AgvLocationInfo>(x => x.islight);
                foreach (var list in lists)
                {
                    var points = GlobalValues.GetPoints(list);
                    if (points == null)
                    {
                        LogClass.PushRecord($"设备编号：{list.devid}点位数据配置异常！");
                        continue;
                    }
                    bool value = true;
                    //点位数量是否为5
                    if (list.pointscount == 5)
                    {
                        //是否按钮按下
                        var isbtn = GlobalValues.ProcessPoint(points[4], ReadOrWriteType.Read, value, out object retvalue1);
                        if (isbtn == true && list.isenable == false)
                        {
                            list.isenable = true;
                            GlobalValues.GetData().Update<AgvLocationInfo>(list);
                        }
                        value = false;
                        if (!list.isenable)
                        {
                            GlobalValues.ProcessPoint(points[1], ReadOrWriteType.WriteOrRead, value, out retvalue1);
                            GlobalValues.ProcessPoint(points[2], ReadOrWriteType.WriteOrRead, value, out retvalue1);
                            continue;
                        }
                    }
                    //是否光电检测到
                    var isopto = GlobalValues.ProcessPoint(points[0], ReadOrWriteType.Read, value, out object retvalue);
                    //是否有物料信息
                    var tm = GlobalValues.GetData().FirstOrDefault<TaskMaterialInfo>(x => x.agvlocationinfoid == list.id);
                    //没有光电检测或者没有物料信息
                    if ((isopto == true && tm != null) || (isopto == false && tm == null))
                    {
                        value = true;
                    }
                    else
                    {
                        value = false;
                    }
                    //写入绿灯
                    GlobalValues.ProcessPoint(points[1], ReadOrWriteType.WriteOrRead, value, out retvalue);

                    value = true;
                    //是否有任务
                    var taskinfo = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.taskid == list.remark);
                    //没有任务
                    if (taskinfo == null)
                    {
                        value = !value;
                    }
                    //写入黄灯
                    GlobalValues.ProcessPoint(points[2], ReadOrWriteType.WriteOrRead, value, out retvalue);
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"方法名-RefreshHostTwo：{ex.Message}");
            }
        }
        #endregion
        #region 常用任务解析
        /// <summary>
        /// 休息/充电站任务解析
        /// </summary>
        /// <param name="task"></param>
        private void ChargeOrRestDetailInfo(TaskInfo task)
        {
            if (task.stationget == 0)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标站点1为0！");
                return;
            }
            var tasktypeinfo = GlobalValues.GetData().FirstOrDefault<TaskTypeInfo>(x => x.tasktype == task.tasktype);
            if (tasktypeinfo == null)
            {
                GlobalValues.TaskRemark(task, $"任务类型数据信息不存在！");
                return;
            }
            var stationget = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == task.stationget);
            if (stationget == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标站点1为0！");
                return;
            }
            var taskActionDetailInfos = GlobalValues.GetData().Query<TaskActionDetailInfo>(x => x.taskid == task.taskid);
            bool b = GlobalValues.GetData().Delete<TaskActionDetailInfo>(taskActionDetailInfos);
            if (!b)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 删除站点动作信息失败！");
                return;
            }
            CommonTaskActionDetailInfos(task, stationget,tasktypeinfo);
        }
        private void CommonTaskActionDetailInfos(TaskInfo task, AgvStationInfo stationget, TaskTypeInfo taskTypeInfo)
        {
            List<TaskActionDetailInfo> taskActionDetailInfos = new List<TaskActionDetailInfo>();
            CreateTaskActionDetailInfo(task.taskid, task.devid, stationget.frontsite, taskTypeInfo.getforntaction, taskTypeInfo.isplace1, taskActionDetailInfos, 0, 0);
            CreateTaskActionDetailInfo(task.taskid, task.devid, stationget.station, taskTypeInfo.gettargetaction, taskTypeInfo.isplace2, taskActionDetailInfos, 0, 0);
            CreateTaskActionDetailInfo(task.taskid, task.devid, stationget.backsite, taskTypeInfo.getrearaction, taskTypeInfo.isplace3, taskActionDetailInfos, 0);
            CreateTaskActionDetailInfo(task.taskid, stationget.finalsite, taskActionDetailInfos);

            if (taskActionDetailInfos.Count == 0)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 根据任务类型生产动作数为0！");
            }
            int index = 1;
            foreach (var item in taskActionDetailInfos)
            {
                item.index = index;
                index++;
            }
            bool b = GlobalValues.GetData().Insert<TaskActionDetailInfo>(taskActionDetailInfos);
            if (!b) return;
            task.isissued = true;
            GlobalValues.GetData().Update<TaskInfo>(task);
        }
        /// <summary>
        /// 正常取放任务解析-取满放满
        /// </summary>
        /// <param name="task"></param>
        private void CommonTaskDetection01(TaskInfo task)
        {
            var devid = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devid);
            if (devid == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的设备编号数据信息不存在！");
                return;
            }
            var tasktypeinfo = GlobalValues.GetData().FirstOrDefault<TaskTypeInfo>(x => x.tasktype == task.tasktype);
            if (tasktypeinfo == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的任务类型数据信息不存在！");
                return;
            }
            var devidget = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devidget && x.fullstation != 0);
            if (devidget == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备1信息不存在/满料站点为0！");
                return;
            }
            var devidput = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devidput && x.fullstation != 0);
            if (devidput == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备2信息不存在/满料站点为0！");
                return;
            }
            var stationget = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidget.fullstation);
            if (stationget == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备1的满料站点信息不存在！");
                return;
            }
            var stationput = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidput.fullstation);
            if (stationput == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备2的满料站点信息不存在！");
                return;
            }
            var taskActionDetailInfos = GlobalValues.GetData().Query<TaskActionDetailInfo>(x => x.taskid == task.taskid);
            bool b = GlobalValues.GetData().Delete<TaskActionDetailInfo>(taskActionDetailInfos);
            if (!b)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 删除站点动作信息失败！");
                return;
            }
            CommonTaskActionDetailInfos(task, stationget, stationput, devidget, devidput, tasktypeinfo, devid);
        }
        /// <summary>
        /// 正常取放任务解析-取空放空
        /// </summary>
        /// <param name="task"></param>
        private void CommonTaskDetection02(TaskInfo task)
        {
            var devid = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devid);
            if (devid == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的设备编号数据信息不存在！");
                return;
            }
            var tasktypeinfo = GlobalValues.GetData().FirstOrDefault<TaskTypeInfo>(x => x.tasktype == task.tasktype);
            if (tasktypeinfo == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的任务类型数据信息不存在！");
                return;
            }
            var devidget = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devidget && x.emptystation != 0);
            if (devidget == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备1信息不存在/空轴站点为0！");
                return;
            }
            var devidput = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devidput && x.emptystation != 0);
            if (devidput == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备2信息不存在/空轴站点为0！");
                return;
            }
            var stationget = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidget.emptystation);
            if (stationget == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备1的空轴站点信息不存在！");
                return;
            }
            var stationput = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidput.emptystation);
            if (stationput == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备2的空轴站点信息不存在！");
                return;
            }
            var taskActionDetailInfos = GlobalValues.GetData().Query<TaskActionDetailInfo>(x => x.taskid == task.taskid);
            bool b = GlobalValues.GetData().Delete<TaskActionDetailInfo>(taskActionDetailInfos);
            if (!b)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 删除站点动作信息失败！");
                return;
            }
            CommonTaskActionDetailInfos(task, stationget, stationput, devidget, devidput, tasktypeinfo, devid);
        }
        private void CommonTaskActionDetailInfos(TaskInfo task, AgvStationInfo stationget, AgvStationInfo stationput, AgvLocationInfo devidget, AgvLocationInfo devidput, TaskTypeInfo taskTypeInfo, AgvLocationInfo devid)
        {
            List<TaskActionDetailInfo> taskActionDetailInfos = new List<TaskActionDetailInfo>();
            CreateTaskActionDetailInfo(task.taskid, devidget.devid, stationget.frontsite, taskTypeInfo.getforntaction, taskTypeInfo.isplace1, taskActionDetailInfos, devidget.minheight, 0);
            CreateTaskActionDetailInfo(task.taskid, devidget.devid, stationget.station, taskTypeInfo.gettargetaction, taskTypeInfo.isplace2, taskActionDetailInfos, devidget.maxheight, devidget.minheight);
            CreateTaskActionDetailInfo(task.taskid, devidget.devid, stationget.backsite, taskTypeInfo.getrearaction, taskTypeInfo.isplace3, taskActionDetailInfos, devidget.endheight);
            CreateTaskActionDetailInfo(task.taskid, stationget.finalsite, taskActionDetailInfos);


            CreateTaskActionDetailInfo(task.taskid, devidput.devid, stationput.frontfrontsite, taskTypeInfo.putforntforntaction, true, taskActionDetailInfos, 0, 0);
            CreateTaskActionDetailInfo(task.taskid, devidput.devid, stationput.frontsite, taskTypeInfo.putforntaction, taskTypeInfo.isplace4, taskActionDetailInfos, devidput.maxheight, 0);
            CreateTaskActionDetailInfo(task.taskid, devidput.devid, stationput.station, taskTypeInfo.puttargetaction, taskTypeInfo.isplace5, taskActionDetailInfos, devidput.minheight, devidput.maxheight);
            CreateTaskActionDetailInfo(task.taskid, devidput.devid, stationput.backsite, taskTypeInfo.putrearaction, taskTypeInfo.isplace6, taskActionDetailInfos, devidput.endheight);
            CreateTaskActionDetailInfo(task.taskid, stationput.finalsite, taskActionDetailInfos);

            if (taskActionDetailInfos.Count == 0)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 根据任务类型生产动作数为0！");
            }
            int index = 1;
            foreach (var item in taskActionDetailInfos)
            {
                item.index = index;
                index++;
            }
            bool b = GlobalValues.GetData().Insert<TaskActionDetailInfo>(taskActionDetailInfos);
            if (!b) return;
            task.areatype = devid.areatype;
            task.stationget = stationget.station;
            task.stationput = stationput.station;
            task.isissued = true;
            GlobalValues.GetData().Update<TaskInfo>(task);
        }
        #endregion
        #region 形成详细动作
        private void CreateTaskActionDetailInfo(string taskid, string devid, int station, string actions, bool isplace, List<TaskActionDetailInfo> taskActionDetailInfos, decimal height = 0, decimal frontheight = 0)
        {
            if (station == 0) return;
            string[] lists = StringProcess.Split(actions);
            foreach (var list in lists)
            {
                if (int.TryParse(list, out int result))
                {
                    TaskActionDetailInfo taskActionDetailInfo = new TaskActionDetailInfo()
                    {
                        taskid = taskid,
                        devid = devid,
                        station = station,
                        action = result,
                        frontheight = frontheight,
                        height = height,
                        isplace = isplace,
                        createtime = StringProcess.NowTime,
                    };
                    taskActionDetailInfos.Add(taskActionDetailInfo);

                }
            }
        }
        private void CreateTaskActionDetailInfo(string taskid, int station, List<TaskActionDetailInfo> taskActionDetailInfos)
        {
            if (station == 0) return;
            TaskActionDetailInfo taskActionDetailInfo = new TaskActionDetailInfo()
            {
                taskid = taskid,
                station = station,
                createtime = StringProcess.NowTime,
            };
            taskActionDetailInfos.Add(taskActionDetailInfo);

        }
        #endregion
        #region 双举升
        /// <summary>
        /// 双举升-取满取空
        /// </summary>
        /// <param name="task"></param>
        private void DoubleLiftTaskDetection01(TaskInfo task)
        {
            var devid = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devid);
            if (devid == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的设备编号数据信息不存在！");
                return;
            }

            var tasktypeinfo = GlobalValues.GetData().FirstOrDefault<TaskTypeInfo>(x => x.tasktype == task.tasktype);
            if (tasktypeinfo == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的任务类型数据信息不存在！");
                return;
            }
            var tasktypeinfo1 = GlobalValues.GetData().FirstOrDefault<TaskTypeInfo>(x => x.tasktype == task.tasktype1);
            if (tasktypeinfo1 == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的任务类型绑定的数据信息-{task.tasktype1}不存在！");
                return;
            }

            var devidget = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devidget && x.fullstation != 0);
            if (devidget == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备1信息不存在/满料站点为0！");
                return;
            }
            var devidgetput = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devidgetput && x.fullstation != 0 && x.emptystation != 0);
            if (devidgetput == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的取放点信息不存在/满料/空轴站点为0！");
                return;
            }
            var devidput = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devidput && x.emptystation != 0);
            if (devidput == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备2信息不存在/空轴站点为0！");
                return;
            }

            var stationget = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidget.fullstation);
            if (stationget == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备1的满料站点信息不存在！");
                return;
            }
            var getputstation1 = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidgetput.emptystation);
            if (getputstation1 == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的取放点的空轴点信息不存在！");
                return;
            }
            var getputstation = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidgetput.fullstation);
            if (getputstation == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的取放点的满站点信息不存在！");
                return;
            }
            var stationput = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidput.emptystation);
            if (stationput == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备2的空轴点信息不存在！");
                return;
            }
            var taskActionDetailInfos = GlobalValues.GetData().Query<TaskActionDetailInfo>(x => x.taskid == task.taskid);
            bool b = GlobalValues.GetData().Delete<TaskActionDetailInfo>(taskActionDetailInfos);
            if (!b)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 删除站点动作信息失败！");
                return;
            }
            DoubleLiftTaskActionDetailInfos(task, stationget, getputstation1, getputstation, stationput, devidget, devidgetput, devidput, tasktypeinfo, tasktypeinfo1, devid);
        }
        /// <summary>
        /// 双举升-取空取满
        /// </summary>
        /// <param name="task"></param>
        private void DoubleLiftTaskDetection02(TaskInfo task)
        {
            var devid = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devid);
            if (devid == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的设备编号数据信息不存在！");
                return;
            }

            var tasktypeinfo = GlobalValues.GetData().FirstOrDefault<TaskTypeInfo>(x => x.tasktype == task.tasktype);
            if (tasktypeinfo == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的任务类型数据信息不存在！");
                return;
            }
            var tasktypeinfo1 = GlobalValues.GetData().FirstOrDefault<TaskTypeInfo>(x => x.tasktype == task.tasktype1);
            if (tasktypeinfo1 == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的任务类型绑定的数据信息-{task.tasktype1}不存在！");
                return;
            }

            var devidget = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devidget && x.emptystation != 0);
            if (devidget == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备1信息不存在/空轴站点为0！");
                return;
            }
            var devidgetput = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devidgetput && x.fullstation != 0 && x.emptystation != 0);
            if (devidgetput == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的取放点信息不存在/满料/空轴站点为0！");
                return;
            }
            var devidput = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devidput && x.fullstation != 0);
            if (devidput == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备2信息不存在/满料站点为0！");
                return;
            }

            var stationget = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidget.emptystation);
            if (stationget == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备1的空轴站点信息不存在！");
                return;
            }
            var getputstation1 = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidgetput.fullstation);
            if (getputstation1 == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的取放点的满料点信息不存在！");
                return;
            }
            var getputstation = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidgetput.emptystation);
            if (getputstation == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的取放点的空轴站点信息不存在！");
                return;
            }
            var stationput = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidput.fullstation);
            if (stationput == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备2的满料点信息不存在！");
                return;
            }
            var taskActionDetailInfos = GlobalValues.GetData().Query<TaskActionDetailInfo>(x => x.taskid == task.taskid);
            bool b = GlobalValues.GetData().Delete<TaskActionDetailInfo>(taskActionDetailInfos);
            if (!b)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 删除站点动作信息失败！");
                return;
            }
            DoubleLiftTaskActionDetailInfos(task, stationget, getputstation1, getputstation, stationput, devidget, devidgetput, devidput, tasktypeinfo, tasktypeinfo1, devid);
        }
        private void DoubleLiftTaskActionDetailInfos(TaskInfo task, AgvStationInfo stationget, AgvStationInfo getputstation1, AgvStationInfo getputstation, AgvStationInfo stationput,
            AgvLocationInfo devidget, AgvLocationInfo devidgetput, AgvLocationInfo devidput, TaskTypeInfo taskTypeInfo, TaskTypeInfo taskTypeInfo1, AgvLocationInfo devid)
        {

            List<TaskActionDetailInfo> taskActionDetailInfos = new List<TaskActionDetailInfo>();
            //取缓存架
            CreateTaskActionDetailInfo(task.taskid, devidget.devid, stationget.frontsite, taskTypeInfo.getforntaction, taskTypeInfo.isplace1, taskActionDetailInfos, devidget.minheight, 0);
            CreateTaskActionDetailInfo(task.taskid, devidget.devid, stationget.station, taskTypeInfo.gettargetaction, taskTypeInfo.isplace2, taskActionDetailInfos, devidget.maxheight, devidget.minheight);
            CreateTaskActionDetailInfo(task.taskid, devidget.devid, stationget.backsite, taskTypeInfo.getrearaction, taskTypeInfo.isplace3, taskActionDetailInfos, devidget.endheight);
            CreateTaskActionDetailInfo(task.taskid, stationget.finalsite, taskActionDetailInfos);

            //主机取
            CreateTaskActionDetailInfo(task.taskid, devidgetput.devid, getputstation1.frontsite, taskTypeInfo.putforntaction, taskTypeInfo.isplace4, taskActionDetailInfos, devidgetput.minheight, 0);
            CreateTaskActionDetailInfo(task.taskid, devidgetput.devid, getputstation1.station, taskTypeInfo.puttargetaction, taskTypeInfo.isplace5, taskActionDetailInfos, devidgetput.maxheight, devidgetput.minheight);
            CreateTaskActionDetailInfo(task.taskid, devidgetput.devid, getputstation1.backsite, taskTypeInfo.putrearaction, taskTypeInfo.isplace6, taskActionDetailInfos, devidgetput.endheight);
            CreateTaskActionDetailInfo(task.taskid, getputstation1.finalsite, taskActionDetailInfos);

            //主机放
            CreateTaskActionDetailInfo(task.taskid, devidgetput.devid, getputstation.frontsite, taskTypeInfo1.getforntaction, taskTypeInfo1.isplace1, taskActionDetailInfos, devidgetput.maxheight, 0);
            CreateTaskActionDetailInfo(task.taskid, devidgetput.devid, getputstation.station, taskTypeInfo1.gettargetaction, taskTypeInfo1.isplace2, taskActionDetailInfos, devidgetput.minheight, devidgetput.maxheight);
            CreateTaskActionDetailInfo(task.taskid, devidgetput.devid, getputstation.backsite, taskTypeInfo1.getrearaction, taskTypeInfo1.isplace3, taskActionDetailInfos, devidgetput.endheight);
            CreateTaskActionDetailInfo(task.taskid, getputstation.finalsite, taskActionDetailInfos);

            //放缓存架
            //用做地磅称重
            CreateTaskActionDetailInfo(task.taskid, devidput.devid, stationput.frontfrontsite, taskTypeInfo1.putforntforntaction, true, taskActionDetailInfos, 0, 0);
            CreateTaskActionDetailInfo(task.taskid, devidput.devid, stationput.frontsite, taskTypeInfo1.putforntaction, taskTypeInfo1.isplace4, taskActionDetailInfos, devidput.maxheight, 0);
            CreateTaskActionDetailInfo(task.taskid, devidput.devid, stationput.station, taskTypeInfo1.puttargetaction, taskTypeInfo1.isplace5, taskActionDetailInfos, devidput.minheight, devidput.maxheight);
            CreateTaskActionDetailInfo(task.taskid, devidput.devid, stationput.backsite, taskTypeInfo1.putrearaction, taskTypeInfo1.isplace6, taskActionDetailInfos, devidput.endheight);
            CreateTaskActionDetailInfo(task.taskid, stationput.finalsite, taskActionDetailInfos);
            if (taskActionDetailInfos.Count == 0)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 根据任务类型生产动作数为0！");
            }
            int index = 1;
            foreach (var item in taskActionDetailInfos)
            {
                item.index = index;
                index++;
            }
            bool b = GlobalValues.GetData().Insert<TaskActionDetailInfo>(taskActionDetailInfos);
            if (!b) return;
            task.areatype = devid.areatype;
            task.stationget = stationget.station;
            task.stationput = stationput.station;
            task.isissued = true;
            GlobalValues.GetData().Update<TaskInfo>(task);
        }
        #endregion
    }
}
