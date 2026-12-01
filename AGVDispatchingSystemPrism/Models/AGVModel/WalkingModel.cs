using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Model;
using AGVDispatchingSystemPrism.Properties;
using log4net;
using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Security.Policy;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Http.Results;
using System.Windows.Documents;

namespace AGVDispatchingSystemPrism.Models
{
    public class WalkingModel
    {
        #region 基础属性

        /// <summary>
        /// 记录时间的起始时间  20240413
        /// </summary>
        public DateTime startime { get; set; }

        /// <summary>
        /// AGVModel
        /// </summary>
        private AGVModel AGVModel;

        /// <summary>
        ///总共站点
        /// </summary>
        public List<int> Path_Total { get; set; } = new List<int>();

        /// <summary>
        /// 经过站点
        /// </summary>
        public List<int> Path_Passed { get; set; } = new List<int>();

        /// <summary>
        /// 未经过站点
        /// </summary>
        public List<int> Path_Left { get; set; } = new List<int>();

        public List<int> WalkingRoute { get; set; } = new List<int>();

        public List<StationPackage> walkingRoutePackage = new List<StationPackage>();

        #endregion 基础属性

        #region 构造函数

        public WalkingModel(AGVModel aGVModel)
        {
            this.AGVModel = aGVModel;
        }

        #endregion 构造函数

        #region 初始化重置方法

        /// <summary>
        /// 重置所有路径、站点、状态数据
        /// </summary>
        public void ReturnInitial()
        {
            Path_Total.Clear();
            Path_Passed.Clear();
            Path_Left.Clear();
            walkingRoutePackage.Clear();
            AGVModel.PathViewModel.PathClear();
        }

        /// <summary>
        /// 初始化路径与站点信息
        /// </summary>
        /// <param name="path"></param>
        /// <param name="taskActionDetailInfo"></param>
        public void InitPath(IEnumerable<int> path, TaskActionDetailInfo taskActionDetailInfo)
        {
            foreach (var index in path)
            {
                StationPackage stationPackage = new StationPackage()
                {
                    station = index,
                };
                if (index == taskActionDetailInfo.station)
                {
                    stationPackage.taskActionDetails.Add(taskActionDetailInfo);
                }
                walkingRoutePackage.Add(stationPackage);
            }
            Path_Total.AddRange(path);
            Path_Left.AddRange(path);
            AGVModel.PathViewModel.Path_Total(Path_Total);
        }

        #endregion 初始化重置方法

        #region 站点占用与释放（线程安全）

        /// <summary>
        /// 线程锁对象（20240702-新版）
        /// </summary>
        private string lockDequeue = "WalkingModel";

        /// <summary>
        /// 占用站点
        /// </summary>
        public void Enqueue(StationPackage stationPackage)
        {
            lock (lockDequeue)
            {
                stationPackage.isOccupy = true;
            }
        }


        /// <summary>
        /// 无法释放前置站点
        /// </summary>
        /// <param name="AGVPreviousStation"></param>
        public void Dequeue(int AGVPreviousStation)
        {
            lock (lockDequeue)
            {
                try
                {
                    if (Path_Total.Count != 0)
                    {
                        StationPackage stationPackage = walkingRoutePackage.FirstOrDefault(x => x.station == AGVPreviousStation && x.isOccupy && !x.isRelease);
                        if (stationPackage != null)
                        {
                            //AGVModel.logclass.Push($"准备释放站点【{AGVPreviousStation}】，任务编号id【{AGVModel.TaskInfo?.id}】");
                            var lists = walkingRoutePackage.Where(x => x.isOccupy && !x.isRelease);
                            foreach (var list in lists)
                            {
                                if (list.station == AGVPreviousStation) break;
                                list.isRelease = true;
                                Path_Left.Remove(list.station);
                                Path_Passed.Add(list.station);
                            }
                            List<int> left = Path_Left.Take(GlobalValues.GetSetting().StationNumberDifference + 1).ToList();
                            GlobalValues.GetQueueModel().ReleaseStation(AGVModel.agvinfo.devid, left, Path_Passed);
                        }
                    }
                }
                catch (Exception ex)
                {
                    AGVModel.logclass.Push($"释放当前站点【{AGVPreviousStation}】之前站点报错【{ex.Message}】!");
                }
            }
        }

        #endregion 站点占用与释放（线程安全）

        #region 路径规划与避让

        /// <summary>
        /// 生成任务完整路径
        /// </summary>
        /// <param name="aGVCurrentStation"></param>
        /// <param name="taskActionDetailInfos"></param>
        /// <returns></returns>
        public List<int> TaskObjPath(int aGVCurrentStation, IEnumerable<TaskActionDetailInfo> taskActionDetailInfos)
        {
            try
            {
                ReturnInitial();
                int currentstation = aGVCurrentStation;
                Path_Passed.Add(currentstation);
                List<int> paths = new List<int>();
                foreach (var taskActionDetailInfo in taskActionDetailInfos)
                {
                    if (walkingRoutePackage.Count() != 0)
                    {
                        StationPackage stationPackage = walkingRoutePackage.Last();
                        if (stationPackage.station == taskActionDetailInfo.station)
                        {
                            stationPackage.taskActionDetails.Add(taskActionDetailInfo);
                            continue;
                        }
                    }

                    AGVModel.logclass.Push($"动作起点【{currentstation}】,目标站点【{taskActionDetailInfo.station}】!任务编号：【{AGVModel.TaskInfo.taskid}】");
                    var path = GlobalValues.GetStationNetwork().CalcShortestRoute(currentstation, taskActionDetailInfo.station);
                    if ((path == null || path.Count == 0) && aGVCurrentStation != taskActionDetailInfo.station)
                    {
                        AGVModel.logclass.Push($"动作起点【{currentstation}】到目标站点【{taskActionDetailInfo.station}】没有规划路径!任务编号：【{AGVModel.TaskInfo.taskid}】");
                        return null;
                    }
                    //path.RemoveAt(0);
                    InitPath(path, taskActionDetailInfo);
                    paths.AddRange(path);
                    currentstation = taskActionDetailInfo.station;
                }
                int index = 0;
                foreach (var item in walkingRoutePackage)
                {
                    item.index = index;
                    index++;
                }
                StringBuilder stringBuilder = new StringBuilder();
                stringBuilder.Append($"Deviceid为【{AGVModel.agvinfo.devid}】的小车现进行路径规划：");
                foreach (int p in paths)
                {
                    stringBuilder.Append($"站点【{p}】--");
                }
                AGVModel.logclass.Push(stringBuilder.ToString());
                return paths;
            }
            catch (Exception ex)
            {
                AGVModel.logclass.Push($"规划路径出现错误【{ex.Message}】;任务编号【{AGVModel.TaskInfo.taskid}】");
                return null;
            }
        }

        /// <summary>
        /// 避让路径插入（原路退回）
        /// </summary>
        /// <param name="pIndex"></param>
        /// <param name="pindex"></param>
        /// <param name="path"></param>
        public void ADDPath(int pIndex, int pindex, List<int> path)
        {
            int laststation = path.Last();
            List<int> lists = new List<int>();
            foreach (var index in path)
            {
                StationPackage stationPackage = new StationPackage
                {
                    station = index,
                };
                if (laststation == index)
                {
                    var taskActionDetailInfo1 = new TaskActionDetailInfo()
                    {
                        station = laststation,
                        action = (int)AGVActionEnum.SysStatus05,
                        //createtime = StringProcess.NowTime,
                        createtime = StringProcess.NowTime3,
                    };
                    var taskActionDetailInfo2 = new TaskActionDetailInfo()
                    {
                        station = laststation,
                        action = (int)AGVActionEnum.SysStatus06,
                        //createtime = StringProcess.NowTime,
                        createtime = StringProcess.NowTime3,
                    };
                    stationPackage.taskActionDetails.Add(taskActionDetailInfo1);
                    stationPackage.taskActionDetails.Add(taskActionDetailInfo2);
                }
                Path_Left.Insert(pindex, index);
                walkingRoutePackage.Insert(pIndex, stationPackage);
                pIndex++;
                pindex++;
            }
            lists.AddRange(path);
            path.Reverse();
            path.RemoveAt(0);
            foreach (var index in path)
            {
                StationPackage stationPackage = new StationPackage
                {
                    station = index,
                };
                Path_Left.Insert(pindex, index);
                walkingRoutePackage.Insert(pIndex, stationPackage);
                pIndex++;
                pindex++;
            }
            lists.AddRange(path);

            StringBuilder stringBuilder = new StringBuilder();
            stringBuilder.Append($"避让规划：");
            foreach (var p in lists)
            {
                stringBuilder.Append($"站点{p},");
            }
            AGVModel.logclass.Push(stringBuilder.ToString());

            stringBuilder = new StringBuilder();
            stringBuilder.Append($"小车新路线：");
            foreach (var p in walkingRoutePackage)
            {
                stringBuilder.Append($"站点{p.station},");
            }
            AGVModel.logclass.Push(stringBuilder.ToString());
        }

        /// <summary>
        /// 避让路径插入（新路执行）
        /// </summary>
        /// <param name="pIndex"></param>
        /// <param name="pindex"></param>
        /// <param name="path"></param>
        public void ADDPath(int pIndex, int pindex, List<int> path1, List<int> path2)
        {
            int laststation = path1.Last();
            List<int> lists = new List<int>();
            foreach (var index in path1)
            {
                StationPackage stationPackage = new StationPackage
                {
                    station = index,
                };
                if (laststation == index)
                {
                    var taskActionDetailInfo1 = new TaskActionDetailInfo()
                    {
                        station = laststation,
                        action = (int)AGVActionEnum.SysStatus05,
                        createtime = StringProcess.NowTime,
                    };
                    var taskActionDetailInfo2 = new TaskActionDetailInfo()
                    {
                        station = laststation,
                        action = (int)AGVActionEnum.SysStatus06,
                        createtime = StringProcess.NowTime,
                    };
                    stationPackage.taskActionDetails.Add(taskActionDetailInfo1);
                    stationPackage.taskActionDetails.Add(taskActionDetailInfo2);
                }
                Path_Left.Insert(pindex, index);
                walkingRoutePackage.Insert(pIndex, stationPackage);
                pIndex++;
                pindex++;
            }
            lists.AddRange(path1);
            path2.RemoveAt(0);
            foreach (var index in path2)
            {
                StationPackage stationPackage = new StationPackage
                {
                    station = index,
                };
                Path_Left.Insert(pindex, index);
                walkingRoutePackage.Insert(pIndex, stationPackage);
                pIndex++;
                pindex++;
            }
            lists.AddRange(path2);

            StringBuilder stringBuilder = new StringBuilder();
            stringBuilder.Append($"避让规划：");
            foreach (var p in lists)
            {
                stringBuilder.Append($"站点{p},");
            }
            AGVModel.logclass.Push(stringBuilder.ToString());

            stringBuilder = new StringBuilder();
            stringBuilder.Append($"小车新路线：");
            foreach (var p in walkingRoutePackage)
            {
                stringBuilder.Append($"站点{p.station},");
            }
            AGVModel.logclass.Push(stringBuilder.ToString());
        }

        #endregion 路径规划与避让

        #region 动作执行总入口
        public bool LoadAction(TaskActionDetailInfo taskActionDetailInfo)
        {
            bool b = false;
            try
            {
                switch ((AGVActionEnum)taskActionDetailInfo.action)
                {
                    #region AGV车体控制动作
                    case AGVActionEnum.AGVFetch://1-AGV点位下降
                        b = AGVModel.agvsuperclass.ForkLift((float)taskActionDetailInfo.height, true);
                        break;
                    case AGVActionEnum.AGVFeed://2-AGV点位上升
                        b = AGVModel.agvsuperclass.ForkLift((float)taskActionDetailInfo.height, true);
                        break;
                    case AGVActionEnum.AGVForkLift01://3-AGV高度举升
                        b = AGVModel.agvsuperclass.ForkLift((float)taskActionDetailInfo.height, true);
                        break;
                    case AGVActionEnum.AGVForkLift02://4-AGV高度检测并举升
                        b = AGVModel.agvsuperclass.IsHeightForkLift((float)taskActionDetailInfo.frontheight, (float)taskActionDetailInfo.height, true);
                        break;
                    case AGVActionEnum.AGVDetection01: //5-AGV有货检测
                        b = AGVModel.agvsuperclass.MaterialDetection(true);
                        break;
                    case AGVActionEnum.AGVDetection02: //6-AGV无货检测
                        b = AGVModel.agvsuperclass.MaterialDetection(false);
                        break;
                    case AGVActionEnum.ReleaseAGVQueue://7-释放AGV所在队列
                        b = AGVModel.ReleaseAGVQueue();
                        break;
                    #endregion AGV车体控制动作

                    #region 缓存架检测
                    case AGVActionEnum.CacheStatus01://缓存架有货检测-8
                        //b = AGVModel.agvsuperclass.MaterialDetection02(true);
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            b = AGVModel.agvsuperclass.MaterialDetection02(true);
                            if (b) break;
                            Task.Delay(PineMath.MaxMaxTime).Wait();
                        }
                        break;
                    case AGVActionEnum.CacheStatus02://缓存架无货检测-9
                        //b = AGVModel.agvsuperclass.MaterialDetection02(false);
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            b = AGVModel.agvsuperclass.MaterialDetection02(false);
                            if (b) break;
                            Task.Delay(PineMath.MaxMaxTime).Wait();
                        }
                        break;
                    case AGVActionEnum.DI4_Open://di4开
                        //b = AGVModel.agvsuperclass.DI4_OpenClose(true);
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            b = AGVModel.agvsuperclass.DI4_OpenClose(true);
                            if (b) break;
                            Task.Delay(PineMath.MaxMaxTime).Wait();
                        }
                        break;
                    case AGVActionEnum.DI4_Close://di4关
                        //b = AGVModel.agvsuperclass.DI4_OpenClose(false);
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            b = AGVModel.agvsuperclass.DI4_OpenClose(false);
                            if (b) break;
                            Task.Delay(PineMath.MaxMaxTime).Wait();
                        }
                        break;
                    #endregion 缓存架控制检测

                    #region 系统内部信息处理
                    case AGVActionEnum.SysStatus01://系统内缓存架解绑
                        b = SysStatus01(taskActionDetailInfo);
                        break;

                    case AGVActionEnum.SysStatus02://系统内缓存架绑定
                        b = SysStatus02(taskActionDetailInfo);
                        break;

                    case AGVActionEnum.SysStatus03://系统内删除物料信息
                        b = SysStatus03(taskActionDetailInfo);
                        break;

                    case AGVActionEnum.SysStatus04://系统内记录取料完成
                        b = GlobalValues.GetTaskProcessModel().UpdateTaskState(AGVModel.agvinfo.devid, AGVModel.TaskInfo, TaskStateEnum.PickServed);
                        break;

                    case AGVActionEnum.SysStatus05://系统内记录释放AGV所在队列
                        b = AGVModel.ReleaseAGVQueue();
                        break;

                    case AGVActionEnum.SysStatus06://系统内停顿让AGV停顿
                        b = AGVModel.agvsuperclass.Pause();
                        break;

                    case AGVActionEnum.SysStatus07://16-等待后续任务生成 
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            b = SysStatus07(AGVModel.TaskInfo);
                            if (b) break;
                            Task.Delay(PineMath.MaxTime).Wait();
                        }
                        break;
                    case AGVActionEnum.SysStatus08://系统内缓存架有物料信息
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            b = SysStatus08(taskActionDetailInfo);
                            if (b) break;
                            Task.Delay(PineMath.MaxTime).Wait();
                        }
                        break;
                    #endregion 系统内部信息处理                                         

                    #region 背负车，中复输送线plc
                    case AGVActionEnum.AGV_ApplyGet://【背负车立库输送线】申请PLC取,等待允许
                        b = DevidStatus02(taskActionDetailInfo, 4, 5, true);
                        break;
                    case AGVActionEnum.AGV_GetFinish://【背负车立库输送线】取完成,等待PLC反馈
                        b = DevidStatus02(taskActionDetailInfo, 6, 7, true);
                        break;
                    case AGVActionEnum.AGV_ApplyPut://【背负车立库输送线】申请PLC放,等待允许
                        b = DevidStatus02(taskActionDetailInfo, 0, 1, true);
                        break;
                    case AGVActionEnum.AGV_PutFinish://【背负车立库输送线】取完放,等待PLC反馈
                        b = DevidStatus02(taskActionDetailInfo, 2, 3, true);
                        break;
                    case AGVActionEnum.AGV_PutReset_BeiFu://【背负车立库输送线】复位PLC
                        DevidStatus01(taskActionDetailInfo, 0, ReadOrWriteType.Write, false);
                        DevidStatus01(taskActionDetailInfo, 4, ReadOrWriteType.Write, false);

                        DevidStatus01(taskActionDetailInfo, 2, ReadOrWriteType.Write, false);
                        DevidStatus01(taskActionDetailInfo, 6, ReadOrWriteType.Write, false);
                        b = true;
                        break;
                    #endregion

                    #region 室外大车，中复输送线plc取货申请
                    case AGVActionEnum.AGV_ApplyGet_1://【中复立库输送线】AGV申请取货,等待允许-申请1     
                        if (AGVModel.TaskInfo.leftnum >= 1 && AGVModel.TaskInfo.rightnum >= 1)
                        {
                            bool plc1035 = false;
                            bool plc1034 = false;
                            plc1035 = DevidStatus02(taskActionDetailInfo, 0, 1, true);
                            plc1034 = DevidStatus02(taskActionDetailInfo, 4, 5, true);
                            if (plc1035 && plc1034)
                            {
                                b = true;
                            }
                        }
                        else if (AGVModel.TaskInfo.leftnum >= 1 && AGVModel.TaskInfo.rightnum < 1)
                        {
                            b = DevidStatus02(taskActionDetailInfo, 0, 1, true);
                        }
                        else if (AGVModel.TaskInfo.leftnum < 1 && AGVModel.TaskInfo.rightnum >= 1)
                        {
                            b = DevidStatus02(taskActionDetailInfo, 4, 5, true);
                        }
                        else
                        {
                            b = true;
                        }
                        Task.Delay(PineMath.MaxTime).Wait();
                        break;
                    case AGVActionEnum.AGV_ApplyGet_2://【中复立库输送线】AGV申请取货,等待允许-申请2    66
                        if (AGVModel.TaskInfo.leftnum >= 2 && AGVModel.TaskInfo.rightnum >= 2)
                        {
                            bool plc1035 = false;
                            bool plc1034 = false;
                            plc1035 = DevidStatus02(taskActionDetailInfo, 0, 1, true);
                            plc1034 = DevidStatus02(taskActionDetailInfo, 4, 5, true);
                            if (plc1035 && plc1034)
                            {
                                b = true;
                            }
                        }
                        else if (AGVModel.TaskInfo.leftnum >= 2 && AGVModel.TaskInfo.rightnum < 2)
                        {
                            b = DevidStatus02(taskActionDetailInfo, 0, 1, true);
                        }
                        else if (AGVModel.TaskInfo.leftnum < 2 && AGVModel.TaskInfo.rightnum >= 2)
                        {
                            b = DevidStatus02(taskActionDetailInfo, 4, 5, true);
                        }
                        else
                        {
                            b = true;
                        }
                        Task.Delay(PineMath.MaxTime).Wait();
                        break;
                    case AGVActionEnum.AGV_ApplyGet_3://【中复立库输送线】AGV申请取货,等待允许-申请3    67
                        if (AGVModel.TaskInfo.leftnum >= 3 && AGVModel.TaskInfo.rightnum >= 3)
                        {
                            bool plc1035 = false;
                            bool plc1034 = false;
                            plc1035 = DevidStatus02(taskActionDetailInfo, 0, 1, true);
                            plc1034 = DevidStatus02(taskActionDetailInfo, 4, 5, true);
                            if (plc1035 && plc1034)
                            {
                                b = true;
                            }
                        }
                        else if (AGVModel.TaskInfo.leftnum >= 3 && AGVModel.TaskInfo.rightnum < 3)
                        {
                            b = DevidStatus02(taskActionDetailInfo, 0, 1, true);
                        }
                        else if (AGVModel.TaskInfo.leftnum < 3 && AGVModel.TaskInfo.rightnum >= 3)
                        {
                            b = DevidStatus02(taskActionDetailInfo, 4, 5, true);
                        }
                        else
                        {
                            b = true;
                        }
                        Task.Delay(PineMath.MaxTime).Wait();
                        break;
                    case AGVActionEnum.AGV_GetFinish_1://【中复立库输送线】AGV取货完成,等待反馈-1    68
                        if (AGVModel.TaskInfo.leftnum >= 1 && AGVModel.TaskInfo.rightnum >= 1)
                        {
                            bool plc1035 = false;
                            bool plc1034 = false;
                            plc1035 = DevidStatus02(taskActionDetailInfo, 2, 3, true);
                            plc1034 = DevidStatus02(taskActionDetailInfo, 6, 7, true);
                            if (plc1035 && plc1034)
                            {
                                b = true;
                            }
                        }
                        else if (AGVModel.TaskInfo.leftnum >= 1 && AGVModel.TaskInfo.rightnum < 1)
                        {
                            b = DevidStatus02(taskActionDetailInfo, 2, 3, true);
                        }
                        else if (AGVModel.TaskInfo.leftnum < 1 && AGVModel.TaskInfo.rightnum >= 1)
                        {
                            b = DevidStatus02(taskActionDetailInfo, 6, 7, true);
                        }
                        else
                        {
                            b = true;
                        }
                        Task.Delay(PineMath.MaxTime).Wait();
                        break;
                    case AGVActionEnum.AGV_GetFinish_2://【中复立库输送线】AGV取货完成,等待反馈-2    69
                        if (AGVModel.TaskInfo.leftnum >= 2 && AGVModel.TaskInfo.rightnum >= 2)
                        {
                            bool plc1035 = false;
                            bool plc1034 = false;
                            plc1035 = DevidStatus02(taskActionDetailInfo, 2, 3, true);
                            plc1034 = DevidStatus02(taskActionDetailInfo, 6, 7, true);
                            if (plc1035 && plc1034)
                            {
                                b = true;
                            }
                        }
                        else if (AGVModel.TaskInfo.leftnum >= 2 && AGVModel.TaskInfo.rightnum < 2)
                        {
                            b = DevidStatus02(taskActionDetailInfo, 2, 3, true);
                        }
                        else if (AGVModel.TaskInfo.leftnum < 2 && AGVModel.TaskInfo.rightnum >= 2)
                        {
                            b = DevidStatus02(taskActionDetailInfo, 6, 7, true);
                        }
                        else
                        {
                            b = true;
                        }
                        Task.Delay(PineMath.MaxTime).Wait();
                        break;
                    case AGVActionEnum.AGV_GetFinish_3://【中复立库输送线】AGV取货完成,等待反馈-3     70
                        if (AGVModel.TaskInfo.leftnum >= 3 && AGVModel.TaskInfo.rightnum >= 3)
                        {
                            bool plc1035 = false;
                            bool plc1034 = false;
                            plc1035 = DevidStatus02(taskActionDetailInfo, 2, 3, true);
                            plc1034 = DevidStatus02(taskActionDetailInfo, 6, 7, true);
                            if (plc1035 && plc1034)
                            {
                                b = true;
                            }
                        }
                        else if (AGVModel.TaskInfo.leftnum >= 3 && AGVModel.TaskInfo.rightnum < 3)
                        {
                            b = DevidStatus02(taskActionDetailInfo, 2, 3, true);
                        }
                        else if (AGVModel.TaskInfo.leftnum < 3 && AGVModel.TaskInfo.rightnum >= 3)
                        {
                            b = DevidStatus02(taskActionDetailInfo, 6, 7, true);
                        }
                        else
                        {
                            b = true;
                        }
                        Task.Delay(PineMath.MaxTime).Wait();
                        break;
                    case AGVActionEnum.AGV_GetReset://【中复立库输送线】 取货PLC信号复位     71
                        bool b0 = false;
                        bool b4 = false;
                        bool b2 = false;
                        bool b6 = false;
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            DevidStatus01(taskActionDetailInfo, 0, ReadOrWriteType.WriteOrRead, false);
                            DevidStatus01(taskActionDetailInfo, 4, ReadOrWriteType.WriteOrRead, false);
                            DevidStatus01(taskActionDetailInfo, 2, ReadOrWriteType.WriteOrRead, false);
                            DevidStatus01(taskActionDetailInfo, 6, ReadOrWriteType.WriteOrRead, false);

                            Task.Delay(PineMath.MaxTime).Wait();
                            b0 = DevidStatus01(taskActionDetailInfo, 0, ReadOrWriteType.Read, false);
                            b4 = DevidStatus01(taskActionDetailInfo, 4, ReadOrWriteType.Read, false);
                            b2 = DevidStatus01(taskActionDetailInfo, 2, ReadOrWriteType.Read, false);
                            b6 = DevidStatus01(taskActionDetailInfo, 6, ReadOrWriteType.Read, false);
                            if (b0 && b4 && b2 && b6)
                            {
                                b = true;
                                break;
                            }
                            Task.Delay(PineMath.MaxTime).Wait();
                        }

                        //DevidStatus01(taskActionDetailInfo, 0, ReadOrWriteType.Write, false);
                        //DevidStatus01(taskActionDetailInfo, 4, ReadOrWriteType.Write, false);
                        //Task.Delay(PineMath.MaxTime).Wait();
                        //DevidStatus01(taskActionDetailInfo, 2, ReadOrWriteType.Write, false);
                        //DevidStatus01(taskActionDetailInfo, 6, ReadOrWriteType.Write, false);
                        //b = true;
                        break;
                    #endregion

                    #region 室外大车，中复输送线plc放货
                    case AGVActionEnum.AGV_ApplyPut_1://【中复立库输送线】AGV申请放货,等待允许-申请1     
                        if (AGVModel.TaskInfo.leftnum >= 1 && AGVModel.TaskInfo.rightnum >= 1)
                        {
                            bool plc1035 = false;
                            bool plc1034 = false;
                            plc1035 = DevidStatus02(taskActionDetailInfo, 0, 1, true);
                            plc1034 = DevidStatus02(taskActionDetailInfo, 4, 5, true);
                            if (plc1035 && plc1034)
                            {
                                b = true;
                            }
                        }
                        else if (AGVModel.TaskInfo.leftnum >= 1 && AGVModel.TaskInfo.rightnum < 1)
                        {
                            b = DevidStatus02(taskActionDetailInfo, 0, 1, true);
                        }
                        else if (AGVModel.TaskInfo.leftnum < 1 && AGVModel.TaskInfo.rightnum >= 1)
                        {
                            b = DevidStatus02(taskActionDetailInfo, 4, 5, true);
                        }
                        else
                        {
                            b = true;
                        }
                        Task.Delay(PineMath.MaxTime).Wait();
                        break;
                    case AGVActionEnum.AGV_PutFinish_1://【中复立库输送线】AGV放货完成,等待反馈-1    68
                        if (AGVModel.TaskInfo.leftnum >= 1 && AGVModel.TaskInfo.rightnum >= 1)
                        {
                            bool plc1035 = false;
                            bool plc1034 = false;
                            plc1035 = DevidStatus02(taskActionDetailInfo, 2, 3, true);
                            plc1034 = DevidStatus02(taskActionDetailInfo, 6, 7, true);
                            if (plc1035 && plc1034)
                            {
                                b = true;
                            }
                        }
                        else if (AGVModel.TaskInfo.leftnum >= 1 && AGVModel.TaskInfo.rightnum < 1)
                        {
                            b = DevidStatus02(taskActionDetailInfo, 2, 3, true);
                        }
                        else if (AGVModel.TaskInfo.leftnum < 1 && AGVModel.TaskInfo.rightnum >= 1)
                        {
                            b = DevidStatus02(taskActionDetailInfo, 6, 7, true);
                        }
                        else
                        {
                            b = true;
                        }
                        Task.Delay(PineMath.MaxTime).Wait();
                        break;
                    case AGVActionEnum.AGV_PutReset://【中复立库输送线】 放货PLC信号复位    78  
                        bool f0 = false;
                        bool f4 = false;
                        bool f2 = false;
                        bool f6 = false;
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            DevidStatus01(taskActionDetailInfo, 0, ReadOrWriteType.WriteOrRead, false);
                            DevidStatus01(taskActionDetailInfo, 4, ReadOrWriteType.WriteOrRead, false);
                            DevidStatus01(taskActionDetailInfo, 2, ReadOrWriteType.WriteOrRead, false);
                            DevidStatus01(taskActionDetailInfo, 6, ReadOrWriteType.WriteOrRead, false);
                            Task.Delay(PineMath.MaxTime).Wait();
                            f0 = DevidStatus01(taskActionDetailInfo, 0, ReadOrWriteType.Read, false);
                            f4 = DevidStatus01(taskActionDetailInfo, 4, ReadOrWriteType.Read, false);
                            f2 = DevidStatus01(taskActionDetailInfo, 2, ReadOrWriteType.Read, false);
                            f6 = DevidStatus01(taskActionDetailInfo, 6, ReadOrWriteType.Read, false);
                            if (f0 && f4 && f2 && f6)
                            {
                                b = true;
                                break;
                            }
                            Task.Delay(PineMath.MaxTime).Wait();
                        }

                        //DevidStatus01(taskActionDetailInfo, 0, ReadOrWriteType.Write, false);
                        //DevidStatus01(taskActionDetailInfo, 4, ReadOrWriteType.Write, false);
                        //DevidStatus01(taskActionDetailInfo, 2, ReadOrWriteType.Write, false);
                        //DevidStatus01(taskActionDetailInfo, 6, ReadOrWriteType.Write, false);
                        //b = true;
                        break;
                    #endregion

                    #region  WMS
                    case AGVActionEnum.btnChange:  // 59  按下换向
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            b = AGVModel.agvsuperclass.personOk();
                            if (b) break;
                            AGVModel.openAudio(false);//20251010
                            Task.Delay(PineMath.TwoTime).Wait();
                        }
                        break;
                    case AGVActionEnum.buttonOk://按钮确认di0,生成返空任务  60
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            bool b00 = AGVModel.agvsuperclass.personOk();
                            if (b00)
                            {
                                var taskinfo = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.devidget == AGVModel.TaskInfo.devidput);
                                if (taskinfo == null)
                                {
                                    b = WMSInterface_KTcall(taskActionDetailInfo, InterfaceEnum.WMS_Kt_Back, AGVModel.TaskInfo);
                                    if (b)
                                    {
                                        AGVModel.logclass.Push($" 【按钮按下, 即将触发返空任务】");
                                        break;
                                    }
                                    Task.Delay(PineMath.MaxTime).Wait();
                                }
                            }
                            else
                            {
                                AGVModel.logclass.Push($"等待【按钮按下,生成返空任务】");
                            }
                            Task.Delay(PineMath.MidTime).Wait();
                        }
                        break;
                    case AGVActionEnum.WMS_Put_Apply: //【中复WMS】申请-进入放货-等待允许   61            
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            b = WMSInterface(taskActionDetailInfo, InterfaceEnum.ApplyEnter, AgvApplyEnum.ApplyWMSPut);
                            if (b) break;
                            Task.Delay(PineMath.MaxTime).Wait();
                        }
                        break;
                    case AGVActionEnum.WMS_Get_Apply: //【中复WMS】申请-进入取货-等待允许   63             
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            b = WMSInterface(taskActionDetailInfo, InterfaceEnum.ApplyEnter, AgvApplyEnum.ApplyWMSGet);
                            if (b) break;
                            Task.Delay(PineMath.MaxTime).Wait();
                        }
                        break;
                    case AGVActionEnum.WMS_Put_ApplyFinish: //【中复WMS】放货完成  62  
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            b = WMSInterface(taskActionDetailInfo, InterfaceEnum.TaskComplete, TaskCompleteEnum.WMSPutComplete);
                            if (b) break;
                            Task.Delay(PineMath.MaxTime).Wait();
                        }
                        break;
                    case AGVActionEnum.WMS_Get_ApplyFinish: //【中复WMS】取货完成 64            
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            b = WMSInterface(taskActionDetailInfo, InterfaceEnum.TaskComplete, TaskCompleteEnum.WMSGetComplete);
                            if (b) break;
                            Task.Delay(PineMath.MaxTime).Wait();
                        }
                        break;
                    #endregion

                    #region 车体充电推块+车门
                    case AGVActionEnum.BrushReachOut://充电伸出
                        b = AGVModel.agvsuperclass.W_four123(1);
                        break;
                    case AGVActionEnum.BrushReachIn://充电缩回
                        b = AGVModel.agvsuperclass.W_four123(2);
                        break;
                    case AGVActionEnum.LeftDoorOpen://左门开
                        b = AGVModel.agvsuperclass.W_four124(1);
                        break;
                    case AGVActionEnum.LeftDoorOpenOK://左门开到位
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            b = AGVModel.AGVStateServer.ReadWrite115_bit1 == 1;
                            if (b)
                            {
                                AGVModel.agvsuperclass.W_four124(0);
                                break;
                            }
                            Task.Delay(PineMath.MaxTime).Wait();
                        }
                        break;
                    case AGVActionEnum.LeftDoorClose://左门关
                        b = AGVModel.agvsuperclass.W_four124(4);
                        break;
                    case AGVActionEnum.LeftDoorCloseOK://左门关到位
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            b = AGVModel.AGVStateServer.ReadWrite115_bit2 == 1;
                            if (b)
                            {
                                AGVModel.agvsuperclass.W_four124(0);
                                break;
                            }
                            Task.Delay(PineMath.MaxTime).Wait();
                        }
                        break;
                    case AGVActionEnum.RightDoorOpen://右门开
                        b = AGVModel.agvsuperclass.W_four124(2);
                        break;
                    case AGVActionEnum.RightDoorOpenOK://右门开到位
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            b = AGVModel.AGVStateServer.ReadWrite115_bit3 == 1;
                            if (b)
                            {
                                AGVModel.agvsuperclass.W_four124(0);
                                break;
                            }
                            Task.Delay(PineMath.MaxTime).Wait();
                        }
                        break;
                    case AGVActionEnum.RightDoorClose://右门关
                        b = AGVModel.agvsuperclass.W_four124(5);
                        break;
                    case AGVActionEnum.RightDoorCloseOK://右门关到位
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            b = AGVModel.AGVStateServer.ReadWrite115_bit4 == 1;
                            if (b)
                            {
                                AGVModel.agvsuperclass.W_four124(0);
                                break;
                            }
                            Task.Delay(PineMath.MaxTime).Wait();
                        }
                        break;
                    case AGVActionEnum.MiddleDoorOpen://开中门
                        b = AGVModel.agvsuperclass.W_four124(3);
                        break;
                    case AGVActionEnum.MiddleDoorOpenOK://开中门到位
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            b = AGVModel.AGVStateServer.ReadWrite115_bit5 == 1;
                            if (b)
                            {
                                AGVModel.agvsuperclass.W_four124(0);
                                break;
                            }
                            Task.Delay(PineMath.MaxTime).Wait();
                        }
                        break;
                    case AGVActionEnum.MiddleDoorClose://关中门
                        b = AGVModel.agvsuperclass.W_four124(6);
                        break;
                    case AGVActionEnum.MiddleDoorCloseOK://关中门到位
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            b = AGVModel.AGVStateServer.ReadWrite115_bit6 == 1;
                            if (b)
                            {
                                AGVModel.agvsuperclass.W_four124(0);
                                break;
                            }
                            Task.Delay(PineMath.MaxTime).Wait();
                        }
                        break;
                    case AGVActionEnum.door_7://【中复室外】7关所有门且升阻挡
                        b = AGVModel.agvsuperclass.W_four124(7);
                        break;
                    case AGVActionEnum.ResetDoor://【中复室外】复位门信号
                        b = AGVModel.agvsuperclass.W_four124(0);
                        break;
                    #endregion 

                    #region 右左一个一个取
                    case AGVActionEnum.all_109_all://写入agv准备进料/出料                       
                        b = AGVModel.agvsuperclass.W_zero109(true);
                        break;
                    case AGVActionEnum.W_four120://写入agv辊道要进数量
                        bool r = AGVModel.agvsuperclass.W_four120(AGVModel.TaskInfo.rightnum);
                        bool l = AGVModel.agvsuperclass.W_four119(AGVModel.TaskInfo.rightnum);
                        if (l && r)
                        {
                            b = true;
                        }
                        break;
                    case AGVActionEnum.Right_120://读取agv辊道可以进料1
                        bool r120 = false; bool l119 = false;
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            if (AGVModel.TaskInfo.rightnum >= 1 && AGVModel.TaskInfo.leftnum >= 1)
                            {
                                r120 = AGVModel.agvsuperclass.R_zero120() == true;
                                l119 = AGVModel.agvsuperclass.R_zero119() == true;
                                if (r120 && l119)
                                {
                                    b = true;
                                    break;
                                }
                            }
                            else if (AGVModel.TaskInfo.rightnum >= 1 && !(AGVModel.TaskInfo.leftnum >= 1))
                            {
                                b = AGVModel.agvsuperclass.R_zero120() == true;
                                if (b) break;
                            }
                            else if ((AGVModel.TaskInfo.leftnum >= 1 && !(AGVModel.TaskInfo.rightnum >= 1)))
                            {
                                b = AGVModel.agvsuperclass.R_zero119() == true;
                                if (b) break;
                            }
                            else
                            {
                                b = true; break;
                            }
                            Task.Delay(PineMath.MaxTime).Wait();
                        }
                        break;
                    case AGVActionEnum.Right_111://写入agv辊道对接设备可以出料1
                        bool r111 = false; bool l110 = false;
                        if (AGVModel.TaskInfo.rightnum >= 1 && AGVModel.TaskInfo.leftnum >= 1)
                        {
                            r111 = AGVModel.agvsuperclass.W_zero111(true);
                            l110 = AGVModel.agvsuperclass.W_zero110(true);
                            if (r111 && r111)
                            {
                                b = true;
                            }
                        }
                        else if (AGVModel.TaskInfo.rightnum >= 1 && !(AGVModel.TaskInfo.leftnum >= 1))
                        {
                            b = AGVModel.agvsuperclass.W_zero111(true);
                        }
                        else if ((AGVModel.TaskInfo.leftnum >= 1 && !(AGVModel.TaskInfo.rightnum >= 1)))
                        {
                            b = AGVModel.agvsuperclass.W_zero110(true);
                        }
                        else
                        {
                            b = true;
                        }
                        break;
                    case AGVActionEnum.Right_122://读取agv辊道单卷进料完成1
                        bool r122 = false; bool l121 = false;
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            if (AGVModel.TaskInfo.rightnum >= 1 && AGVModel.TaskInfo.leftnum >= 1)
                            {
                                r122 = AGVModel.agvsuperclass.R_zero122() == true;
                                l121 = AGVModel.agvsuperclass.R_zero121() == true;
                                if (r122 && r122)
                                {
                                    b = true;
                                    break;
                                }
                            }
                            else if (AGVModel.TaskInfo.rightnum >= 1 && !(AGVModel.TaskInfo.leftnum >= 1))
                            {
                                b = AGVModel.agvsuperclass.R_zero122() == true;
                                if (b) break;
                            }
                            else if ((AGVModel.TaskInfo.leftnum >= 1 && !(AGVModel.TaskInfo.rightnum >= 1)))
                            {
                                b = AGVModel.agvsuperclass.R_zero121() == true;
                                if (b) break;
                            }
                            else
                            {
                                b = true; break;
                            }
                            Task.Delay(PineMath.MaxTime).Wait();
                        }
                        break;
                    case AGVActionEnum.Right_111_reset1://【复位】对接设备可以出料1
                        if (AGVModel.agvsuperclass.W_zero111(false) && AGVModel.agvsuperclass.W_zero110(false))
                        {
                            b = true;
                        }
                        break;

                    case AGVActionEnum.Right_111_2://写入agv辊道对接设备可以出料2
                        bool r111_2 = false; bool l110_2 = false;
                        if (AGVModel.TaskInfo.rightnum >= 2 && AGVModel.TaskInfo.leftnum >= 2)
                        {
                            r111_2 = AGVModel.agvsuperclass.W_zero111(true);
                            l110_2 = AGVModel.agvsuperclass.W_zero110(true);
                            if (r111_2 && l110_2)
                            {
                                b = true;
                            }
                        }
                        else if (AGVModel.TaskInfo.rightnum >= 2 && !(AGVModel.TaskInfo.leftnum >= 2))
                        {
                            b = AGVModel.agvsuperclass.W_zero111(true);
                        }
                        else if ((AGVModel.TaskInfo.leftnum >= 2 && !(AGVModel.TaskInfo.rightnum >= 2)))
                        {
                            b = AGVModel.agvsuperclass.W_zero110(true);
                        }
                        else
                        {
                            b = true;
                        }
                        break;
                    case AGVActionEnum.Right_120_2://读取agv辊道可以进料2
                        bool r120_2 = false; bool l119_2 = false;
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            if (AGVModel.TaskInfo.rightnum >= 2 && AGVModel.TaskInfo.leftnum >= 2)
                            {
                                r120_2 = AGVModel.agvsuperclass.R_zero120() == true;
                                l119_2 = AGVModel.agvsuperclass.R_zero119() == true;
                                if (r120_2 && l119_2)
                                {
                                    b = true;
                                    break;
                                }
                            }
                            else if (AGVModel.TaskInfo.rightnum >= 2 && !(AGVModel.TaskInfo.leftnum >= 2))
                            {
                                b = AGVModel.agvsuperclass.R_zero120() == true;
                                if (b) break;
                            }
                            else if ((AGVModel.TaskInfo.leftnum >= 2 && !(AGVModel.TaskInfo.rightnum >= 2)))
                            {
                                b = AGVModel.agvsuperclass.R_zero119() == true;
                                if (b) break;
                            }
                            else
                            {
                                b = true; break;
                            }
                            Task.Delay(PineMath.MaxTime).Wait();
                        }
                        break;
                    case AGVActionEnum.Right_122_2://读取agv辊道单卷进料完成2 _2
                        bool r122_2 = false; bool l121_2 = false;
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            if (AGVModel.TaskInfo.rightnum >= 2 && AGVModel.TaskInfo.leftnum >= 2)
                            {
                                r122_2 = AGVModel.agvsuperclass.R_zero122() == true;
                                l121_2 = AGVModel.agvsuperclass.R_zero121() == true;
                                if (r122_2 && l121_2)
                                {
                                    b = true;
                                    break;
                                }
                            }
                            else if (AGVModel.TaskInfo.rightnum >= 2 && !(AGVModel.TaskInfo.leftnum >= 2))
                            {
                                b = AGVModel.agvsuperclass.R_zero122() == true;
                                if (b) break;
                            }
                            else if ((AGVModel.TaskInfo.leftnum >= 2 && !(AGVModel.TaskInfo.rightnum >= 2)))
                            {
                                b = AGVModel.agvsuperclass.R_zero121() == true;
                                if (b) break;
                            }
                            else
                            {
                                b = true; break;
                            }
                            Task.Delay(PineMath.MaxTime).Wait();
                        }
                        break;
                    case AGVActionEnum.Right_111_reset2://【复位】对接设备可以出料2
                        if (AGVModel.agvsuperclass.W_zero111(false) && AGVModel.agvsuperclass.W_zero110(false))
                        {
                            b = true;
                        }
                        break;

                    case AGVActionEnum.Right_111_3://写入agv辊道对接设备可以出料3
                        bool r111_3 = false; bool l110_3 = false;
                        if (AGVModel.TaskInfo.rightnum >= 3 && AGVModel.TaskInfo.leftnum >= 3)
                        {
                            r111_3 = AGVModel.agvsuperclass.W_zero111(true);
                            l110_3 = AGVModel.agvsuperclass.W_zero110(true);
                            if (r111_3 && l110_3)
                            {
                                b = true;
                            }
                        }
                        else if (AGVModel.TaskInfo.rightnum >= 3 && !(AGVModel.TaskInfo.leftnum >= 3))
                        {
                            b = AGVModel.agvsuperclass.W_zero111(true);
                        }
                        else if ((AGVModel.TaskInfo.leftnum >= 3 && !(AGVModel.TaskInfo.rightnum >= 3)))
                        {
                            b = AGVModel.agvsuperclass.W_zero110(true);
                        }
                        else
                        {
                            b = true;
                        }
                        break;
                    case AGVActionEnum.Right_120_3://读取agv辊道可以进料3
                        bool r120_3 = false; bool l119_3 = false;
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            if (AGVModel.TaskInfo.rightnum >= 3 && AGVModel.TaskInfo.leftnum >= 3)
                            {
                                r120_3 = AGVModel.agvsuperclass.R_zero120() == true;
                                l119_3 = AGVModel.agvsuperclass.R_zero119() == true;
                                if (r120_3 && l119_3)
                                {
                                    b = true;
                                    break;
                                }
                            }
                            else if (AGVModel.TaskInfo.rightnum >= 3 && !(AGVModel.TaskInfo.leftnum >= 3))
                            {
                                b = AGVModel.agvsuperclass.R_zero120() == true;
                                if (b) break;
                            }
                            else if ((AGVModel.TaskInfo.leftnum >= 3 && !(AGVModel.TaskInfo.rightnum >= 3)))
                            {
                                b = AGVModel.agvsuperclass.R_zero119() == true;
                                if (b) break;
                            }
                            else
                            {
                                b = true; break;
                            }
                            Task.Delay(PineMath.MaxTime).Wait();
                        }
                        break;
                    case AGVActionEnum.Right_122_3://读取agv辊道单卷进料完成3
                        bool r122_3 = false; bool l121_3 = false;
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            if (AGVModel.TaskInfo.rightnum >= 3 && AGVModel.TaskInfo.leftnum >= 3)
                            {
                                r122_3 = AGVModel.agvsuperclass.R_zero122() == true;
                                l121_3 = AGVModel.agvsuperclass.R_zero121() == true;
                                if (r122_3 && l121_3)
                                {
                                    b = true;
                                    break;
                                }
                            }
                            else if (AGVModel.TaskInfo.rightnum >= 3 && !(AGVModel.TaskInfo.leftnum >= 3))
                            {
                                b = AGVModel.agvsuperclass.R_zero122() == true;
                                if (b) break;
                            }
                            else if ((AGVModel.TaskInfo.leftnum >= 3 && !(AGVModel.TaskInfo.rightnum >= 3)))
                            {
                                b = AGVModel.agvsuperclass.R_zero121() == true;
                                if (b) break;
                            }
                            else
                            {
                                b = true; break;
                            }
                            Task.Delay(PineMath.MaxTime).Wait();
                        }
                        break;
                    case AGVActionEnum.Right_111_reset3://【复位】对接设备可以出料3
                        bool res111 = AGVModel.agvsuperclass.W_zero111(false);
                        bool res110 = AGVModel.agvsuperclass.W_zero110(false);
                        if (res111 && res110)
                        {
                            b = true;
                        }
                        break;
                    case AGVActionEnum.Right_113://写入agv，对接设备【所有】出料完成   
                        if (AGVModel.TaskInfo.rightnum > 0 && AGVModel.TaskInfo.leftnum > 0)
                        {
                            bool r113 = AGVModel.agvsuperclass.W_zero113(true);
                            bool l113 = AGVModel.agvsuperclass.W_zero112(true);
                            if (r113 && l113)
                            {
                                b = true;
                            }
                        }
                        else if (AGVModel.TaskInfo.rightnum > 0 && !(AGVModel.TaskInfo.leftnum > 0))
                        {
                            b = AGVModel.agvsuperclass.W_zero113(true) == true;
                        }
                        else if ((AGVModel.TaskInfo.leftnum > 0 && !(AGVModel.TaskInfo.rightnum > 0)))
                        {
                            b = AGVModel.agvsuperclass.W_zero112(true) == true;
                        }
                        else
                        {
                            b = true;
                        }
                        break;
                    case AGVActionEnum.Right_113Zero://【复位】写入agv，对接设备所有出料完成
                        if (AGVModel.TaskInfo.rightnum >= 0 && AGVModel.TaskInfo.leftnum > 0)
                        {
                            bool r113Re = AGVModel.agvsuperclass.W_zero113(false);
                            bool l113Re = AGVModel.agvsuperclass.W_zero112(false);
                            if (r113Re && l113Re)
                            {
                                b = true;
                            }
                        }
                        else if (AGVModel.TaskInfo.rightnum > 0 && !(AGVModel.TaskInfo.leftnum > 0))
                        {
                            b = AGVModel.agvsuperclass.W_zero113(false);
                        }
                        else if ((AGVModel.TaskInfo.leftnum > 0 && !(AGVModel.TaskInfo.rightnum > 0)))
                        {
                            b = AGVModel.agvsuperclass.W_zero112(false);
                        }
                        else
                        {
                            b = true;
                        }
                        break;
                    case AGVActionEnum.all_109_false://【复位】写入agv准备进料/出料
                        b = AGVModel.agvsuperclass.W_zero109(false);
                        break;
                    case AGVActionEnum.W_four120Zero://【【复位】辊道要进数量写0
                        bool r0 = AGVModel.agvsuperclass.W_four120(0);
                        bool l0 = AGVModel.agvsuperclass.W_four119(0);
                        if (l0 && r0)
                        {
                            b = true;
                        }
                        break;

                    #endregion

                    #region 左右一起放
                    case AGVActionEnum.Read_123124_1://读取agv可以出料1
                        bool r124_1 = false; bool l123_1 = false;
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            if (AGVModel.TaskInfo.rightnum >= 1 && AGVModel.TaskInfo.leftnum >= 1)
                            {
                                r124_1 = AGVModel.agvsuperclass.R_zero124() == true;
                                l123_1 = AGVModel.agvsuperclass.R_zero123() == true;
                                if (r124_1 && l123_1)
                                {
                                    b = true;
                                    break;
                                }
                            }
                            else if (AGVModel.TaskInfo.rightnum >= 1 && !(AGVModel.TaskInfo.leftnum >= 1))
                            {
                                b = AGVModel.agvsuperclass.R_zero124() == true;
                                if (b) break;
                            }
                            else if ((AGVModel.TaskInfo.leftnum >= 1 && !(AGVModel.TaskInfo.rightnum >= 1)))
                            {
                                b = AGVModel.agvsuperclass.R_zero123() == true;
                                if (b) break;
                            }
                            else
                            {
                                b = true; break;
                            }
                            Task.Delay(PineMath.MaxTime).Wait();
                        }
                        break;

                    case AGVActionEnum.Write_114115_1://写入对接设备可以进料
                        bool r115_1 = false; bool l114_1 = false;
                        if (AGVModel.TaskInfo.rightnum >= 1 && AGVModel.TaskInfo.leftnum >= 1)
                        {
                            r115_1 = AGVModel.agvsuperclass.W_zero115(true);
                            l114_1 = AGVModel.agvsuperclass.W_zero114(true);
                            if (r115_1 && l114_1)
                            {
                                b = true;
                            }
                        }
                        else if (AGVModel.TaskInfo.rightnum >= 1 && !(AGVModel.TaskInfo.leftnum >= 1))
                        {
                            b = AGVModel.agvsuperclass.W_zero115(true);
                        }
                        else if ((AGVModel.TaskInfo.leftnum >= 1 && !(AGVModel.TaskInfo.rightnum >= 1)))
                        {
                            b = AGVModel.agvsuperclass.W_zero114(true);
                        }
                        else
                        {
                            b = true;
                        }
                        Task.Delay(PineMath.MaxTime).Wait();
                        break;

                    case AGVActionEnum.Right_Write_114115_1://【复位】写入对接设备可以进料1
                        bool resr115_1 = false; bool resl114_1 = false;
                        if (AGVModel.TaskInfo.rightnum >= 1 && AGVModel.TaskInfo.leftnum >= 1)
                        {
                            resr115_1 = AGVModel.agvsuperclass.W_zero115(false);
                            resl114_1 = AGVModel.agvsuperclass.W_zero114(false);
                            if (resr115_1 && resl114_1)
                            {
                                b = true;
                            }
                        }
                        else if (AGVModel.TaskInfo.rightnum >= 1 && !(AGVModel.TaskInfo.leftnum >= 1))
                        {
                            b = AGVModel.agvsuperclass.W_zero115(false);
                        }
                        else if ((AGVModel.TaskInfo.leftnum >= 1 && !(AGVModel.TaskInfo.rightnum >= 1)))
                        {
                            b = AGVModel.agvsuperclass.W_zero114(false);
                        }
                        else
                        {
                            b = true;
                        }
                        Task.Delay(PineMath.MaxTime).Wait();
                        break;


                    case AGVActionEnum.Read_125126_all://读取agv，所有左右料卷出料完毕
                        bool r126 = false; bool l125 = false;
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            r126 = AGVModel.agvsuperclass.R_zero126() == true;
                            l125 = AGVModel.agvsuperclass.R_zero125() == true;
                            if (r126 && l125)
                            {
                                b = true;
                                break;
                            }
                            Task.Delay(PineMath.MaxTime).Wait();
                        }
                        break;
                    case AGVActionEnum.Write_116117_all://写入 对接设备,左右进料完成
                        bool r117 = AGVModel.agvsuperclass.W_zero117(true);
                        bool l116 = AGVModel.agvsuperclass.W_zero116(true);
                        if (r117 && l116)
                        {
                            b = true;
                        }
                        break;
                    case AGVActionEnum.Reset_Write_116117_all://【复位】写入 对接设备,左右进料完成
                        bool r117z = AGVModel.agvsuperclass.W_zero117(false);
                        bool l116z = AGVModel.agvsuperclass.W_zero116(false);
                        if (r117z && l116z)
                        {
                            b = true;
                        }
                        break;
                    #endregion

                    case AGVActionEnum.Read_MTSSX_gd://166-室外AGV取货，读取输送线出口光电为0，agv入口光电为0
                        bool ssxgd1035 = false; bool ssxgd1034 = false;
                        bool agvGDLeft = false; bool agvGDRight = false;
                        while (GlobalValues.isClosing && AGVModel.IsWalking)
                        {
                            ssxgd1035 = DevidStatus01(taskActionDetailInfo, 8, ReadOrWriteType.Read, 0);
                            ssxgd1034 = DevidStatus01(taskActionDetailInfo, 9, ReadOrWriteType.Read, 0);
                            agvGDLeft = AGVModel.AGVStateServer.ReadWrite115_bit13 == 0;
                            agvGDRight = AGVModel.AGVStateServer.ReadWrite115_bit9 == 0;
                            if (ssxgd1035 && ssxgd1034 && agvGDLeft && agvGDRight)
                            {
                                b = true;
                                break;
                            }
                            Task.Delay(PineMath.TwoTime).Wait();
                        }
                        break;
                    default:
                        break;
                }
            }
            catch (Exception ex)
            {
                b = false;
                AGVModel.logclass.Push($"报错信息【{ex.Message}】");
            }
            return b;
        }
        #endregion 动作执行总入口（LoadAction）



        #region 站点动作


        /// <summary>
        /// 单个读写
        /// </summary>
        /// <param name="taskActionDetailInfo">库位编号</param>
        /// <param name="index">读写索引</param>
        /// <param name="readorwritetype">读or写</param>
        /// <param name="value">读的值/写的值</param>
        /// <returns></returns>
        private bool DevidStatus01(TaskActionDetailInfo taskActionDetailInfo, int index, ReadOrWriteType readorwritetype, object value)
        {
            bool b = false;
            var agvLocationInfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == taskActionDetailInfo.devid);
            if (agvLocationInfo == null)
            {
                AGVModel.logclass.Push($"未找到设备编号：{taskActionDetailInfo.devid}相关信息！");
                return b;
            }
            if (string.IsNullOrEmpty(agvLocationInfo.points))
            {
                AGVModel.logclass.Push($"点位汇总没有配置");
                return b;
            }
            var ps = StringProcess.SplitInt(agvLocationInfo.points);
            if (ps.Count < agvLocationInfo.pointscount)
            {
                AGVModel.logclass.Push($"点位数量异常");
                return b;
            }
            bool? b1 = GlobalValues.ProcessPoint(ps[index], readorwritetype, value, out object result);
            b = b1 == true;
            return b;
        }

        /// <summary>
        /// while，一读写，二读，
        /// </summary>
        /// <param name="taskActionDetailInfo">库位编号</param>
        /// <param name="index1">读写-索引</param>
        /// <param name="index2">读-索引</param>
        /// <param name="value">读的值</param>
        /// <returns></returns>
        private bool DevidStatus02(TaskActionDetailInfo taskActionDetailInfo, int index1, int index2, object value)
        {
            bool b = false;
            var agvLocationInfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == taskActionDetailInfo.devid);
            if (agvLocationInfo == null)
            {
                AGVModel.logclass.Push($"未找到设备编号：{taskActionDetailInfo.devid}相关信息！");
                return b;
            }
            if (string.IsNullOrEmpty(agvLocationInfo.points)) return b;
            var ps = StringProcess.SplitInt(agvLocationInfo.points);
            if (ps.Count < agvLocationInfo.pointscount) return b;
            while (GlobalValues.isClosing && AGVModel.IsWalking)
            {
                bool? b1 = GlobalValues.ProcessPoint(ps[index1], ReadOrWriteType.WriteOrRead, value, out object result);
                if (b1 == true)
                {
                    b1 = GlobalValues.ProcessPoint(ps[index2], ReadOrWriteType.Read, value, out result);
                    b = b1 == true;
                    //if (!b)
                    //{
                    //    AGVModel.logclass.Push($"当前点位结果【{result}】，想要结果【{value}】");
                    //}
                }
                //else
                //{
                //    AGVModel.open_Audio("sq");//20251010
                //    AGVModel.logclass.Push($"写入点位id：{index1},读取点位id:{index2},想要结果：{value}！");
                //}
                if (b) break;
                Task.Delay(PineMath.MidTime).Wait();
            }
            return b;
        }



        /// <summary>
        /// WMS接口
        /// </summary>
        /// <param name="taskActionDetailInfo"></param>
        /// <param name="interfaceEnum"></param>
        /// <param name="taskCompleteEnum"></param>
        /// <returns></returns>
        private bool WMSInterface(TaskActionDetailInfo taskActionDetailInfo, InterfaceEnum interfaceEnum, object EnumObj)
        {
            bool b = false;
            try
            {
                // 1.获取对应接口地址
                var address = GlobalValues.GetData().FirstOrDefault<SysAddressInfo>(x => x.addresstype == (int)interfaceEnum && x.isenable);

                // 2.地址判断
                if (address == null || string.IsNullOrEmpty(address.address))
                {
                    AGVModel.logclass.Push($"接口地址不存在");
                    return b;
                }
                // 3.构建任务日志
                var taskLog = new ApplyEnterClass
                {
                    taskid = taskActionDetailInfo.taskid,
                    taskstate = (int)EnumObj,
                    reqtime = StringProcess.NowTime
                };
                // 4.上传任务日志
                string msg = null;
                string value = JsonConvert.SerializeObject(taskLog);
                b = GlobalValues.GetInterfaceUseClass().WritePost(address.address, value, ref msg);
                if (!b)
                {
                    AGVModel.logclass.Push($"接口报错：{msg}！");
                    return b;
                }
                // 5.反序列化并判断结果
                var resultclass = JsonConvert.DeserializeObject<ResultClass>(msg);
                if (resultclass.code)
                {
                    b = resultclass.code;
                }
                else
                {
                    b = false;
                    AGVModel.logclass.Push($"接口报错：{resultclass.msg}！");
                }
            }
            catch (Exception ex)
            {
                AGVModel.logclass.Push($"报错：{ex.Message}！");
            }
            return b;
        }


        /// <summary>
        /// WMS接口室外空托
        /// </summary>
        /// <param name="taskActionDetailInfo"></param>
        /// <param name="interfaceEnum"></param>
        /// <param name="taskCompleteEnum"></param>
        /// <returns></returns>
        private bool WMSInterface_KTcall(TaskActionDetailInfo taskActionDetailInfo, InterfaceEnum interfaceEnum, TaskInfo taskinfo)
        {
            bool b = false;
            try
            {
                // 1.获取对应接口地址
                var address = GlobalValues.GetData().FirstOrDefault<SysAddressInfo>(x => x.addresstype == (int)interfaceEnum && x.isenable);

                // 2.地址判断
                if (address == null || string.IsNullOrEmpty(address.address))
                {
                    AGVModel.logclass.Push($"接口地址不存在");
                    return b;
                }
                // 3.构建任务日志
                var taskLog = new
                {
                    taskSource = "agv",
                    startLocation = taskinfo.devidput,
                };
                // 4.上传任务日志
                string msg = null;
                string value = JsonConvert.SerializeObject(taskLog);
                b = GlobalValues.GetInterfaceUseClass().WritePost(address.address, value, ref msg);
                if (!b)
                {
                    AGVModel.logclass.Push($"接口报错：{msg}！");
                    return b;
                }
                // 5.反序列化并判断结果
                var resultclass = JsonConvert.DeserializeObject<Result_kt_Class>(msg);
                if (resultclass.msg == "success")
                {
                    TaskInfo taskInfoNew = new TaskInfo() { };
                    taskInfoNew.agvdevid = taskinfo.agvdevid;
                    taskInfoNew.leftnum = taskinfo.leftnum;
                    taskInfoNew.rightnum = taskinfo.rightnum;
                    taskInfoNew.tasktype = (int)TaskTypeEnum.out_kt;
                    taskInfoNew.actiontype = (int)ActionTypeEnum.Action9;
                    taskInfoNew.createtime = StringProcess.NowTime;
                    b = GlobalValues.GetData().Insert(taskInfoNew);
                }
                else
                {
                    b = false;
                    AGVModel.logclass.Push($"接口反馈：{resultclass.msg}！");
                }
            }
            catch (Exception ex)
            {
                AGVModel.logclass.Push($"报错：{ex.Message}！");
            }
            return b;
        }



        private bool SysStatus07(TaskInfo agvTaskNow)
        {
            //bool b = false;
            ////搜索后续任务
            //var taskTwo = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.devidget == agvTaskNow.devidput
            //                    && x.taskstate == (int)TaskStatusEnum.Waiting && x.agvdevid == 0 && x.tasktype == (int)TaskTypeEnum.task101);
            //if (taskTwo != null)
            //{
            //    taskTwo.agvdevid = AGVModel.TaskInfo.agvdevid;
            //    //b = GlobalValues.GetData().UpdateEntityField(taskTwo, "agvdevid");
            //    b = GlobalValues.GetData().Update<TaskInfo>(taskTwo);
            //    AGVModel.logclass.Push($"更新结果[{b}], 执行后续任务的agv编号为[{taskTwo.agvdevid}]");
            //}
            //return b;

            bool b = false;//搜索后续任务
            var taskTwo = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.devidget == agvTaskNow.devidput
                                && x.taskstate == (int)TaskStatusEnum.Waiting && x.agvdevid == agvTaskNow.agvdevid
                                && (x.tasktype == (int)TaskTypeEnum.task101 || x.tasktype == (int)TaskTypeEnum.out_kt
                                || x.tasktype == (int)TaskTypeEnum.task301));
            if (taskTwo != null)
            {
                AGVModel.logclass.Push($"已找到后续任务, 任务号为[{taskTwo.taskid}]");
                b = true;
                return b;
            }
            return b;
        }



        /// <summary>
        /// 系统内缓存架解绑
        /// </summary>
        /// <param name="taskActionDetailInfo"></param>
        /// <returns></returns>
        private bool SysStatus01(TaskActionDetailInfo taskActionDetailInfo)
        {
            bool b = false;
            try
            {
                var agvLocationInfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == taskActionDetailInfo.devid);
                if (agvLocationInfo == null)
                {
                    AGVModel.logclass.Push($"未找到设备编号：{taskActionDetailInfo.devid}相关信息！");
                    return b;
                }
                var tms = GlobalValues.GetData().Query<TaskMaterialInfo>(x => x.agvlocationinfoid == agvLocationInfo.id);
                foreach (var item in tms)
                {
                    item.agvlocationinfoid = 0;
                }
                b = GlobalValues.GetData().Update<TaskMaterialInfo>(tms);
            }
            catch (Exception ex)
            {
                AGVModel.logclass.Push($"报错：{ex.Message}！");
            }
            return b;
        }





        /// <summary>
        /// 101-系统内缓存架绑定
        /// </summary>
        /// <param name="taskActionDetailInfo"></param>
        /// <returns></returns>
        private bool SysStatus02(TaskActionDetailInfo taskActionDetailInfo)
        {
            bool b = false;
            try
            {
                var agvLocationInfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == taskActionDetailInfo.devid);
                if (agvLocationInfo == null)
                {
                    AGVModel.logclass.Push($"未找到设备编号：{taskActionDetailInfo.devid}相关信息！");
                    return b;
                }


                var tms = GlobalValues.GetData().Query<TaskMaterialInfo>(x => x.code == AGVModel.TaskInfo.code);
                foreach (var item in tms)   //只变库位
                {
                    item.agvlocationinfoid = agvLocationInfo.id;
                }
                b = GlobalValues.GetData().Update<TaskMaterialInfo>(tms);
            }
            catch (Exception ex)
            {
                AGVModel.logclass.Push($"报错：{ex.Message}！");
            }
            return b;
        }

        /// <summary>
        /// 系统内删除物料信息
        /// </summary>
        /// <param name="taskActionDetailInfo"></param>
        /// <returns></returns>
        private bool SysStatus03(TaskActionDetailInfo taskActionDetailInfo)
        {
            bool b = false;
            try
            {
                var agvLocationInfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == taskActionDetailInfo.devid);
                if (agvLocationInfo == null)
                {
                    AGVModel.logclass.Push($"未找到设备编号：{taskActionDetailInfo.devid}相关信息！");
                    return b;
                }
                var tms = GlobalValues.GetData().Query<TaskMaterialInfo>(x => x.agvlocationinfoid == agvLocationInfo.id);
                b = GlobalValues.GetData().Delete<TaskMaterialInfo>(tms);
            }
            catch (Exception ex)
            {
                AGVModel.logclass.Push($"报错：{ex.Message}！");
            }
            return b;
        }

        /// <summary>
        /// 系统内缓存架有物料信息
        /// </summary>
        /// <param name="taskActionDetailInfo"></param>
        /// <returns></returns>
        private bool SysStatus08(TaskActionDetailInfo taskActionDetailInfo)
        {
            bool b = false;
            try
            {
                var agvLocationInfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == taskActionDetailInfo.devid);
                if (agvLocationInfo == null)
                {
                    AGVModel.logclass.Push($"未找到设备编号：{taskActionDetailInfo.devid}相关信息！");
                    return b;
                }
                var tm = GlobalValues.GetData().FirstOrDefault<TaskMaterialInfo>(x => x.agvlocationinfoid == agvLocationInfo.id);
                b = tm != null;
            }
            catch (Exception ex)
            {
                AGVModel.logclass.Push($"报错：{ex.Message}！");
            }
            return b;
        }

   

        #endregion 站点动作

    }

    public class StationPackage
    {
        /// <summary>
        /// 序号
        /// </summary>
        public int index { get; set; }

        /// <summary>
        /// 是否占有
        /// </summary>
        public bool isOccupy { get; set; }

        /// <summary>
        /// 是否已经下发
        /// </summary>
        public bool isIssue { get; set; }

        /// <summary>
        /// 是否释放
        /// </summary>
        public bool isRelease { get; set; }

        /// <summary>
        /// 是否完成
        /// </summary>
        public bool isComplete { get; set; }

        /// <summary>
        /// 站点号
        /// </summary>
        public int station { get; set; }

        /// <summary>
        /// 动作集合
        /// </summary>
        public List<TaskActionDetailInfo> taskActionDetails { get; set; } = new List<TaskActionDetailInfo>();
    }
}