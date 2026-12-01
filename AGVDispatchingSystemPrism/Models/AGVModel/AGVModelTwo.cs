using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Properties;
using AGVDispatchingSystemPrism.Views;
using MaterialDesignColors;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Documents;
using System.Xml.Linq;

namespace AGVDispatchingSystemPrism.Models
{
    public partial class AGVModel
    {
        /// <summary>
        /// ApplyTask 的互斥锁名。找活逻辑会被界面线程、定时任务和状态机同时触发，
        /// 用固定字符串锁保证同一时刻只有一处能派任务给本车，避免重复接单。
        /// </summary>
        private string applock = "applock";
        /// <summary>
        /// 空闲找活（调度状态机的"空闲态"，由 ReturnInitial 把 ExecuteAction 切到这里）。
        /// 决策顺序（每个时钟周期走一次）：
        ///   1) 先 SearchTask 看有没有已下发(isissued)给本车的普通任务，有就直接切成 Walking；
        ///   2) 没有任务且电量为 0（读不到电量）则本周期不动作；
        ///   3) 已处于"低电量强制充电"状态：只有当电量充过 Haverestvalve 才解除标记，否则继续找充电桩；
        ///   4) 电量高于 Lowbatteryvalve（低电量阈值）：先让 TaskProcessModel.TaskAllocation 再分配一轮任务并重查，
        ///      仍无任务且空闲够久(IsRest)时，按"是否已在充电桩上"用不同阈值判断要不要去充电，
        ///      不满足充电条件就去找休息位；
        ///   5) 电量低于/等于 Lowbatteryvalve：强制充电，充不上（无可用桩）且空闲够久就去休息位。
        /// </summary>
        public void ApplyTask()
        {
            lock (applock)
            {
                try
                {
                    AGVViewModel.DispatchAlarm = false;
                    //搜索任务
                    SearchTask();
                    if (TaskInfo == null)
                    {
                        //是否低电量
                        // 电量为 0 通常是车体通讯刚建立还没读到数据，此时不能做低电量判断，否则会误触发强制充电
                        ushort electricity = AGVStateServer.BatteryPower;
                        if (electricity == 0) return;
                        //低电量充电
                        if (LowBatteryCharging)
                        {
                            //电量小于充满电量阀门就一直是true
                            // 已经在强制充电流程里：继续充到充满阈值以上才解除，期间只找充电桩，不接普通任务
                            LowBatteryCharging = electricity <= GlobalValues.GetSetting().Haverestvalve;
                            SearchChargerTask(DeviceTypeEnum.AGVCharger);
                        }
                        else
                        {
                            //电量大于低电量
                            if (electricity > GlobalValues.GetSetting().Lowbatteryvalve)
                            {
                                // 兜底再触发一次任务分配：可能有任务刚被生成但还没被下发到本车
                                GlobalValues.GetTaskProcessModel().TaskAllocation();
                                //搜索任务
                                SearchTask();
                                if (TaskInfo == null && IsRest)
                                {
                                    //搜索当前设备对象
                                    var deviceModel = DeviceModel.DeviceModels.FirstOrDefault(x => x.AgvDevid == agvinfo.devid && x.Station == AGVStateServer.AGVCurrentStation);
                                    //是否满足可充电任务
                                    // 已在充电桩上时用更低的 Leachablevalve，避免刚充一会儿又跑去别的桩；
                                    // 不在桩上则用 Rechargeablevalve 判断是否值得回充
                                    if (((deviceModel?.DeviceType != DeviceTypeEnum.AGVCharger) && electricity <= GlobalValues.GetSetting().Rechargeablevalve)
                                        || ((deviceModel?.DeviceType == DeviceTypeEnum.AGVCharger) && electricity <= GlobalValues.GetSetting().Leachablevalve))
                                    {
                                        bool b = SearchChargerTask(DeviceTypeEnum.AGVCharger);
                                        if (!b)
                                        {
                                            SearchRestTask(DeviceTypeEnum.AGVRest);
                                        }
                                    }
                                    else
                                    {
                                        SearchRestTask(DeviceTypeEnum.AGVRest);
                                    }
                                }
                            }
                            else
                            {
                                // 电量跌破低电量阈值：强制充电，并把结果记为 LowBatteryCharging 作为"强制模式"标志；
                                // 找不到桩且空闲够久时退而去休息位（休息位上也能充）
                                LowBatteryCharging = SearchChargerTask(DeviceTypeEnum.AGVCharger);
                                if (!LowBatteryCharging && IsRest)
                                {
                                    SearchRestTask(DeviceTypeEnum.AGVRest);
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    logclass.Push($"方法名：ApplyTask 报错：{ex.Message}");
                }
            }
        }


        /// <summary>
        /// 从"已下发(isissued)且已被指派给本车"的任务里挑一条可执行的并接手，接手后把状态机切到 Walking。
        /// 规则：
        ///  - 排除充电(Charge)和休息(Rest)任务，这两种由 SearchChargerTask / SearchRestTask 单独处理；
        ///  - 按主键 id 升序，先下发的先执行（早期按 priority 优先级的写法已被注释保留）；
        ///  - 任务类型必须存在对应的 TaskTypeInfo，且其允许车型 agvtype 与本车一致（或为 AllAGV 全车型通用）；
        ///  - 任务区域 areatype 必须与本车一致；本车 areatype=0（多区域车）时允许服务 AreaTypes 里的区域；
        ///  - 通过校验后用 UpdateTaskState 把任务置为 Serving，成功才真正占用（并发下可能被别的车抢走）。
        /// </summary>
        private void SearchTask()
        {
            // 这里只查本车的已下发任务，实际"派给谁"是在 TaskProcessModel.TaskAllocation 里完成的
            var tasks = GlobalValues.GetData().Query<TaskInfo>(x => x.isissued && x.agvdevid == agvinfo.devid
                     && x.tasktype != (int)TaskTypeEnum.Charge && x.tasktype != (int)TaskTypeEnum.Rest).OrderBy(x => x.id);
            // && x.tasktype != (int)TaskTypeEnum.task101 && x.tasktype != (int)TaskTypeEnum.task103

            //20260804,任务优先级
            //var tasks = GlobalValues.GetData().Query<TaskInfo>(x => x.isissued && x.agvdevid == agvinfo.devid
            //    && x.tasktype != (int)TaskTypeEnum.Charge && x.tasktype != (int)TaskTypeEnum.Rest).OrderByDescending(x => x.priority);

            foreach (var task in tasks)
            {
                var tasktypeinfo = GlobalValues.GetData().FirstOrDefault<TaskTypeInfo>(x => x.tasktype == task.tasktype);
                if (tasktypeinfo == null) continue;
                //var taskinfo2 = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.taskid == task.bindtaskid);
                //if (taskinfo2 != null) 
                //{
                //    taskinfo2.agvdevid = agvinfo.devid;
                //    GlobalValues.GetData().Update(taskinfo2);
                //}
                if ((tasktypeinfo.agvtype == agvinfo.agvtype || tasktypeinfo.agvtype == (int)AGVTypeEnum.AllAGV)
                      && (task.areatype == agvinfo.areatype || (agvinfo.areatype == 0 && AreaTypes.Contains(task.areatype)))) 
                {
                    // 置为 Serving 是"抢单"动作：谁先改成功谁执行，避免两台车同时接同一条任务
                    bool b = GlobalValues.GetTaskProcessModel().UpdateTaskState(agvinfo.devid, task, TaskStateEnum.Serving);
                    if (b)
                    {
                        TaskInfo = task;
                        // 状态机从"找活"切换到"行走执行"
                        ExecuteAction = Walking;
                        logclass.Push($"已经接受到任务！任务编号：{TaskInfo.taskid}");
                        break;
                    }
                }
            }
        }
        /// <summary> 
        /// 搜索并接手一条充电任务，成功返回 true（同时把状态机切到 Walking）。
        /// 两种情况：
        ///  1) 本车已经停在某个充电桩上（DeviceModel 中该站点已被本车占用）：不需要再跑，延时一下直接返回 true，
        ///     表示"已经在充电中"，由 ApplyTask 继续按电量阈值判断何时离开；
        ///  2) 否则在空闲的充电桩（AgvDevid==0 或本来就是本车的）里找匹配的充电任务：
        ///     地图类型和区域必须匹配、充电桩必须启用(AgvChargeInfo.isenable)，任务需已下发且指派给本车或尚未指派，
        ///     接手后把充电桩的占用者写成本车，防止被其他车抢。
        /// </summary>
        /// <param name="deviceTypeEnum">设备类型，此处固定传 AGVCharger（充电站）</param>
        /// <returns>true=已处于充电中或成功接手充电任务；false=没有可用充电桩/任务</returns>
        private bool SearchChargerTask(DeviceTypeEnum deviceTypeEnum)
        {
            bool b = false;
            // 先看本车是不是已经停在充电桩上：是的话无需移动，直接视为"已就位"
            DeviceModel deviceModel = DeviceModel.DeviceModels.FirstOrDefault(x => x.AgvDevid == agvinfo.devid &&
                                       x.Station == AGVStateServer.AGVCurrentStation && x.DeviceType == deviceTypeEnum);
            if (deviceModel != null)
            {
                // 已经在桩上，稍作延时让充电状态稳定后再让上层重新判断电量
                Task.Delay(PineMath.TwoTime).Wait();
                b = true;
                return b;
            }

            //if (AGVStateServer.BatteryPower > GlobalValues.GetSetting().Lowbatteryvalve)//该车电量大于低电量
            //{
            //    Task.Delay(PineMath.MaxMaxTime).Wait();
            //    var agvNow = GlobalValues.GetData().FirstOrDefault<AgvInfo>(x => x.devid == agvinfo.devid);
            //    var queryAgvList = AGVModel.AGVModels.Where(x => x.AGVStateServer.BatteryPower > 0 && x.agvinfo.maptype == agvNow.maptype
            //                && x.agvinfo.devid != agvNow.devid && x.AGVStateServer.BatteryPower <= GlobalValues.GetSetting().Lowbatteryvalve).ToList();// && x.TaskInfo == null
            //    foreach (var other_agvmodel in queryAgvList)
            //    {
            //        logclass.Push($"queryAgvList数量【{queryAgvList.Count()}】other_agvmodel【{other_agvmodel.agvinfo.devid}】");
            //        //其他占用充电桩的车，
            //        DeviceModel deviceModelCharge = DeviceModel.DeviceModels.FirstOrDefault(x => x.AgvDevid == other_agvmodel.agvinfo.devid && x.Station == other_agvmodel.AGVStateServer.AGVCurrentStation && x.DeviceType == deviceTypeEnum);
            //        //其他低电量车不在充电桩，那这台车就不充电
            //        if (deviceModelCharge == null) return b;
            //    }
            //}
            //if (AGVStateServer.BReadOnly_DI_3 == true) return b;

            // 候选充电桩：类型匹配、未被占用（或本来就是本车）、地图一致、区域一致（区域0表示通用）
            var lists = DeviceModel.DeviceModels.Where(x => x.DeviceType == deviceTypeEnum && (x.AgvDevid == 0 || x.AgvDevid == agvinfo.devid)
                        && (x.MapType == agvinfo.maptype) && (x.AreaType == agvinfo.areatype || x.AreaType == 0)).OrderByDescending(a => a.AgvDevid);

            // 候选任务：充电类、已下发、指派给本车或尚未指派；优先选已经指派给本车的（agvdevid 大的排前）
            var tasks = GlobalValues.GetData().Query<TaskInfo>(x => x.tasktype == (int)TaskTypeEnum.Charge && x.isissued && (x.agvdevid == agvinfo.devid || x.agvdevid == 0)).OrderByDescending(a => a.agvdevid);
            foreach (var task in tasks)
            {
                //20260616,充电任务如果被禁用，车就不能接这个任务
                // 充电桩在 AgvChargeInfo 里可能被现场手动禁用（检修），禁用的桩即使有任务也不能派车过去
                var chargeInfo = GlobalValues.GetData().FirstOrDefault<AgvChargeInfo>(x => x.devid == task.devid && x.isenable);
                if (chargeInfo == null) continue;

                var list = lists.FirstOrDefault(x => x.Devid == task.devid);
                if (list == null) continue;
                b = GlobalValues.GetTaskProcessModel().UpdateTaskState(agvinfo.devid, task, TaskStateEnum.Serving);
                if (b)
                {
                    TaskInfo = task;
                    ExecuteAction = Walking;
                    // 抢占充电桩：把占用者改成本车，其他车再选桩时就会被过滤掉
                    list.AgvDevid = agvinfo.devid;
                    logclass.Push($"已经接受到充电任务！任务编号：【{TaskInfo.taskid}】");
                    break;
                }
            }
            return b;
        }

        /// <summary>
        /// 搜索并接手一条休息任务（回休息位待命），成功返回 true 并把状态机切到 Walking。
        /// 与充电任务类似：已在休息位上则直接返回 true；否则挑选未被占用、地图/区域匹配的休息位，
        /// 校验 AgvRestInfo.isenable（休息位是否启用）后交接任务并占用该休息位。
        /// 休息过程中若电量跌破阈值，ApplyTask / WalkIssued 会优先切回充电。
        /// </summary>
        /// <param name="deviceTypeEnum">设备类型，此处固定传 AGVRest（休息站）</param>
        /// <returns>true=已处于休息中或成功接手休息任务；false=没有可用休息位</returns>
        private bool SearchRestTask(DeviceTypeEnum deviceTypeEnum)
        {
            bool b = false;
            // 已经停在休息位上：无需移动
            DeviceModel deviceModel = DeviceModel.DeviceModels.FirstOrDefault(x => x.AgvDevid == agvinfo.devid &&
                             x.Station == AGVStateServer.AGVCurrentStation && x.DeviceType == deviceTypeEnum);
            if (deviceModel != null)
            {
                Task.Delay(PineMath.TwoTime).Wait();
                b = true;
                return b;
            }
            //var lists = DeviceModel.DeviceModels.Where(x => x.DeviceType == deviceTypeEnum && x.Agvdevid == agvinfo.devid);

            var lists = DeviceModel.DeviceModels.Where(x => x.DeviceType == deviceTypeEnum && (x.AgvDevid == 0 || x.AgvDevid == agvinfo.devid)
               && (x.MapType == agvinfo.maptype) && (x.AreaType == agvinfo.areatype || x.AreaType == 0)).OrderByDescending(a => a.AgvDevid);


            foreach (var list in lists)
            {
                //20260616,休息任务如果被禁用，车就不能接这个任务
                // 休息位同样支持现场禁用（检修/堆放杂物），禁用后不再派车
                var chargeInfo = GlobalValues.GetData().FirstOrDefault<AgvRestInfo>(x => x.devid == list.Devid && x.isenable);
                if (chargeInfo == null) continue;

                // 休息任务必须已经生成并下发到本车（充电任务允许临时指派，休息任务不允许）
                var task = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.devid == list.Devid && x.isissued && x.agvdevid == agvinfo.devid);
                if (task == null) continue;
                b = GlobalValues.GetTaskProcessModel().UpdateTaskState(agvinfo.devid, task, TaskStateEnum.Serving);
                if (b)
                {
                    TaskInfo = task;
                    ExecuteAction = Walking;
                    list.AgvDevid = agvinfo.devid;
                    logclass.Push($"已经接受到休息任务！任务编号：【{TaskInfo.taskid}】");
                    break;
                }
            }
            return b;
        }

        /// <summary>
        /// 执行任务（调度状态机的"行走态"）：每个时钟周期被调用一次，负责把任务推进一小步。
        /// 流程：
        ///  1) 先释放本车在起点站点占用的队列；
        ///  2) 查该任务还没完成的动作明细（TaskActionDetailInfo，按 index 排序）；全部完成说明任务做完了，切到 FinishTask；
        ///  3) 用 WalkingModel.TaskObjPath 以当前位置为起点规划到各动作站点的最短路，并把动作按站点装进站点包；
        ///     规划失败（无通路）则报警并停时钟，等人工处理；
        ///  4) 释放不再需要的充电桩/休息位占用（FreedDeviceTypeClass）；
        ///  5) WalkIssued 逐站下发；WalkAchieve 判断是否到达终点并准备收尾。
        /// 注意：本方法自身不循环等待，靠时钟周期反复进入来推进，所以任何阻塞都会让整台车"卡住"。
        /// </summary>
        private void Walking()
        {            
            ReleaseAGVQueue();
            logclass.Push($"开始执行任务！任务号【{TaskInfo.taskid}】");
            //查找未执行完成动作的动作站点
            var stationActions = GlobalValues.GetData().Query<TaskActionDetailInfo>(x => x.taskid == TaskInfo.taskid && x.iscomplete == false).OrderBy(x => x.index);
            //动作站点都已经完成 意味着任务都已经完成
            if (stationActions == null || stationActions.Count() == 0)
            {
                ExecuteAction = FinishTask;
                logclass.Push($"当前AGV准备结束任务，站点为【{AGVStateServer.AGVCurrentStation}】任务编号：【{TaskInfo.taskid}】");
                return;
            }
            List<int> path = WalkingModel.TaskObjPath(AGVStateServer.AGVCurrentStation, stationActions);
            //没有找到路径报错  这里需要有报错信息显示
            // 规划不出路径（地图不通/站点配置错误）时不能盲目发车：停时钟并在地图上打告警，等人工介入
            if (path == null)
            {
                IsWalking = false;
                IsStartUP = false;
                AGVViewModel.DispatchAlarm = true;
                Task.Delay(PineMath.MaxTime).Wait();
                return;
            }
            AGVViewModel.DispatchAlarm = false;
            FreedDeviceTypeClass(path);
            // 逐站下发导航指令（内部是长循环，会一直跑到所有站点发完或被打断）
            WalkIssued();
            // 等待到达最后一个已下发站点，并把状态机切到收尾
            WalkAchieve();
        }
        /// <summary>
        /// 释放本车不再使用的设备占用（充电桩/休息位）。
        /// 只保留路径终点 path.Last() 对应的设备（如果终点就是充电桩/休息位，说明本次就是奔它去的），
        /// 其余被本车占用的设备一律把 AgvDevid 置 0 归还；同时把本车名下其他未执行的充电任务解绑，
        /// 避免车走了却一直占着桩、导致别的低电量车充不上电。
        /// </summary>
        /// <param name="path">本次规划出的完整站点路径</param>
        private void FreedDeviceTypeClass(List<int> path)
        {
            var temps = DeviceModel.DeviceModels.Where(x => x.AgvDevid == agvinfo.devid && x.Station != path.Last());
            if (temps != null)
            {
                foreach (var t in temps)
                {
                    t.AgvDevid = 0;
                    logclass.Push($"休息区或充电站设备编号:【{t.Devid}】的对象释放，任务编号：【{TaskInfo.taskid}】");
                }
            }
            // 除当前任务外，本车名下其他充电任务全部解绑（agvdevid=0 即退回任务池），由任务分配重新决定给谁
            var tasks = GlobalValues.GetData().Query<TaskInfo>(x => x.agvdevid == agvinfo.devid && (x.tasktype == (int)TaskTypeEnum.Charge) && x.id != TaskInfo.id);
            foreach (var task in tasks)
            {
                task.agvdevid = 0;
            }
            GlobalValues.GetData().Update<TaskInfo>(tasks);
        }

        /// <summary>
        /// 按规划好的 walkingRoutePackage 逐站下发导航指令（调度最核心的"走"的部分）。
        /// 循环条件是"还有未下发的站点"，每一轮依次做这些判断：
        ///  1) 中止判断：若当前执行的是充电/休息任务，而系统又给本车派了普通任务（或已不再需要充电），
        ///     直接返回让上层重新规划，不再往充电桩跑；
        ///  2) 温度保护：电池或控制器温度超过参数 BatteryTemp/ControllerTemp 时不下发新站点，等冷却后再发，
        ///     避免连续跑车导致过热保护停机；
        ///  3) 站点限流：已下发但未释放的站点数达到 StationNumberDifference 就暂停下发，
        ///     防止把整条路径一次全灌给车体（车体缓存有限，也不利于中途避让）；
        ///  4) 取第一个未下发站点，向队列申请其所在分组，只有排到第 1 位（pos==1）才能真正进站；
        ///     排不上则尝试 SolveConflict 找避让点，插入绕行路径并等车走到避让点；
        ///  5) 真正下发：WalkedStatus 调车体 SendPath，成功后占用站点(Enqueue)、标记 isIssue；
        ///  6) 到站后执行该站点的"任务动作"(TaskActionDetailInfo -> WalkingModel.LoadAction)，
        ///     以及站点自身配置的"站点动作"(AgvStationInfo.actions -> 开关电梯门/切地图等)。
        /// 车体动作失败会重试 3 次，仍失败则停时钟报警（不能带着错误动作继续跑）。
        /// </summary>
        private void WalkIssued()
        {
            float BatteryTemp = AGVStateServer.BatteryTemperature;
            float ControTemp = AGVStateServer.ControllerTemperature;
            int pos = 0;
            bool isAvoid = true;
            bool queueb = false;
            bool isIssued = true;//用于解决因为网络延迟导致下发导航失败-3066
            string taskid = null;
            IEnumerable<StationPackage> stationPackages;
            // 下发起点固定为车体当前站点；后续每成功下发一站就把 BackStationStation 前移
            BackStationStation = new StationPackage() { station = AGVStateServer.AGVCurrentStation };
            logclass.Push($"开始下发规划路径站点！任务编号【{TaskInfo.taskid}】");
            while (WalkingModel.walkingRoutePackage.Count(x => x.isIssue == false) > 0 && IsWalking)
            {
                #region 20260617   中止充电休息任务，接其他任务
                // 充电时电池已够用（LowBatteryCharging 被清掉）或正在休息，一旦有新任务就立刻放弃当前充电/休息行程
                if ((TaskInfo.tasktype == (int)TaskTypeEnum.Charge && !LowBatteryCharging) || TaskInfo.tasktype == (int)TaskTypeEnum.Rest)
                {
                    // 先跑一轮任务分配，确保"新任务"确实已经被指派到本车
                    GlobalValues.GetTaskProcessModel().TaskAllocation();
                    Task.Delay(PineMath.MaxTime).Wait();
                    var searchtask = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.isissued && x.agvdevid == agvinfo.devid && x.tasktype != (int)TaskTypeEnum.Charge && x.tasktype != (int)TaskTypeEnum.Rest);
                    if (searchtask != null)
                    {
                        //WalkAchieve_InAdvance();//20250620测试  
                        // 直接返回而不是切状态：上层 Walking 会在下个周期按新任务重新规划路径
                        return;
                    }
                }
                #endregion

                // 温度过高：只等待不推进，避免在高温下继续行驶/取放货
                if ((BatteryTemp > GlobalValues.GetSetting().BatteryTemp) || (ControTemp > GlobalValues.GetSetting().ControllerTemp))
                {
                    logclass.Push($"【AGV电池温度】-【{BatteryTemp}】;【AGV控制器温度】-【{ControTemp}】;待冷却后再下发站点；");
                    Task.Delay(PineMath.MaxMaxTime).Wait();
                    continue;
                }
                // 已下发且尚未释放的站点数量达到阈值就不再往下发，形成"滑动窗口"
                stationPackages = WalkingModel.walkingRoutePackage.Where(x => x.isIssue == true && x.isRelease == false);
                if (stationPackages == null || stationPackages.Count() >= GlobalValues.GetSetting().StationNumberDifference)
                {
                    Task.Delay(PineMath.MaxTime).Wait();
                    continue;
                }
                //获取第一个没有下发的站点
                CurrentStationPackage = WalkingModel.walkingRoutePackage.FirstOrDefault(x => x.isIssue == false);
                AgvStationInfo agvStationInfo = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == CurrentStationPackage.station);
                if (agvStationInfo == null)
                {
                    Task.Delay(PineMath.MaxTime).Wait();
                    continue;
                }
                // 申请站点所在队列分组；pos 即本车在该分组中的排位，1 表示下一个就轮到本车
                queueb = GlobalValues.GetQueueModel().QueryPosition_Normal(agvinfo.devid, agvStationInfo.grps, true, ref pos);
                if (pos != 1)
                {
                    logclass.Push($"队列中...");
                }
                #region 避让逻辑  20240717
                // 排不上第一位就不能进站，只能原地等或主动去避让点让路
                if (pos != 1)
                {
                    if (isAvoid)
                    {
                        //判断是否有冲突对象 查看组是否冲突，避让站点不能在这个组中和包含冲突AGV当前站点
                        if (GlobalValues.GetQueueModel().SolveConflict(agvinfo.devid, CurrentStationPackage.station, BackStationStation.station, out int nextstation, out List<int> path1, out List<int> path2))
                        {
                            logclass.Push($"当前AGV所在站点-{BackStationStation.station},下一个站点-{CurrentStationPackage.station},避让点-{nextstation}！");
                            //添加避让路线到行走集合中
                            if (path1.Count != 0)
                            {
                                // isAvoid 置 false 表示本轮已经避让过，避免同一轮里反复插入避让路径导致路径爆炸
                                isAvoid = false;
                                WalkingModel.ADDPath(WalkingModel.walkingRoutePackage.IndexOf(CurrentStationPackage), WalkingModel.Path_Left.IndexOf(CurrentStationPackage.station), path1, path2);
                                //如果可以提前避让就把这一块屏蔽掉
                                logclass.Push($"等待避让车子到达站点位置！");
                                agvStationInfo = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == BackStationStation.station);
                                List<int> stations = GetCoincidenceStation(BackStationStation.station);
                                // 已插入绕行路径，但必须等车真正走到避让点（同坐标站点且导航已完成）才能继续下发，
                                // 否则会出现"路径已改、车还在半路"的错位
                                while (GlobalValues.isClosing && IsWalking)
                                {
                                    if ((stations.Contains(AGVStateServer.AGVCurrentStation)) && (AGVStateServer.AGVNavigatingState == AGVNavigateStateEnum.Arrived))
                                    {
                                        break;
                                    }
                                    Task.Delay(PineMath.MaxTime).Wait();
                                    continue;
                                }
                                logclass.Push($"避让车子已到达站点位置-{AGVStateServer.AGVCurrentStation}，导航状态-{(int)AGVStateServer.AGVNavigatingState}！");
                            }
                        }
                    }
                    Task.Delay(PineMath.MaxTime).Wait();
                    continue;
                }
                #endregion

                //站点已经占有
                //logclass.Push($"准备下发站点【{CurrentStationPackage.station}-{BackStationStation.station}】任务编号【{TaskInfo.taskid}】");
                logclass.Push($"准备下发站点【{BackStationStation.station}-{CurrentStationPackage.station}】任务编号【{TaskInfo.taskid}】");

                // 真正的下发：currentstation=目标站，oldstation=起点站，taskid 用于车体侧日志/去重
                isIssued = WalkedStatus(CurrentStationPackage.station, BackStationStation.station, ref taskid);
                if (isIssued)
                {
                    taskid = null;
                    isAvoid = true;
                    WalkingModel.Enqueue(CurrentStationPackage);//20240702  新版添加
                    PathViewModel.Path_Queued(CurrentStationPackage.station);
                    //标记站点已经下发
                    CurrentStationPackage.isIssue = true;
                    BackStationStation = CurrentStationPackage;
                    // 该站点有任务动作要做：等到位后依次执行，全部完成才把站点标记为 isComplete
                    if (!CurrentStationPackage.isComplete && CurrentStationPackage.taskActionDetails.Count > 0)
                    {
                        List<int> stations = GetCoincidenceStation(BackStationStation.station);
                        var isplace = CurrentStationPackage.taskActionDetails.First().isplace;
                        // isplace=false 表示该动作不需要车"停到站点"就能做（例如系统内部状态处理），不必等到位
                        while (GlobalValues.isClosing && IsWalking)
                        {
                            if (!isplace || ((stations.Contains(AGVStateServer.AGVCurrentStation)) && (AGVStateServer.AGVNavigatingState == AGVNavigateStateEnum.Arrived)))
                            {
                                CurrentStationPackage.isComplete = true;
                                foreach (var taskActionDetail in CurrentStationPackage.taskActionDetails)
                                {
                                    if (taskActionDetail.iscomplete) continue;
                                    var val_Des = GlobalValues.AGVActionEnumList.FirstOrDefault(x => x.Val == (int)taskActionDetail.action);
                                    string actionname = val_Des == null ? $"{taskActionDetail.action}" : val_Des.Description;
                                    //logclass.Push($"执行方法【{actionname}】任务编号：【{TaskInfo.taskid}】高度信息：【{taskActionDetail.height}】前置高度：【{taskActionDetail.frontheight}】");
                                    logclass.Push($"执行方法【{actionname}】任务编号【{TaskInfo.taskid}】");

                                    // 动作最多重试 3 次（每次间隔 MidTime）；
                                    // action==0 是纯路径点，不会调用 LoadAction，也不因"未完成"而停机告警（见下方判断）
                                    for (int i = 0; i < 3; i++)
                                    {
                                        if (!GlobalValues.isClosing || !IsWalking) break;
                                        taskActionDetail.iscomplete = taskActionDetail.action == 0 ? false : WalkingModel.LoadAction(taskActionDetail);
                                        if (taskActionDetail.iscomplete) break;
                                        Task.Delay(PineMath.MidTime).Wait();
                                    }
                                    taskActionDetail.completetime = StringProcess.NowTime3;

                                    logclass.Push($"执行方法【{actionname}】结束，结果【{taskActionDetail.iscomplete}】任务编号【{TaskInfo.taskid}】");
                                    // 连续 3 次失败：说明车体异常，继续走会做出错误动作（例如没取到货就跑），必须停下来报警
                                    if (!taskActionDetail.iscomplete && taskActionDetail.action != 0)
                                    {
                                        IsWalking = false;
                                        IsStartUP = false;
                                        AGVViewModel.DispatchAlarm = true;
                                        break;
                                    }
                                    GlobalValues.GetData().Update<TaskActionDetailInfo>(taskActionDetail);
                                    Task.Delay(PineMath.MidTime).Wait();
                                }
                                break;
                            }
                            Task.Delay(PineMath.MidTime).Wait();
                        }
                    }
                    // 站点自身配置的"站点动作"（电梯开关门、切地图、释放队列、提前避让等），actions 是逗号分隔的枚举值
                    if (!string.IsNullOrEmpty(agvStationInfo.actions))
                    {
                        List<int> stations = GetCoincidenceStation(BackStationStation.station);
                        while (GlobalValues.isClosing && IsWalking)
                        {
                            if (!agvStationInfo.isplace || ((stations.Contains(AGVStateServer.AGVCurrentStation)) && (AGVStateServer.AGVNavigatingState == AGVNavigateStateEnum.Arrived)))
                            {
                                bool b = false;
                                string[] lists = StringProcess.Split(agvStationInfo.actions);
                                // 站点动作按配置顺序串行执行；与车体动作不同，这里没有重试次数上限，
                                // 只要返回 false 就原地反复重试，直到成功或线程被停止（IsWalking=false）
                                foreach (string s in lists)
                                {
                                    b = false;
                                    while (GlobalValues.isClosing && IsWalking)
                                    {
                                        if (int.TryParse(s, out int result))
                                        {
                                            switch ((StationActionEnum)result)
                                            {
                                                //提前避让
                                                case StationActionEnum.EarlyAvoidance:
                                                    //b = EarlyAvoidance(agvStationInfo);
                                                    if (CurrentStationPackage.station == AGVStateServer.AGVCurrentStation)
                                                    {
                                                        logclass.Push($"执行方法【1-提前避让】");
                                                        b = EarlyAvoidance(agvStationInfo);
                                                        Task.Delay(PineMath.TwoTime).Wait();
                                                    }
                                                    break;
                                                case StationActionEnum.ReleaseAGVQueue:
                                                    if (CurrentStationPackage.station == AGVStateServer.AGVCurrentStation)
                                                    {
                                                        b = ReleaseAGVQueue();
                                                        logclass.Push($"执行方法【2-释放队列】");
                                                        //Task.Delay(PineMath.MaxTime).Wait();//延时，吹风
                                                        Task.Delay(PineMath.MaxTime).Wait();//延时，吹风

                                                    }
                                                    break;
                                                case StationActionEnum.IsCloseCallFloor:
                                                    b = IsCloseCallFloor(agvStationInfo, CurrentStationPackage.index);
                                                    break;
                                                case StationActionEnum.WriteTargetFloor:
                                                    b = WriteTargetFloor(agvStationInfo, CurrentStationPackage.index);
                                                    break;
                                                case StationActionEnum.CloseDoor:
                                                    b = CloseDoor(agvStationInfo, CurrentStationPackage.index);
                                                    break;
                                                case StationActionEnum.OpenDoor:
                                                    b = OpenDoor(agvStationInfo, CurrentStationPackage.index);
                                                    break;
                                                case StationActionEnum.WriteNextFloor:
                                                    b = WriteNextFloor(CurrentStationPackage.index);
                                                    break;
                                                case StationActionEnum.SwitchMap:
                                                    b = SwitchMap(CurrentStationPackage.index);
                                                    break;
                                                case StationActionEnum.ReleaseCloseDoor:
                                                    b = ReleaseCloseDoor(agvStationInfo);
                                                    break;
                                                case StationActionEnum.ReleaseOpenDoor:
                                                    b = ReleaseOpenDoor(agvStationInfo);
                                                    break;
                                                case StationActionEnum.CloseCallFloor:
                                                    b = CloseCallFloor(agvStationInfo);
                                                    break;
                                                case StationActionEnum.OpenDoorOne:
                                                    b = OpenDoorOne(agvStationInfo);
                                                    break;
                                                case StationActionEnum.CloseDoorOne:
                                                    b = CloseDoorOne(agvStationInfo);
                                                    break;
                                                case StationActionEnum.ApplyDt:
                                                    b = ApplyDt(agvStationInfo, CurrentStationPackage.index);
                                                    break;
                                                case StationActionEnum.LeaveRest://15-离开充电区
                                                    //b = LeaveRest(agvStationInfo);
                                                    //Task.Delay(PineMath.MaxTime).Wait();//延时
                                                    if (CurrentStationPackage.station == AGVStateServer.AGVCurrentStation)
                                                    {
                                                        logclass.Push($"执行方法【15-离开充电区】");
                                                        b = LeaveRest(agvStationInfo);
                                                        Task.Delay(PineMath.MaxTime).Wait();//延时
                                                    }
                                                    break;
                                                case StationActionEnum.StationStop://16-站点停顿
                                                    if (CurrentStationPackage.station == AGVStateServer.AGVCurrentStation)
                                                    {
                                                        logclass.Push($"执行方法【16-站点停顿】");
                                                        b = true;
                                                        //Task.Delay(PineMath.MaxTime).Wait();
                                                    }
                                                    break;
                                                default:
                                                    break;
                                            }
                                        }
                                        if (b) break;
                                        Task.Delay(PineMath.MidTime).Wait();
                                    }
                                }
                                if (b) break;
                            }
                            Task.Delay(PineMath.MaxTime).Wait();
                        }
                    }
                }
            }
        }




        /// <summary>
        /// 播放音频（报错/提示/报警）
        /// </summary>
        /// <param name="audioName">音频名称</param>
        /// <param name="isLoop">是否循环</param>
        /// <returns>是否成功</returns>
        public bool OpenAudio_202605(string audioName, bool isLoop)
        {
            try
            {
                // 1. 空值判断
                if (string.IsNullOrWhiteSpace(audioName))
                {
                    logclass.Push($"播放音频失败：音频名称为空");
                    return false;
                }

                // 2. 异步/超时安全调用
                var result = Task.Run(() =>
                    AGVStateServer.AGVWebAPI.OpenAudio(audioName, isLoop)
                ).Wait(TimeSpan.FromMilliseconds(500)); // 500ms 超时

                // 3. 记录日志
                logclass.Push($"播放音频【{audioName}】，循环={isLoop}，结果={result}");

                return result;
            }
            catch (Exception ex)
            {
                // 4. 异常不上抛
                logclass.Push($"播放音频异常：{ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 用参数里配置的音频名让车体播放提示音（简版，不等待结果，出错也不影响调度）。
        /// </summary>
        /// <param name="isloop">true=循环播放（一般用于持续报警）</param>
        /// <returns>true=音频播放指令下发成功；false=接口异常</returns>
        public bool openAudio(bool isloop)
        {
            // 音频名称由参数配置下发，现场可改名而不用改代码
            var names = GlobalValues.GetSetting().AudioName;
            return AGVStateServer.AGVWebAPI.OpenAudio(names, isloop);
        }
 

        /// <summary>
        /// 停止车体当前的音频播放（下发空名称即"关掉声音"）。
        /// </summary>
        /// <returns>true=停止指令下发成功</returns>
        private bool open_Audio_cancel()
        { 
            return AGVStateServer.AGVWebAPI.OpenAudio("", false);
        }

        #region 站点方法
        /// <summary>
        /// 站点方法"提前避让"：仅在出库到机台(out_kt)的任务上生效，其他任务直接放行。
        /// 判断本车取货目标设备所在站点是否包含在站点配置 availablestring1 里；
        /// 若包含，则要求本车在该站点队列里已排到第 1 位（pos==1）才算通过，否则返回 false 让上层继续等待，
        /// 作用是在真正开过去之前先给同组车辆让路。
        /// </summary>
        /// <param name="agvStationInfo">当前站点配置</param>
        /// <returns>true=可以继续执行后续动作；false=需要继续等待排队</returns>
        private bool EarlyAvoidance(AgvStationInfo agvStationInfo)
        {
            bool b = false;
            try
            {
                //var nextpackage = WalkingModel.walkingRoutePackage.FirstOrDefault(x => x.isIssue == false);
                //var nextstation = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == nextpackage.station);
                //if (nextstation == null) return b;
                //if (nextstation.station == 148)
                //{
                //    b = true;
                //}

                // 条件化简后等价于"只有 out_kt（出库到机台）任务才做真实判断"，其他任务一律放行
                if (TaskInfo.tasktype == (int)TaskTypeEnum.Charge || TaskInfo.tasktype == (int)TaskTypeEnum.Rest || TaskInfo.tasktype != (int)TaskTypeEnum.out_kt)
                {
                    b = true;
                }
                else
                {
                    string devid = TaskInfo.devidput;
                    var list = GlobalValues.GetAgvLocationInfos().FirstOrDefault(x => x.devid == devid);
                    if (list == null)
                    {
                        logclass.Push($"站点方法：EarlyAvoidance-未找到编号-{devid}数据信息!");
                    }
                    else
                    {
                        var lists = StringProcess.Split(agvStationInfo.availablestring1);//查询站点
                        if (lists.Contains($"{list.station}"))//若查询站点包括动作站点
                        {
                            var stationinfo = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == list.station);
                            if (stationinfo == null)
                            {
                                logclass.Push($"站点方法：EarlyAvoidance-未找到站点-{list.station}数据信息!");
                            }
                            else
                            {
                                int pos = 0; 
                                GlobalValues.GetQueueModel().QueryPosition_Normal(agvinfo.devid, stationinfo.grps, true, ref pos);
                                b = pos == 1;
                            }
                        }
                        else
                        {
                            b = true;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：EarlyAvoidance-{ex.Message}!");
            }
            return b;
        }
        /// <summary>
        /// 判断"是否需要关闭楼层呼叫点位"：只有下一站确实是该电梯站点时才需要动作。
        /// 做法是用 index+1 取路线上的下一站，与电梯（AgvLocationInfo.availablestring1）所在站点比较；
        /// 不一致说明本车不会进这部电梯，直接返回 true 跳过。
        /// points 是设备点位编号数组（逗号分隔），这里读 ps[4]、ps[5] 两个信号位确认状态。
        /// </summary>
        /// <param name="agvStationInfo">当前站点配置（availablestring1 为绑定的电梯设备编号）</param>
        /// <param name="index">当前站点在 walkingRoutePackage 中的序号</param>
        /// <returns>true=无需处理或点位状态已满足；false=点位数据异常/读取失败</returns>
        private bool IsCloseCallFloor(AgvStationInfo agvStationInfo,int index)
        {
            bool b = false;
            try
            {
                logclass.Push($"执行方法【是否关闭点位信号】");

                //根据当前站点绑定的设备编号找到电梯数据
                var l = GlobalValues.GetAgvLocationInfos().FirstOrDefault(x => x.devid == agvStationInfo.availablestring1);
                if(l == null)
                {
                    logclass.Push($"未找到设备编号为：{agvStationInfo.availablestring1} 相关信息!");
                    return b;
                }
                index++;
                var item = WalkingModel.walkingRoutePackage.FirstOrDefault(x => x.index == index);
                if(item == null)
                {
                    logclass.Push($"路线规格异常未找到序号为：{index} 信息!");
                    return b;
                }
                if(item.station!=l.station)
                {
                    b=true;
                    return b;
                }
                if (string.IsNullOrEmpty(l.points))
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                var ps = StringProcess.SplitInt(l.points);
                if (ps.Count < l.pointscount)
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                bool? b1 = GlobalValues.ProcessPoint(ps[4], ReadOrWriteType.WriteOrRead, false, out object retvalue);
                bool? b2 = GlobalValues.ProcessPoint(ps[5], ReadOrWriteType.WriteOrRead, false, out retvalue);
                b = b1 == true && b2 == true;
            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：IsCloseCallFloor-{ex.Message}!");
            }
            return b;
        }

        /// <summary>
        /// 关闭点位信号
        /// </summary>
        /// <param name="agvStationInfo"></param>
        /// <returns></returns>
        private bool CloseCallFloor(AgvStationInfo agvStationInfo)
        {
            bool b = false;
            try
            {
                logclass.Push($"执行方法【关闭楼层点位】");

                //根据当前站点绑定的设备编号找到电梯数据
                var l = GlobalValues.GetAgvLocationInfos().FirstOrDefault(x => x.devid == agvStationInfo.availablestring1);
                if (l == null)
                {
                    logclass.Push($"未找到设备编号为：{agvStationInfo.availablestring1} 相关信息!");
                    return b;
                }
                if (string.IsNullOrEmpty(l.points))
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                var ps = StringProcess.SplitInt(l.points);
                if (ps.Count < l.pointscount)
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                bool? b1 = GlobalValues.ProcessPoint(ps[4], ReadOrWriteType.WriteOrRead, false, out object retvalue);
                bool? b2 = GlobalValues.ProcessPoint(ps[5], ReadOrWriteType.WriteOrRead, false, out retvalue);
                b = b1 == true && b2 == true;
            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：CallFloor-{ex.Message}!");
            }
            return b;
        }
        /// <summary>
        /// 写入目标楼层
        /// </summary>
        /// <param name="agvStationInfo"></param>
        /// <returns></returns>
        private bool WriteTargetFloor(AgvStationInfo agvStationInfo, int index)
        {
            bool b = false;
            try
            {
                logclass.Push($"执行方法【写入目标楼层】");
                //根据当前站点绑定的设备编号找到电梯数据
                var l = GlobalValues.GetAgvLocationInfos().FirstOrDefault(x => x.devid == agvStationInfo.availablestring1);
                if (l == null)
                {
                    logclass.Push($"未找到设备编号为：{agvStationInfo.availablestring1} 相关信息!");
                    return b;
                }
                index++;
                var item = WalkingModel.walkingRoutePackage.FirstOrDefault(x => x.index == index);
                if (item == null)
                {
                    logclass.Push($"路线规格异常未找到序号为：{index} 信息!");
                    return b;
                }
                if (item.station != l.station)
                {
                    b = true;
                    return b;
                }
                if (string.IsNullOrEmpty(l.points))
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                var ps = StringProcess.SplitInt(l.points);
                if (ps.Count < l.pointscount)
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                //写入目标楼层
                bool? b1 = GlobalValues.ProcessPoint(ps[agvStationInfo.availableint2], ReadOrWriteType.WriteOrRead, true, out object retvalue);
                if (b1 == true)
                {
                    b = true;
                    Task.Delay(PineMath.MaxMaxTime).Wait();
                }
            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：WriteTargetFloor-{ex.Message}!");
            }
            return b;
        }
        /// <summary>
        /// 关闭电梯门
        /// </summary>
        /// <param name="agvStationInfo"></param>
        /// <returns></returns>
        private bool  CloseDoor(AgvStationInfo agvStationInfo, int index)
        {
            bool b = false;
            try
            {
                logclass.Push($"执行方法【关闭电梯门】");
                //根据当前站点绑定的设备编号找到电梯数据
                var l = GlobalValues.GetAgvLocationInfos().FirstOrDefault(x => x.devid == agvStationInfo.availablestring1);
                if (l == null)
                {
                    logclass.Push($"未找到设备编号为：{agvStationInfo.availablestring1} 相关信息!");
                    return b;
                }
                index++;
                var item = WalkingModel.walkingRoutePackage.FirstOrDefault(x => x.index == index);
                if (item == null)
                {
                    logclass.Push($"路线规格异常未找到序号为：{index} 信息!");
                    return b;
                }
                if (item.station != l.station)
                {
                    b = true;
                    return b;
                }
                if (string.IsNullOrEmpty(l.points))
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                var ps = StringProcess.SplitInt(l.points);
                if (ps.Count < l.pointscount)
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                //关闭开门信号
                bool? b2 = GlobalValues.ProcessPoint(ps[0], ReadOrWriteType.WriteOrRead, false, out object retvalue);
                //打开关门信号
                bool? b1 = GlobalValues.ProcessPoint(ps[1], ReadOrWriteType.WriteOrRead, true, out retvalue);
                bool? b3 = GlobalValues.ProcessPoint(ps[3], ReadOrWriteType.Read, true, out retvalue);
                b = b2 == true && b1 == true && b3 == true;
            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：CloseDoor-{ex.Message}!");
            }
            return b;
        }

        /// <summary>
        /// 无条件关闭电梯门
        /// </summary>
        /// <param name="agvStationInfo"></param>
        /// <returns></returns>
        private bool CloseDoorOne(AgvStationInfo agvStationInfo)
        {
            bool b = false;
            try
            {
                logclass.Push($"执行方法【无条件关闭电梯门】");
                //根据当前站点绑定的设备编号找到电梯数据
                var l = GlobalValues.GetAgvLocationInfos().FirstOrDefault(x => x.devid == agvStationInfo.availablestring1);
                if (l == null)
                {
                    logclass.Push($"未找到设备编号为：{agvStationInfo.availablestring1} 相关信息!");
                    return b;
                }
                if (string.IsNullOrEmpty(l.points))
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                var ps = StringProcess.SplitInt(l.points);
                if (ps.Count < l.pointscount)
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                //关闭开门信号
                bool? b2 = GlobalValues.ProcessPoint(ps[0], ReadOrWriteType.WriteOrRead, false, out object retvalue);
                //打开关门信号
                bool? b1 = GlobalValues.ProcessPoint(ps[1], ReadOrWriteType.WriteOrRead, true, out retvalue);
                bool? b3 = GlobalValues.ProcessPoint(ps[3], ReadOrWriteType.Read, true, out retvalue);
                b = b2 == true && b1 == true && b3 == true;
            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：CloseDoorOne-{ex.Message}!");
            }
            return b;
        }
        /// <summary>
        /// 打开电梯门
        /// </summary>
        /// <param name="agvStationInfo"></param>
        /// <returns></returns>
        private bool OpenDoor(AgvStationInfo agvStationInfo, int index)
        {
            bool b = false;
            try
            {
                logclass.Push($"执行方法【打开电梯门】");
                //根据当前站点绑定的设备编号找到电梯数据
                var l = GlobalValues.GetAgvLocationInfos().FirstOrDefault(x => x.devid == agvStationInfo.availablestring1);
                if (l == null)
                {
                    logclass.Push($"未找到设备编号为：{agvStationInfo.availablestring1} 相关信息!");
                    return b;
                }
                index++;
                var item = WalkingModel.walkingRoutePackage.FirstOrDefault(x => x.index == index);
                if (item == null)
                {
                    logclass.Push($"路线规格异常未找到序号为：{index} 信息!");
                    return b;
                }
                if (item.station != l.station)
                {
                    b = true;
                    return b;
                }
                if (string.IsNullOrEmpty(l.points))
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                var ps = StringProcess.SplitInt(l.points);
                if (ps.Count < l.pointscount)
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                //关闭关门信号
                bool? b2 = GlobalValues.ProcessPoint(ps[1], ReadOrWriteType.WriteOrRead, false, out object retvalue);
                //打开开门信号
                bool? b1 = GlobalValues.ProcessPoint(ps[0], ReadOrWriteType.WriteOrRead, true, out retvalue);
                bool? b3 = GlobalValues.ProcessPoint(ps[2], ReadOrWriteType.Read, true, out retvalue);
                b = b2 == true && b1 == true && b3 == true;

            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：OpenDoor-{ex.Message}!");
            }
            return b;
        }
        /// <summary>
        /// 无条件打开电梯门
        /// </summary>
        /// <param name="agvStationInfo"></param>
        /// <returns></returns>
        private bool OpenDoorOne(AgvStationInfo agvStationInfo)
        {
            bool b = false;
            try
            {
                logclass.Push($"执行方法【无条件打开电梯门】");
                //根据当前站点绑定的设备编号找到电梯数据
                var l = GlobalValues.GetAgvLocationInfos().FirstOrDefault(x => x.devid == agvStationInfo.availablestring1);
                if (l == null)
                {
                    logclass.Push($"未找到设备编号为：{agvStationInfo.availablestring1} 相关信息!");
                    return b;
                }
                if (string.IsNullOrEmpty(l.points))
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                var ps = StringProcess.SplitInt(l.points);
                if (ps.Count < l.pointscount)
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                //关闭关门信号
                bool? b2 = GlobalValues.ProcessPoint(ps[1], ReadOrWriteType.WriteOrRead, false, out object retvalue);
                //打开开门信号
                bool? b1 = GlobalValues.ProcessPoint(ps[0], ReadOrWriteType.WriteOrRead, true, out retvalue);
                bool? b3 = GlobalValues.ProcessPoint(ps[2], ReadOrWriteType.Read, true, out retvalue);
                b = b2 == true && b1 == true && b3 == true;

            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：OpenDoorOne-{ex.Message}!");
            }
            return b;
        }
        /// <summary>
        /// 释放关闭电梯门
        /// </summary>
        /// <param name="agvStationInfo"></param>
        /// <returns></returns>
        private bool ReleaseCloseDoor(AgvStationInfo agvStationInfo)
        {
            bool b = false;
            try
            {
                logclass.Push($"执行方法【释放关闭电梯门】");
                //根据当前站点绑定的设备编号找到电梯数据
                var l = GlobalValues.GetAgvLocationInfos().FirstOrDefault(x => x.devid == agvStationInfo.availablestring1);
                if (l == null)
                {
                    logclass.Push($"未找到设备编号为：{agvStationInfo.availablestring1} 相关信息!");
                    return b;
                }
                if (string.IsNullOrEmpty(l.points))
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                var ps = StringProcess.SplitInt(l.points);
                if (ps.Count < l.pointscount)
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                //关闭关门信号
                bool? b1 = GlobalValues.ProcessPoint(ps[1], ReadOrWriteType.WriteOrRead, false, out object retvalue);
                b = b1 == true;
            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：ReleaseCloseDoor-{ex.Message}!");
            }
            return b;
        }
        /// <summary>
        /// 释放打开电梯门
        /// </summary>
        /// <param name="agvStationInfo"></param>
        /// <returns></returns>
        private bool ReleaseOpenDoor(AgvStationInfo agvStationInfo)
        {
            bool b = false;
            try
            {
                logclass.Push($"执行方法【释放打开电梯门】");
                //根据当前站点绑定的设备编号找到电梯数据
                var l = GlobalValues.GetAgvLocationInfos().FirstOrDefault(x => x.devid == agvStationInfo.availablestring1);
                if (l == null)
                {
                    logclass.Push($"未找到设备编号为：{agvStationInfo.availablestring1} 相关信息!");
                    return b;
                }
                if (string.IsNullOrEmpty(l.points))
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                var ps = StringProcess.SplitInt(l.points);
                if (ps.Count < l.pointscount)
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                //关闭开门信号
                bool? b1 = GlobalValues.ProcessPoint(ps[0], ReadOrWriteType.WriteOrRead, false, out object retvalue);
                b = b1 == true;
            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：ReleaseOpenDoor-{ex.Message}!");
            }
            return b;
        }
        /// <summary>
        /// 写入下一个站点楼层
        /// </summary>
        /// <param name="agvStationInfo"></param>
        /// <returns></returns>
        private bool WriteNextFloor(int index)
        {
            bool b = false;
            try
            {
                logclass.Push($"执行方法【写入下一个站点楼层】");
                //根据当前站点绑定的设备编号找到电梯数据
                index++;
                var item = WalkingModel.walkingRoutePackage.FirstOrDefault(x => x.index == index);
                var agvStationInfo=GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == item?.station);
                var l = GlobalValues.GetAgvLocationInfos().FirstOrDefault(x => x.devid == agvStationInfo?.availablestring1);
                if (l == null)
                {
                    logclass.Push($"未找到设备编号为：{agvStationInfo.availablestring1} 相关信息!");
                    return b;
                }
                if (string.IsNullOrEmpty(l.points))
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                var ps = StringProcess.SplitInt(l.points);
                if (ps.Count < l.pointscount)
                {
                    logclass.Push($"设备编号为：{agvStationInfo.availablestring1} 点位数据异常!");
                    return b;
                }
                //写入目标楼层
                bool? b1 = GlobalValues.ProcessPoint(ps[agvStationInfo.availableint2], ReadOrWriteType.WriteOrRead, true, out object retvalue);
                if (b1 == true)
                {
                    b = true;
                    Task.Delay(PineMath.MaxMaxTime).Wait();
                }
            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：WriteNextFloor-{ex.Message}!");
            }
            return b;
        }
        /// <summary>
        /// 切换地图
        /// </summary>
        /// <param name="index"></param>
        /// <returns></returns>
        private bool SwitchMap(int index)
        {
            bool b = false;
            try
            {
                logclass.Push($"执行方法【切换地图】");
                //根据当前站点绑定的设备编号找到电梯数据
                index++;
                var item = WalkingModel.walkingRoutePackage.FirstOrDefault(x => x.index == index);
                var agvStationInfo = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == item?.station);
                if (agvStationInfo == null)
                {
                    logclass.Push($"未找到下一个站点信息为：{agvStationInfo.availablestring1} 相关信息!");
                    return b;
                }
                logclass.Push($"执行方法【切换地图】-当前地图名称：{AGVStateServer.CurrentMapName}-当前地图载入状态：{AGVStateServer.AGVMapLoadState}");
                // 已经切到目标地图且载入成功：无需重复下发（重复切图会让车体重新加载地图，短暂失位）
                if (AGVStateServer.CurrentMapName== agvStationInfo.availableint1&& AGVStateServer.AGVMapLoadState== AGVMapLoadStateEnum.LoadMapSucceed)
                {
                    b = true;
                }
                else
                {
                    if(AGVStateServer.CurrentMapName != agvStationInfo.availableint1)
                    {
                        // 向车体 Modbus 的 28 号寄存器写入目标地图编号，由车体自行加载；成功与否靠下轮读状态判断
                        AGVStateServer.ModbusPine.WriteUshort(28, new ushort[] { (ushort)agvStationInfo.availableint1 });
                    }
                }
            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：SwitchMap-{ex.Message}!");
            }
            return b;
        }
        /// <summary>
        /// 如果进入电梯需要申请最终站点里面的组
        /// </summary>
        /// <param name="agvStationInfo"></param>
        /// <returns></returns>
        private bool ApplyDt(AgvStationInfo agvStationInfo, int index)
        {
            bool b = false;
            try
            {
                logclass.Push($"执行方法【如果进入电梯需要申请最终站点里面的组】");
                int number = 10+ index;
                var item=WalkingModel.walkingRoutePackage.FirstOrDefault(x => x.index>= index&&x.index<= number && x.station== agvStationInfo.finalsite);
                if (item == null)
                {
                    logclass.Push($"不进入设定最终站点-{agvStationInfo.finalsite}");
                    b = true;
                    return b;
                }

                var list = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == agvStationInfo.finalsite);
                if(list == null)
                {
                    logclass.Push($"未找到最终站点-{agvStationInfo.finalsite}相关数据信息");
                    return b;
                }
                int pos = 0;
                GlobalValues.GetQueueModel().QueryPosition_Normal(agvinfo.devid, list.grps, true, ref pos);
                b = pos==1;
                logclass.Push($"最终站点-{agvStationInfo.finalsite}组申请结果-{b}");
            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：ApplyDt-{ex.Message}!");
            }
            return b;
        }

        /// <summary>
        /// 15-离开充电区
        /// </summary>
        /// <param name="agvStationInfo"></param>
        /// <returns></returns>
        private bool LeaveRest(AgvStationInfo agvStationInfo)
        {
            bool b = false;
            try
            {
                var nextpackage = WalkingModel.walkingRoutePackage.FirstOrDefault(x => x.isIssue == false);
                var nextstation = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == nextpackage.station);
                if (nextstation == null) return b;

                var chargePoint = GlobalValues.GetData().FirstOrDefault<AgvChargeInfo>(x => x.station == nextstation.station);//下个站点是充电桩
                if (chargePoint != null)
                {
                    logclass.Push($"AGV准备进入充电桩");
                    b = agvsuperclass.W_four123(1);
                    logclass.Push($"充电推杆伸出到位");
                    return b;
                }
                else
                {
                    logclass.Push($"AGV准备离开充电桩");
                    b = agvsuperclass.W_four123(2);
                    logclass.Push($"充电推杆缩回到位");
                    return b;
                }
            }
            catch (Exception ex)
            {
                logclass.Push($"方法名：ApplyDt-{ex.Message}!");
            }
            return b;
        }
        #endregion



        /// <summary>
        /// 给车体下发"从旧站点走到新站点"的导航指令（SendPath）。
        /// currentstation 与 oldstation 相同（原地）时直接返回 true，不重复下发导航；
        /// taskid 是本次下发的批次号（"任务号-时间"），同一批连续站点下发时复用同一个值，
        /// 便于车体侧/日志侧把一次连续导航归为同一组。
        /// </summary>
        /// <param name="currentstation">目标站点号</param>
        /// <param name="oldstation">起点站点号</param>
        /// <param name="taskid">批次号，首次为空时自动生成，调用方负责在成功后清空</param>
        /// <returns>true=车体已接受该段导航指令</returns>
        public bool WalkedStatus(int currentstation, int oldstation, ref string taskid)
        {
            if (currentstation == oldstation) return true;
            if (string.IsNullOrEmpty(taskid))
            {
                taskid = $"{TaskInfo.taskid}-{StringProcess.NowTime}";
            }
            //string log = $"{agvinfo.devid} 小车已下发站点-【{currentstation}】,起点【{BackStationStation?.station}】，任务号【{taskid}】任务编号：【{TaskInfo.taskid}】";
            string log = $"【{agvinfo.devid}号AGV】，起点【{BackStationStation?.station}】，已下发站点【{currentstation}】,任务编号【{TaskInfo.taskid}】";

            logclass.Push(log);
            return AGVStateServer.AGVWebAPI.SendPath(currentstation, oldstation, taskid);
        }
        /// <summary>
        /// 等待 "车已到达最后一个下发站点"：车体当前站点落在目标站点坐标覆盖范围内、
        /// 且导航状态为 Arrived 时，把状态机切到 FinishTask（下一周期由 FinishTask 把任务置为 Served 并回到找活）。
        /// 判断用站点集合而不是单个站点号，是因为同一物理位置可能有多个逻辑站点编号。
        /// </summary>
        private void WalkAchieve()
        {
            List<int> stations = GetCoincidenceStation(BackStationStation.station);
            while (GlobalValues.isClosing && IsWalking)
            {
                if (stations.Contains(AGVStateServer.AGVCurrentStation) && (AGVStateServer.AGVNavigatingState == AGVNavigateStateEnum.Arrived))
                {
                    ExecuteAction = FinishTask;
                    logclass.Push($"AGV准备结束任务 站点【{BackStationStation.station}】任务编号【{TaskInfo.taskid}】");
                    break;
                }
                Task.Delay(PineMath.MaxTime).Wait();
            }
        }

        /// <summary>
        /// 提前结束当前的休息/充电任务（20250620 试验逻辑，当前在 WalkIssued 中被注释掉未启用）。
        /// 直接把状态机切到 FinishTask，让充电/休息任务提前收尾，以便去执行新到的普通任务。
        /// </summary>
        private void WalkAchieve_InAdvance()
        {
            while (GlobalValues.isClosing && IsWalking)
            {
                ExecuteAction = FinishTask;
                logclass.Push($"【检索到新任务, AGV电量充足，提前中止休息/充电任务】");
                break;
            }
        }

        /// <summary>
        /// 任务收尾（调度状态机的"结束态"）：把当前任务状态置为 Served，并顺带把本车状态机、
        /// 路径数据都重置回初始态，下一周期即自动回到 ApplyTask 找新活。
        /// </summary>
        public void FinishTask()
        {
            UpdateFinsishTaskTaskState(TaskStateEnum.Served);
        }
    }
}
