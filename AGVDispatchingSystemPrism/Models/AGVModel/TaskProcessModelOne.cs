using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Documents;
using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using log4net.Core;
using Newtonsoft.Json;

namespace AGVDispatchingSystemPrism.Models
{
    public partial class TaskProcessModel
    { 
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
                    //GlobalValues.ProcessPoint(list.id, ReadOrWriteType.WriteOrRead, list.hearvalue, out object retvalue);
                    GlobalValues.ProcessPoint(list.id, ReadOrWriteType.Read, false, out object retvalue);//20250711
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"方法名-RefreshHostOne：{ex.Message}");
            }
        } 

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
                    //CreateTaskAll_KT();// 空托回立库任务

                    IsTssuedTask();   //刷新任务处理,生成AGV动作

                    TaskLogProcessing(); //任务日志处理

                    Task.Delay(PineMath.TwoTime).Wait();
                }
                catch (Exception ex)
                {
                    LogClass.Push($"方法名-TaskProcess：{ex.Message}");
                    Task.Delay(PineMath.MaxTime).Wait();
                }
            }
        }

        /// <summary>
        /// 刷新任务处理
        /// </summary>
        private void CreateTaskAll_KT()
        {
            var taskinfoList = GlobalValues.GetData().Query<TaskInfo>(x => x.tasktype == (int)TaskTypeEnum.out_kt && x.actiontype == 0 && !x.isissued);
            foreach (var taskinfo in taskinfoList)
            {
                try
                {
                    bool b = false;
                    if (!string.IsNullOrEmpty(taskinfo.devidput)) continue;

                    var addressinfo = GlobalValues.GetData().FirstOrDefault<SysAddressInfo>(x => x.addresstype == (int)InterfaceEnum.WMS_Kt_Back && x.isenable);
                    if (addressinfo == null)
                    {
                        GlobalValues.TaskRemark(taskinfo, "接口管理中出入库申请接口地址未启用或者配置");
                        continue;
                    }

                    var WmsKt = new
                    {
                    };
                    string value = JsonConvert.SerializeObject(WmsKt);
                    string strResult = null;
                    b = GlobalValues.GetInterfaceUseClass().WritePost(addressinfo.address, value, ref strResult);
                    if (!b)
                    {
                        GlobalValues.TaskRemark(taskinfo, strResult);
                        continue;
                    }
    
                }
                catch (Exception ex)
                {
                    LogClass.Push($"方法名-CreateTaskAll_KT：{ex.Message}");
                }
            }
        }
 
        /// <summary>
        /// 任务处理
        /// </summary>
        private void IsTssuedTask()
        {
            var tasks = GlobalValues.GetData().Query<TaskInfo>(x => x.tasktype != 0 && x.actiontype != 0 && x.isissued == false);
            foreach (var task in tasks)
            {
                try
                {
                    switch ((ActionTypeEnum)task.actiontype)
                    {
                        case ActionTypeEnum.Action7://满轴站点搬运-完成
                            CommonTaskDetection01(task);//取满放满
                            break;
                        case ActionTypeEnum.Action8://空轴站点搬运-完成
                            CommonTaskDetection02(task);//取空放空
                            break;
                        case ActionTypeEnum.Action9: //室外AGV空托入库
                            CommonTaskDetection01_kt(task);//只去放货点动作
                            break;
                        case ActionTypeEnum.Action10: //室外AGV满托去碳化
                            CommonTaskDetection10(task);
                            break;
                        case ActionTypeEnum.Action100:
                            ChargeOrRestDetailInfo(task);
                            break;
                        default:
                            break;
                    }
                    Task.Delay(PineMath.MaxTime).Wait();
                }
                catch (Exception ex)
                {
                    LogClass.Push($"任务号：{task.taskid} 出现异常：{ex.Message}");
                }
            }
        }

        /// <summary>
        /// 室外AGV空托入库,只去放货点动作
        /// </summary>
        /// <param name="task"></param>
        private void CommonTaskDetection01_kt(TaskInfo task)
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
            var devidget = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devidget && x.station != 0);
            if (devidget == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备1信息不存在/满料站点为0！");
                return;
            }
            var devidput = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devidput && x.station != 0);
            if (devidput == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备2信息不存在/满料站点为0！");
                return;
            }
            var stationget = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidget.station);
            if (stationget == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备1的满料站点信息不存在！");
                return;
            }
            var stationput = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidput.station);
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
            GlobalValues.TaskRemark(task, $"ok");

            CommonTaskActionDetailInfos_kt(task, stationget, stationput, devidget, devidput, tasktypeinfo, devid);
        }
        /// <summary>
        /// 室外AGV空托入库
        /// </summary>
        /// <param name="task"></param>
        /// <param name="stationget"></param>
        /// <param name="stationput"></param>
        /// <param name="devidget"></param>
        /// <param name="devidput"></param>
        /// <param name="taskTypeInfo"></param>
        /// <param name="devid"></param>
        private void CommonTaskActionDetailInfos_kt(TaskInfo task, AgvStationInfo stationget, AgvStationInfo stationput, AgvLocationInfo devidget, AgvLocationInfo devidput, TaskTypeInfo taskTypeInfo, AgvLocationInfo devid)
        {
            List<TaskActionDetailInfo> taskActionDetailInfos = new List<TaskActionDetailInfo>();
            CreateTaskActionDetailInfo(task.taskid, devidget.devid, stationget.frontsite, taskTypeInfo.getforntaction, taskTypeInfo.isplace1, taskActionDetailInfos, devidget.minheight, 0);
            CreateTaskActionDetailInfo(task.taskid, devidget.devid, stationget.station, taskTypeInfo.gettargetaction, taskTypeInfo.isplace2, taskActionDetailInfos, devidget.maxheight, devidget.minheight);
            CreateTaskActionDetailInfo(task.taskid, devidget.devid, stationget.backsite, taskTypeInfo.getrearaction, taskTypeInfo.isplace3, taskActionDetailInfos, devidget.endheight);
            CreateTaskActionDetailInfo(task.taskid, stationget.finalsite, taskActionDetailInfos);

            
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
            var devidget = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devidget && x.station != 0);
            if (devidget == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备1信息不存在/满料站点为0！");
                return;
            }
            var devidput = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devidput && x.station != 0);
            if (devidput == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备2信息不存在/满料站点为0！");
                return;
            }
            var stationget = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidget.station);
            if (stationget == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备1的满料站点信息不存在！");
                return;
            }
            var stationput = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidput.station);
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
            GlobalValues.TaskRemark(task, $"ok");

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
            var devidget = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devidget && x.station1 != 0);
            if (devidget == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备1信息不存在/空轴站点为0！");
                return;
            }
            var devidput = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devidput && x.station1 != 0);
            if (devidput == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备2信息不存在/空轴站点为0！");
                return;
            }
            var stationget = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidget.station1);
            if (stationget == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备1的空轴站点信息不存在！");
                return;
            }
            var stationput = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidput.station1);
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

        /// <summary>
        /// 室外车满托
        /// </summary>
        /// <param name="task"></param>
        private void CommonTaskDetection10(TaskInfo task)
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
            var devidget = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devidget && x.station != 0);
            if (devidget == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备1信息不存在/满料站点为0！");
                return;
            }
            var devidput = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devidput && x.station != 0);
            if (devidput == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备2信息不存在/满料站点为0！");
                return;
            }
            var stationget = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidget.station);
            if (stationget == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备1的满料站点信息不存在！");
                return;
            }
            var stationput = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidput.station);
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
            GlobalValues.TaskRemark(task, $"ok");

            CommonTaskActionDetailInfos10(task, stationget, stationput, devidget, devidput, tasktypeinfo, devid);
        }
        //室外车
        private void CommonTaskActionDetailInfos10(TaskInfo task, AgvStationInfo stationget, AgvStationInfo stationput, AgvLocationInfo devidget, AgvLocationInfo devidput, TaskTypeInfo taskTypeInfo, AgvLocationInfo devid)
        {
            List<TaskActionDetailInfo> taskActionDetailInfos = new List<TaskActionDetailInfo>();
            CreateTaskActionDetailInfo(task.taskid, devidget.devid, stationget.station, taskTypeInfo.getforntaction, taskTypeInfo.isplace1, taskActionDetailInfos, devidget.minheight, 0);
            CreateTaskActionDetailInfo(task.taskid, devidget.devid, stationget.station, taskTypeInfo.gettargetaction, taskTypeInfo.isplace2, taskActionDetailInfos, devidget.maxheight, devidget.minheight);
            CreateTaskActionDetailInfo(task.taskid, devidget.devid, stationget.station, taskTypeInfo.getrearaction, taskTypeInfo.isplace3, taskActionDetailInfos, devidget.endheight);
            CreateTaskActionDetailInfo(task.taskid, stationget.finalsite, taskActionDetailInfos);

            CreateTaskActionDetailInfo(task.taskid, devidput.devid, stationput.availableint1, taskTypeInfo.putforntforntaction, true, taskActionDetailInfos, 0, 0);//碳化中转点1
            CreateTaskActionDetailInfo(task.taskid, devidput.devid, stationput.availableint2, taskTypeInfo.putforntforntaction, true, taskActionDetailInfos, 0, 0);//碳化中转点2
            CreateTaskActionDetailInfo(task.taskid, devidput.devid, stationput.availableint3, taskTypeInfo.putforntforntaction, true, taskActionDetailInfos, 0, 0);//碳化中转点3

            CreateTaskActionDetailInfo(task.taskid, devidput.devid, stationput.station, taskTypeInfo.putforntaction, taskTypeInfo.isplace4, taskActionDetailInfos, devidput.maxheight, 0);
            CreateTaskActionDetailInfo(task.taskid, devidput.devid, stationput.station, taskTypeInfo.puttargetaction, taskTypeInfo.isplace5, taskActionDetailInfos, devidput.minheight, devidput.maxheight);
            CreateTaskActionDetailInfo(task.taskid, devidput.devid, stationput.station, taskTypeInfo.putrearaction, taskTypeInfo.isplace6, taskActionDetailInfos, devidput.endheight);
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
            CommonTaskActionDetailInfos(task, stationget, tasktypeinfo);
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
                        //createtime = StringProcess.NowTime,
                        createtime = StringProcess.NowTime3,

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
                //createtime = StringProcess.NowTime,
                createtime = StringProcess.NowTime3,
            };
            taskActionDetailInfos.Add(taskActionDetailInfo);
        }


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
                    //取料完成,不对接wms
                    if (tasklog.ispickcomplete && !tasklog.ispickup)
                    {
                        tasklog.ispickup = true;
                        tasklog.ispickuptime = StringProcess.NowTime3;

                        //if (address == null || string.IsNullOrEmpty(address.address))
                        //{
                        //    tasklog.ispickup = true;
                        //    tasklog.ispickuptime = StringProcess.NowTime;
                        //}
                        //else
                        //{
                        //    taskLogClass.taskstate = (int)SchTaskState.CompleteReclaim;
                        //    b = GlobalValues.TaskLogUpload(address.address, taskLogClass, ref message);
                        //    if (b)
                        //    {
                        //        tasklog.ispickup = true;
                        //        tasklog.ispickuptime = StringProcess.NowTime;
                        //    }
                        //    else
                        //    {
                        //        return;
                        //    }
                        //}
                    }
                    //放料完成,不对接wms
                    if (tasklog.isputcomplete && !tasklog.isputup)
                    {
                        tasklog.isputup = true;
                        tasklog.isputuptime = StringProcess.NowTime3;
                        //if (address == null || string.IsNullOrEmpty(address.address))
                        //{
                        //    tasklog.isputup = true;
                        //    tasklog.isputuptime = StringProcess.NowTime;
                        //}
                        //else
                        //{
                        //    taskLogClass.taskstate = (int)SchTaskState.FinishTask;
                        //    b = GlobalValues.TaskLogUpload(address.address, taskLogClass, ref message);
                        //    if (b)
                        //    {
                        //        tasklog.isputup = true;
                        //        tasklog.isputuptime = StringProcess.NowTime;
                        //    }
                        //    else
                        //    {
                        //        return;
                        //    }
                        //}
                    }
                    //任务删除/取料状态反馈
                    if (tasklog.isdelete && !tasklog.isdeleteup)
                    {
                        if (address == null || string.IsNullOrEmpty(address.address))
                        {
                            tasklog.isdeleteup = true;
                            tasklog.isdeleteuptime = StringProcess.NowTime3;
                        }
                        else
                        {
                            //taskLogClass.taskstate = (int)SchTaskState.CanceledTask;//20260711
                            taskLogClass.taskstate = 3;//WMS中,发3代表取消任务

                            b = GlobalValues.TaskLogUpload(address.address, taskLogClass, ref message);
                            if (b)
                            {
                                tasklog.isdeleteup = true;
                                tasklog.isdeleteuptime = StringProcess.NowTime3;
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





        #endregion 线程2

 
 
        
    }
}