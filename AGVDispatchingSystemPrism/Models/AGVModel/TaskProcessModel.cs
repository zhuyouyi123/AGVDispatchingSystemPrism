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
    /// <summary>
    /// 任务生命周期管理核心类（分部类，本文件负责任务分配与任务状态机流转）。
    /// 由 GlobalValues.GetTaskProcessModel() 全局单例持有：
    ///   1) 后台线程 RefreshHost 周期性刷新 PLC 心跳点位；
    ///   2) 后台线程 TaskProcess（见 TaskProcessModelOne.cs）周期性解析任务动作、生成 AGV 动作明细、上传任务日志；
    ///   3) 对外提供 TaskAllocation（按业务规则为无车主任务挑选最合适的 AGV）、CreatTask（生成休息/充电任务）、
    ///      UpdateTaskState（把任务切换到指定状态并落库）。
    /// 任务数据保存在 EF6 的 TaskInfo 表，完成后归档到 TaskHisInfo；动作明细保存在 TaskActionDetailInfo。
    /// </summary>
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

        /// <summary>
        /// 抢避让/抢路权刷新线程（当前代码中未启动，预留给需要周期性仲裁的场景）
        /// </summary>
        private Task refreshIsRob { get; set; }

        #endregion

        #region 构造函数
        /// <summary>
        /// 构造函数：创建日志对象，并启动两个长驻后台线程。
        /// RefreshHost 负责刷 PLC 心跳，TaskProcess 负责任务解析与动作生成。
        /// </summary>
        public TaskProcessModel()
        {
            LogClass = new LogClass("任务记录日志");
            refreshTask = Task.Factory.StartNew(RefreshHost, TaskCreationOptions.LongRunning);
            taskProcess = Task.Factory.StartNew(TaskProcess, TaskCreationOptions.LongRunning);
        }
        #endregion

        #region 任务分配

        /// <summary>
        /// 任务分配：为"已下发但尚未绑定 AGV"的任务挑选一台最合适的空闲 AGV 并回写 agvdevid。
        /// 只处理普通搬运任务；Charge（充电）/Rest（休息）不允许在此分配，
        /// task101（机台满托→缓存架）、out_kt（室外空托入库）、task301（不合格空托入库）由各自逻辑指定车辆，故排除。
        /// 核心思路：遍历所有 AGV，逐层过滤（状态/连通/电量/是否已有任务/车型/区域），
        /// 对满足条件的候选车计算「当前站点→取料站点」的最短路长度，取最短者作为最终分配对象。
        /// 整个分配过程加锁串行执行，避免多线程重复分配同一任务。
        /// </summary>
        public void TaskAllocation()
        {
            lock ("TaskAllocation")
            {
                // 待分配任务：agvdevid==0（未绑定车）且 isissued（动作明细已生成、可执行），排除特殊任务类型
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
                        //【特殊规则：立库室外满托任务 out_mt】取料站点对应的点位 8、9 同时有效（即立库口已有满托货物）时，
                        //继承同设备上"负责放料"的那台 AGV 的编号，保证同一托盘由同一台车连续处理，避免交接冲突。
                        if (task.tasktype == (int)TaskTypeEnum.out_mt)//立库室外满托任务
                        {
                            var locaKt = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.station1 == task.stationget);
                            if (locaKt != null)
                            {
                                var ps = StringProcess.SplitInt(locaKt.points);
                                // 点位配置不足则跳过，防止越界读取
                                if (ps.Count < locaKt.pointscount) continue;
                                bool b8 = GlobalValues.ProcessPoint(ps[8], ReadOrWriteType.Read, true, out object result);
                                bool b9 = GlobalValues.ProcessPoint(ps[9], ReadOrWriteType.Read, true, out object result5);

                                if (b8 && b9)
                                {
                                    // 找到正在给该设备放料（devidput==该设备）的车，直接复用其 AGV 编号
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
                        // 取任务类型定义，其中 agvtype 决定该任务允许的车型（AllAGV 表示任意车型）
                        var tasktypeinfo = GlobalValues.GetData().FirstOrDefault<TaskTypeInfo>(x => x.tasktype == task.tasktype);
                        if (tasktypeinfo == null) continue;
                        // 当前最优候选车的取料路径长度
                        double meter = 0;
                        // 当前最优候选车编号，0 表示还没有候选
                        int agvdevid = 0;
                        foreach (AGVModel agvmodel in AGVModel.AGVModels)
                        {
                            ///20260804
                            // 顶升型（LiftAGV）车若 DI_5/DI_6 任一有效（如货叉/顶升机构异常或满载），不参与分配
                            if ((agvmodel.AGVStateServer.BReadOnly_DI_6 == true || agvmodel.AGVStateServer.BReadOnly_DI_5 == true)
                                && agvmodel.agvinfo.agvtype == (int)AGVTypeEnum.LiftAGV) continue;
                            //是否没有启用
                            // 未启动、未在行走（离线/急停）的车不能接任务
                            if (!agvmodel.IsWalking || !agvmodel.IsStartUP) continue;
                            //存在任务信息
                            // 已经有正在执行的搬运任务的车辆不能再分配（充电/休息任务除外，允许被抢占）
                            if (agvmodel.TaskInfo != null && agvmodel.TaskInfo.tasktype != (int)TaskTypeEnum.Charge && agvmodel.TaskInfo.tasktype != (int)TaskTypeEnum.Rest) continue;

                            //网络断开
                            if (!agvmodel.AGVStateServer.Connected) continue;
                            //低电量
                            // 电量读取失败(0)或低于低电量阈值、正在低电充电的车不分配任务
                            ushort electricity = agvmodel.AGVStateServer.BatteryPower;
                            if (electricity == 0) continue;
                            if (electricity <= GlobalValues.GetSetting().Lowbatteryvalve) continue;
                            if (agvmodel.LowBatteryCharging) continue;

                            //20260512  要大于充满电阀门
                            // 若该车正停在充电站上，则电量必须高于"充满电阀门"才允许被派去干活，避免刚上充电桩就被拽走
                            var deviceModel_agv = DeviceModel.DeviceModels.FirstOrDefault(x => x.DeviceType == DeviceTypeEnum.AGVCharger && x.Station == agvmodel.AGVStateServer.AGVCurrentStation);
                            if ((deviceModel_agv != null && electricity < GlobalValues.GetSetting().Haverestvalve)) continue;

                            //20240404
                            // 二次校验：数据库中该车是否存在未完成的搬运任务
                            var taskinfo = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.agvdevid == agvmodel.agvinfo.devid && x.isissued
                            && x.tasktype != (int)TaskTypeEnum.Charge && x.tasktype != (int)TaskTypeEnum.Rest);
                            if (taskinfo != null) continue;
                            //AGV类型一致
                            // 车型匹配：任务定义的车型与车辆车型相同，或任务允许 Any（AllAGV）
                            if (tasktypeinfo.agvtype == agvmodel.agvinfo.agvtype || tasktypeinfo.agvtype == (int)AGVTypeEnum.AllAGV)
                            {
                                //区域一致
                                // 区域匹配：任务区域等于车辆主区域，或车辆所在区域为 0（跨区车）且其可服务区域包含任务区域
                                if (task.areatype == agvmodel.agvinfo.areatype || (agvmodel.agvinfo.areatype == 0 && agvmodel.AreaTypes.Contains(task.areatype)))
                                {
                                    int station = agvmodel.AGVStateServer.AGVCurrentStation;
                                    // 位置未知的车无法计算距离
                                    if (station == 0) continue;
                                    // 计算车辆当前站点到任务取料站点的最短路（站点序列）
                                    var pathlists = GlobalValues.GetStationNetwork().CalcShortestRoute(station, task.stationget);
                                    int length = pathlists.Count - 1;
                                    double pathlength = 0;
                                    // 用相邻站点的曼哈顿距离（|Δx|+|Δy|）累加近似真实路径长度
                                    for (int i = 0; i < length; i++)
                                    {
                                        var station1 = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == pathlists[i]);
                                        var station2 = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == pathlists[i + 1]);
                                        double stationx = PineMath.GetDifference(station1.x, station2.x);
                                        double stationy = PineMath.GetDifference(station1.y, station2.y);
                                        pathlength = pathlength + stationx + stationy;
                                    }
                                    // 贪心取最短路径的车：第一台满足条件的车先占据，后续更近的车替换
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
                        // 找到候选车则回写任务，等待该车执行；找不到则本任务下一轮再尝试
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
        /// 创建休息站点和充电站点任务（也可用于生成单设备点对点任务）。
        /// 以设备编号 devid 为唯一键做去重：若同类型同设备任务已存在则直接返回，不重复生成。
        /// </summary>
        /// <param name="tasktype">任务类型（TaskTypeEnum，通常为 Charge 充电或 Rest 休息）</param>
        /// <param name="devid">设备编号（充电桩/休息点编号）</param>
        /// <param name="maptype">地图类型</param>
        /// <param name="areatype">区域类型</param>
        /// <param name="station">目标站点（取料/到达站点）</param>
        /// <param name="agvdevid">预绑定的 AGV 编号，0 表示待分配</param>
        public void CreatTask(int tasktype, string devid, int maptype, int areatype, int station, int agvdevid = 0)
        {
            try
            {
                var tasktypeinfo = GlobalValues.GetData().FirstOrDefault<TaskTypeInfo>(x => x.tasktype == tasktype);
                if (tasktypeinfo == null) return;
                // 去重：同类型、同设备编号的任务已存在则不再生成
                var task = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.tasktype == tasktype && x.devid == devid);
                if (task != null) return;
                string time = StringProcess.NowTime;
                TaskInfo task_EF = new TaskInfo()
                {
                    taskid = $"{devid}",
                    tasktype = tasktype,
                    // 充电/休息类任务统一使用 Action100 动作类型
                    actiontype = (int)ActionTypeEnum.Action100,//20251014
                    maptype = maptype,
                    areatype = areatype,
                    stationget = station,
                    devidget = devid,
                    // 初始为"等待"状态
                    taskstate = (int)TaskStateEnum.Waiting,
                    devid = $"{devid}",
                    agvdevid = agvdevid,
                    createtime = time,
                    // 尚未下发，需等动作明细生成后置 true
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
        /// 更新任务状态（任务状态机入口）。按传入状态分派到不同处理函数，并最终把任务落库/归档。
        /// 状态含义（TaskStateEnum）：Waiting=0 等待；Serving=执行中；PickServed=取料完成；Served=放料完成；Delete=99 放弃。
        /// 其中 Waiting 与 Serving 的处理逻辑相同（首次写入执行时间 implementtime）。
        /// </summary>
        /// <param name="AGVID">执行该任务的 AGV 编号，会回写到 taskInfo.agvdevid</param>
        /// <param name="taskInfo">待更新的任务实体</param>
        /// <param name="taskState">目标状态</param>
        /// <returns>落库成功返回 true；taskInfo 为空或对应状态处理失败返回 false</returns>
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
        /// 等待/执行中状态处理：仅记录首次执行时间（implementtime），之后直接更新任务实体。
        /// 首次进入执行态时写入开始时间，用于统计任务执行耗时。
        /// </summary>
        /// <param name="task">任务实体</param>
        /// <returns>更新数据库成功返回 true</returns>
        private bool PlacServingState(TaskInfo task)
        {
            bool b = false;
            //task.implementtime = StringProcess.NowTime;
            // 仅在首次进入执行态时记录开始时间，重复进入不覆盖
            if (string.IsNullOrEmpty(task.implementtime))
            {
                task.implementtime = StringProcess.NowTime3;
            }
            b = GlobalValues.GetData().Update<TaskInfo>(task);
            return b;
        }

        /// <summary>
        /// 取料完成状态处理：写入完成时间，登记/更新任务日志（TaskLogInfo）中的"取料完成"标志，
        /// 并按"跨段衔接规则"为绑定任务预先指定同一台 AGV，实现取料点→放料点的连续作业。
        /// </summary>
        /// <param name="task">任务实体</param>
        /// <returns>落库成功返回 true</returns>
        private bool PickServedState(TaskInfo task)
        {
            bool b = false;
            //task.completetime = StringProcess.NowTime;
            // 记录取料完成时间
            task.completetime = StringProcess.NowTime3;

            
            TaskLogInfo taskLogInfo = GlobalValues.GetData().FirstOrDefault<TaskLogInfo>(x => x.taskid == task.taskid);
            if (taskLogInfo == null)
            {
                #region 取料完成后，车间内部任务，指定agv衔接     20250725

                //【进出风淋室不指定agv：原材料送风淋/涂布上料口上满料后空车送风淋/风淋送出车间/涂布下料口下满料送风淋】
                // 规则：若当前任务配置了 bindtaskid（绑定了下一段任务），且不属于风淋室相关的 4/11/12/13/19 类型，
                // 则把当前任务的 AGV 直接指定给下一段任务，减少换车交接、保证物料连续运输。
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

                // 首次取料完成：新建任务日志并同时更新任务（UpdateAdd = 更新任务 + 插入日志）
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
                // 已有日志：仅补充取料完成标志与时间
                taskLogInfo.ispickcomplete = true;
                taskLogInfo.ispickcompletetime = task.completetime;
                b = GlobalValues.GetData().Updates<TaskInfo, TaskLogInfo>(task, taskLogInfo);
            }
            return b;
        }

        /// <summary>
        /// 放料完成状态处理（任务终结，归档到历史库）。
        /// 写入结束时间 finishtime，并：
        ///   1) 若该任务类型属于"占有型任务"（OccupyTaskTypes，如充电/休息占位），则复制一份"占位任务"继续留在 TaskInfo，
        ///      让车位保持被占用状态，同时把已完成任务归入 TaskHisInfo；
        ///   2) 否则把任务直接移到历史库 TaskHisInfo，并补全任务日志的"放料完成"标志。
        /// </summary>
        /// <param name="task">任务实体</param>
        /// <returns>落库成功返回 true</returns>
        private bool ServedState(TaskInfo task)
        {
            bool b = false;
            //task.finishtime = StringProcess.NowTime;
            // 记录放料完成（任务结束）时间
            task.finishtime = StringProcess.NowTime3;


            //把任务复制拷贝到历史任务库中
            TaskHisInfo taskhisinfo = task.GetHisTaskInfo();
            // 占有型任务（充电/休息等）完成后仍需保留占位任务，避免车位被其他车抢走
            if (GlobalValues.GetSetting().OccupyTaskTypes.Contains($"{task.tasktype}"))
            {
                TaskInfo OccupyTask = task.Clone();
                var devid1 = GlobalValues.GetData().FirstOrDefault<AgvRestInfo>(x => x.devid == task.devid && x.isenable);//20260616 &&x.isenable
                var devid2 = GlobalValues.GetData().FirstOrDefault<AgvChargeInfo>(x => x.devid == task.devid && x.isenable);//20260616 &&x.isenable
                if (devid1 != null)
                {
                    // 休息点：占位任务继续绑定原 AGV
                    OccupyTask = task.Clone();
                    OccupyTask.agvdevid = devid1.agvdevid;
                }
                if (devid2 != null)
                {
                    // 充电桩：占位任务继承充电桩的地图/区域信息
                    OccupyTask = task.Clone();
                    OccupyTask.maptype = devid2.maptype;
                    OccupyTask.areatype = devid2.areatype;
                }
                // 占位任务重新回到等待态
                OccupyTask.taskstate = (int)TaskStateEnum.Waiting;
                b = GlobalValues.GetData().DeleteAdd<TaskInfo, TaskHisInfo>(task, OccupyTask, taskhisinfo);
            }
            else
            {
                // 普通任务：直接完成归档（删除 TaskInfo 中的任务，写入历史库 TaskHisInfo）
                #region 放料完成后， 下发给其他区域的agv
                ////【衔接另一台agv：原材料送风淋 / 涂布上料口，上满料后空车送风淋 / 风淋室送拆包 / 涂布下料口，下满料送风淋】
                // 说明：以下为"放料完成后把下一段任务下发给其他区域另一台 AGV"的历史实现，目前被注释保留（当前由 PickServedState 统一衔接）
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
                    // 无日志：新建日志并同时完成"删除任务 + 写日志 + 归档历史"三步；日志同时标记取料/放料均已完成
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
                    // 已有日志：补记放料完成标志与时间，同时完成归档
                    taskLogInfo.isputcomplete = true;
                    taskLogInfo.isputcompletetime = task.finishtime;
                    b = GlobalValues.GetData().DeleteUpdateAdd<TaskInfo, TaskLogInfo, TaskHisInfo>(task, taskLogInfo, taskhisinfo);
                }
            }
            return b;
        }

        /// <summary>
        /// 任务放弃/取消状态处理：记录结束时间，并根据任务是否为"占有型任务"决定如何归档。
        ///   - 占有型任务（充电/休息占位）若对应充电桩/休息点仍存在，则克隆一个占位任务继续占用车位；
        ///   - 普通任务则直接删除当前任务、写取消日志并归档历史任务。
        /// </summary>
        /// <param name="task">任务实体</param>
        /// <returns>落库成功返回 true</returns>
        public bool DeleteState(TaskInfo task)
        {
            bool b = false;
            //task.finishtime = StringProcess.NowTime;
            // 记录任务取消时间
            task.finishtime = StringProcess.NowTime3;

            //把任务复制拷贝到历史任务库中
            TaskHisInfo taskhisinfo = task.GetHisTaskInfo();
            if (GlobalValues.GetSetting().OccupyTaskTypes.Contains($"{task.tasktype}"))
            {
                var devid1 = GlobalValues.GetData().FirstOrDefault<AgvRestInfo>(x => x.devid == task.devid );//20260616 &&x.isenable
                var devid2 = GlobalValues.GetData().FirstOrDefault<AgvChargeInfo>(x => x.devid == task.devid );//20260616 &&x.isenable
                if (devid1 == null && devid2 == null)
                {
                    // 既不指向休息点也不指向充电桩：当作普通任务直接归档
                    b = GlobalValues.GetData().DeleteAdd<TaskInfo, TaskHisInfo>(task, taskhisinfo);
                }
                else
                {
                    // 仍有占位点：保留一份占位任务继续占用车位（回到等待态）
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
                // 普通任务：标记为放弃(Delete=99)，写取消日志并归档历史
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
                    // 已有日志：补记取消标志
                    taskLogInfo.isdelete = true;
                    taskLogInfo.isdeletetime = task.finishtime;
                    b = GlobalValues.GetData().DeleteUpdateAdd<TaskInfo, TaskLogInfo, TaskHisInfo>(task, taskLogInfo, taskhisinfo);
                }
            }
            return b;
        }

        /// <summary>
        /// 重新开始状态处理：把任务已完成的动作明细全部重置为未完成，任务状态改回等待(Waiting)，以便重新执行。
        /// 先把任务快照写入历史库（记录本次重跑），再复位动作明细；任一步失败则返回 false。
        /// </summary>
        /// <param name="task">任务实体</param>
        /// <returns>动作明细复位且任务更新成功返回 true</returns>
        private bool RestartState(TaskInfo task)
        {
            bool b = false;
            task.finishtime = StringProcess.NowTime;
            //把任务复制拷贝到历史任务库中
            TaskHisInfo taskhisinfo = task.GetHisTaskInfo();
            // 取该任务中已完成（iscomplete==true）的动作明细，全部反置为未完成，实现"从第一步重跑"
            var taskActionDetailInfos = GlobalValues.GetData().Query<TaskActionDetailInfo>(x => x.taskid == task.taskid && x.iscomplete == true);
            foreach (var taskActionDetailInfo in taskActionDetailInfos)
            {
                taskActionDetailInfo.iscomplete = false;
            }
            b = GlobalValues.GetData().Update<TaskActionDetailInfo>(taskActionDetailInfos);
            if (b)
            {
                // 任务回到等待态，重新进入调度
                task.taskstate = (int)TaskStateEnum.Waiting;
                b = GlobalValues.GetData().UpdateAdd(task, taskhisinfo);
            }
            return b;
        }

        #endregion

    }
}