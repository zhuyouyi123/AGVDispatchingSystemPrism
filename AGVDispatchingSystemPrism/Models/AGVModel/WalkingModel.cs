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
    /// <summary>
    /// 一台 AGV 的"路径规划 + 站点执行器"，由 AGVModel 持有（AGVModel.WalkingModel）。
    /// 职责：
    ///  - 把任务的若干动作站点的 TaskActionDetailInfo，用站点网络（StationNetwork，Dijkstra 最短路）
    ///    串成一条完整路径，并按站点拆成 StationPackage 装入 walkingRoutePackage；
    ///  - 在行驶过程中维护 Path_Total（完整路径）/Path_Passed（已走）/Path_Left（剩余）三份站点序列，
    ///    同时驱动界面 PathViewModel 的路线显示；
    ///  - 提供站点占用/释放（Enqueue/Dequeue，供排队模型使用）与避让路径插入（ADDPath）；
    ///  - 站点到站后执行动作：LoadAction 是动作总入口（车体升降/辊筒、缓存架检测、系统内部状态、
    ///    WMS 交互、输送线 PLC 握手、开关门、充电推杆等），底层通过 AGVSuperClass / AGVStateServer /
    ///    GlobalValues.ProcessPoint 与车体、PLC、WMS 交互。
    /// </summary>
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
        /// 当前规划出的完整站点序列（只放站点号，按行驶顺序）。
        /// </summary>
        public List<int> Path_Total { get; set; } = new List<int>();

        /// <summary>
        /// 已经走过的站点序列（含起点），任务收尾时用于释放队列/统计。
        /// </summary>
        public List<int> Path_Passed { get; set; } = new List<int>();

        /// <summary>
        /// 还没走的站点序列（含当前待下发站点），WalkIssued 每取一站就从这里推进。
        /// </summary>
        public List<int> Path_Left { get; set; } = new List<int>();

        /// <summary>
        /// 预留的临时路径缓存（当前逻辑未使用，规划结果统一放在 Path_Total 里）。
        /// </summary>
        public List<int> WalkingRoute { get; set; } = new List<int>();

        /// <summary>
        /// 站点包集合，是"路径 + 该站要做的动作"的载体，顺序与行驶顺序一致：
        /// index 为序号（从 0 递增，供坐标动作按"下一站"取用）、station 为站点号、
        /// isIssue 已下发、isRelease 已释放队列、isComplete 该站动作已完成、taskActionDetails 该站要执行的动作。
        /// WalkIssued 就是围绕这个集合做下发、避让插入和动作执行。
        /// </summary>
        public List<StationPackage> walkingRoutePackage = new List<StationPackage>();

        #endregion 基础属性

        #region 构造函数

        /// <summary>
        /// 绑定所属的 AGVModel（每条路径规划都绑定到具体一台车，日志与状态都从这台车取）。
        /// </summary>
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
        /// 把"一段站间路径"并入规划结果：逐站生成 StationPackage 追加到 walkingRoutePackage，
        /// 并在站点号等于动作站点时把该动作挂到对应站点包上；同时把这段站点追加进 Path_Total / Path_Left，
        /// 最后刷新界面的完整路线显示。
        /// 注意：路径中同一站点出现多次（例如绕行往返）时会生成多个站点包，动作只会挂到站点号相同的那几个包上。
        /// </summary>
        /// <param name="path">一段站间路径（含起点与终点）</param>
        /// <param name="taskActionDetailInfo">该段终点要执行的任务动作</param>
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
        /// 占用一个站点包：只是把 isOccupy 置 true 并加锁（真正的队列分组申请是在 WalkIssued 里
        /// 通过 QueueModel.QueryPosition_Normal 完成的）。标记后 Dequeue 才知道这个站点需要被释放。
        /// </summary>
        /// <param name="stationPackage">已成功下发导航的站点包</param>
        public void Enqueue(StationPackage stationPackage)
        {
            lock (lockDequeue)
            {
                stationPackage.isOccupy = true;
            }
        }


        /// <summary>
        /// 车体站点变化时调用（由 AGVStateServer.AGVCurrentStation 的 setter 驱动，传入新到的站点号）。
        /// 作用是把"已经开过去的那些站点"释放掉：顺序遍历已占有且未释放的站点包，遇到 AGVPreviousStation 就停，
        /// 之前的全部标记 isRelease 并从 Path_Left 移到 Path_Passed；然后只把剩余的前
        /// StationNumberDifference+1 个站点交给 QueueModel.ReleaseStation 真正释放队列。
        /// 当前站点本身保持占用，避免刚进站就把位置让给别人。
        /// </summary>
        /// <param name="AGVPreviousStation">车体最新的当前站点号</param>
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
        /// 生成整个任务的完整行驶路径（按动作序号依次串联；同时把动作装进对应站点的站点包）。
        /// 起点是车体当前站点 aGVCurrentStation，之后每算完一段就把"当前点"推进到该动作站点，
        /// 逐段调用 StationNetwork.CalcShortestRoute（Dijkstra）求最短站间路径。
        /// 若某个动作站点就是上一段的终点，则不再规划（避免重复站点），直接把动作追加到最后一个站点包。
        /// 规划完成后统一重排每个站点包的 index（从 0 递增，坐标类站点动作靠它找"下一站"）。
        /// </summary>
        /// <param name="aGVCurrentStation">车体当前所在站点（路径起点）</param>
        /// <param name="taskActionDetailInfos">本任务所有未完成的动作明细，已按 index 排序</param>
        /// <returns>完整站点路径；任意一段无通路时返回 null（调用方据此报警停机）</returns>
        public List<int> TaskObjPath(int aGVCurrentStation, IEnumerable<TaskActionDetailInfo> taskActionDetailInfos)
        {
            try
            {
                // 先清空上一任务的路径数据，保证每次规划都是全新的站点包序列
                ReturnInitial();
                int currentstation = aGVCurrentStation;
                // 起点站先记为"已走过"，避免后续释放逻辑把它当成待走站点
                Path_Passed.Add(currentstation);
                List<int> paths = new List<int>();
                foreach (var taskActionDetailInfo in taskActionDetailInfos)
                {
                    if (walkingRoutePackage.Count() != 0)
                    {
                        StationPackage stationPackage = walkingRoutePackage.Last();
                        // 连续多个动作在同一站点：共用同一个站点包，不产生多余的行驶段
                        if (stationPackage.station == taskActionDetailInfo.station)
                        {
                            stationPackage.taskActionDetails.Add(taskActionDetailInfo);
                            continue;
                        }
                    }

                    AGVModel.logclass.Push($"动作起点【{currentstation}】,目标站点【{taskActionDetailInfo.station}】!任务编号：【{AGVModel.TaskInfo.taskid}】");
                    var path = GlobalValues.GetStationNetwork().CalcShortestRoute(currentstation, taskActionDetailInfo.station);
                    // 除非起点就是终点（原地动作），否则算不出路径就整体失败，不能带病发车
                    if ((path == null || path.Count == 0) && aGVCurrentStation != taskActionDetailInfo.station)
                    {
                        AGVModel.logclass.Push($"动作起点【{currentstation}】到目标站点【{taskActionDetailInfo.station}】没有规划路径!任务编号：【{AGVModel.TaskInfo.taskid}】");
                        return null;
                    }
                    //path.RemoveAt(0);
                    InitPath(path, taskActionDetailInfo);
                    paths.AddRange(path);
                    // 下一段以本动作站点为起点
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
        /// 避让路径插入（原路退回方式）：把避让路径插到当前待下发站点之前，
        /// 先沿 path 开到避让点，再按相反顺序原路返回，之后继续执行原路径。
        /// 在避让点（path 的最后一点）额外挂两个系统动作：SysStatus05（释放本站队列）和
        /// SysStatus06（让车停顿一下），保证让路期间不再占着队列、也让后车有机会先过。
        /// </summary>
        /// <param name="pIndex">插入位置：walkingRoutePackage 的下标（即当前待下发站点包的位置）</param>
        /// <param name="pindex">插入位置：Path_Left 的下标（站点号序列中的位置）</param>
        /// <param name="path">去避让点的路径（最后一点是避让点）</param>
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
        /// 避让路径插入（走新路方式）：由 SolveConflict 给出"去避让点"的 path1 和"从避让点回到原路径"的 path2，
        /// 依次插入到当前待下发站点之前，车走完绕行后从 path2 汇入原路线，不原路返回。
        /// 与上一个重载相同，避让点也会挂 SysStatus05/SysStatus06 两个系统动作。
        /// </summary>
        /// <param name="pIndex">插入位置：walkingRoutePackage 的下标</param>
        /// <param name="pindex">插入位置：Path_Left 的下标</param>
        /// <param name="path1">去避让点的路径（最后一点是避让点）</param>
        /// <param name="path2">从避让点返回原路线的路径（首点与 path1 末点重复，会被去掉）</param>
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
        /// <summary>
        /// 执行一个任务动作（AGVActionEnum）的总入口，返回值 true 表示该动作已完成。
        /// 按动作类型分几大类：
        ///  - AGV 车体动作：叉车升降、有/无货检测、释放队列等，直接调 AGVSuperClass；
        ///  - 缓存架/IO 检测类（CacheStatus、DI4）：内部 while 循环反复检测，直到满足条件或线程被停止；
        ///  - 系统内部状态（SysStatus01~08）：缓存架绑定/解绑、删除物料、记录取料完成、等后续任务等，只改数据库；
        ///  - 输送线 PLC 握手（DevidStatus01/02）：先写申请位、再读允许/完成位，读写不通就一直重试；
        ///  - WMS 接口（btnChange/buttonOk/WMS_*）：调用上层 WMS 的申请/完成接口，失败则循环重试；
        ///  - 车门与充电推杆：开关到位判断依赖 AGVStateServer.ReadWrite115_bit* 这些 IO 位。
        /// 约定：action==0 的纯路径点不会进入本方法，调用方也不会因它"未完成"而报警。
        /// 注意：这些 while 循环都依赖 AGVModel.IsWalking，停机时必须能把它们打断。
        /// </summary>
        /// <param name="taskActionDetailInfo">任务动作明细（含动作类型、目标库位、高度、左右数量等参数）</param>
        /// <returns>true=动作完成；false=未完成或执行异常</returns>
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
        /// 单点位读写：按 TaskActionDetailInfo.devid 找到设备（AgvLocationInfo），
        /// 取其 points 点位表里第 index 个点位做一次读或写，返回操作是否成功。
        /// 用于简单的一步 IO（复位、读状态位等）；需要"写申请再读允许"的握手请用 DevidStatus02。
        /// </summary>
        /// <param name="taskActionDetailInfo">动作明细，devid 为设备（库位/输送线）编号</param>
        /// <param name="index">点位表中的索引</param>
        /// <param name="readorwritetype">读、写还是写后读</param>
        /// <param name="value">写入值（读操作时无意义）</param>
        /// <returns>true=操作成功</returns>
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
        /// 两点位握手（典型的"写入申请位 -> 读回允许/完成位"）。
        /// 循环执行：先对 index1 做"写后读"，成功后再读 index2，两点都满足才返回 true；
        /// 任一不满足就等 MidTime 后重试。while 条件保证停机（IsWalking=false）时能退出。
        /// 输送线/PLC 交互基本都走这里，例如申请取货（写请求位、读允许位）。
        /// </summary>
        /// <param name="taskActionDetailInfo">动作明细，devid 为输送线设备编号</param>
        /// <param name="index1">写入的点位索引</param>
        /// <param name="index2">读取反馈的点位索引</param>
        /// <param name="value">期望的握手值</param>
        /// <returns>true=握手完成；false=未完成或线程被停止</returns>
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
        /// 调用 WMS/上层系统接口（通用版）：按 interfaceEnum 取启用的接口地址，
        /// 用 taskid + taskstate（由 EnumObj 传入的枚举值）组包 POST 出去，再按返回的 code 判断是否成功。
        /// 供"申请进入取/放货区""上报取/放货完成"等动作使用；失败只记日志并返回 false，由调用方重试。
        /// </summary>
        /// <param name="taskActionDetailInfo">动作明细，取其中的 taskid</param>
        /// <param name="interfaceEnum">接口类型（决定用哪个配置地址）</param>
        /// <param name="EnumObj">随请求上报的业务状态枚举值（ApplyEnum / TaskCompleteEnum 等）</param>
        /// <returns>true=接口返回成功</returns>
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
        /// 调用 WMS 的"空托返空"接口：把 taskSource=agv 和起点（当前任务的取货设备 devidput）发给上层，
        /// 上层返回 success 时在本地新建一条 out_kt（出库到机台）任务，并由后续任务分配派给车辆。
        /// 用于按钮确认后自动生成返空任务，衔接"取完货 -> 再跑一趟空托"的连续作业。
        /// </summary>
        /// <param name="taskActionDetailInfo">动作明细（当前实现未使用，仅保持接口一致）</param>
        /// <param name="interfaceEnum">接口类型（决定用哪个配置地址）</param>
        /// <param name="taskinfo">当前任务，提供起点库位与左右料卷数量</param>
        /// <returns>true=接口成功且新任务已写入</returns>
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



        /// <summary>
        /// 等待"后续任务已生成"：在当前任务的取货设备(devidput)上，找是否已存在状态为 Waiting、
        /// 指派给本车、且类型属于后续流转（task101 / out_kt / task301）的任务。
        /// 找到返回 true 表示可以继续往下做（例如可以放开货动作了），否则返回 false 由调用方等待重试。
        /// 用于"取完货先别走，等系统把下一段任务生成出来"的场景。
        /// </summary>
        /// <param name="agvTaskNow">当前任务</param>
        /// <returns>true=后续任务已就绪</returns>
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

    /// <summary>
    /// 一个站点包：路径上的一站 + 该站要执行的动作，是路径规划与站点下发的中间数据结构。
    /// WalkingModel.walkingRoutePackage 就是按行驶顺序排列的站点包集合，
    /// WalkIssued 依据 isIssue（是否已下发车体）、isRelease（队列是否已释放）、isComplete（动作是否已完成）
    /// 三个标志推进整条路径。
    /// </summary>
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