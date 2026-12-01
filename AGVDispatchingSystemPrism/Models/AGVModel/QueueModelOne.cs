using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    public partial class QueueModel
    {
        /// <summary>
        /// 查询车辆在给定多个组中的排队位置（返回其在各组中的"最差"排位，即最大 pos）。
        /// 排位从 1 开始，1 表示排在最前（可进站）；≤0 或 int.MaxValue 表示尚未排队/无队位。
        /// 当组内还没有该车且 addOrNot=true 时，提交一条 Enqueue 作业到待办线程（本次查询仍按未入队处理，返回最大值）。
        /// </summary>
        /// <param name="deviceid">AGV 编号</param>
        /// <param name="groupIDs">要查询的组号数组</param>
        /// <param name="addOrNot">若未在队中是否自动申请入队</param>
        /// <param name="pos">输出：排位结果（各组最大排位）</param>
        /// <returns>所有组都存在并成功查询返回 true；任一组不存在返回 false</returns>
        public bool QueryPosition_Normal(int deviceid, int[] groupIDs, bool addOrNot, ref int pos)
        {
            var reval = false;
            pos = -1;
            lock (lockObj)
            {
                foreach (var grpid in groupIDs ?? Enumerable.Empty<int>())
                {
                    var list = GetQueue(grpid);
                    if (list == null) { return reval; }
                    //在这里入队了，有可能在别的地方被删除
                    // 未在队中则投递入队作业（异步执行），本次查询拿不到队位
                    if (!list.Contains(deviceid) && addOrNot)
                    {
                        QueueJobObj job = new QueueJobObj() { DeviceID = deviceid, QueueJobType = QueueJobEnum.Enqueue, GrpID = grpid };
                        if (!toDoQueue.Contains(job)) { toDoQueue.Enqueue(job); }
                    }
                    // IndexOf 为 -1 时 +1 得 0
                    var temPos = list.IndexOf(deviceid) + 1;
                    // 未排队 → 视为最后
                    if (temPos <= 0) { temPos = int.MaxValue; }
                    // 取各组中最差排位
                    if (temPos > pos) { pos = temPos; }
                    reval = true;
                }
            }
            return reval;
        }

        /// <summary>
        /// 查询车辆在指定组中的排位，并把结果映射为自动门状态 DoorArrayEnum（自动门使用）。
        /// 排位 1（门前第一台）时依据其后是否有车判定 NoBehindCar/BehindCar；
        /// 排位大于 1 时判定门前是否有车 FrontAndNoBehindCar/FrontAndBehindCar；不在队中返回 NoExist。
        /// </summary>
        /// <param name="deviceid">AGV 编号</param>
        /// <param name="grpid">组号（自动门对应组）</param>
        /// <param name="pos">输出：DoorArrayEnum 的整数值</param>
        /// <returns>组存在并查询成功返回 true</returns>
        public bool QueryPosition_Normal(int deviceid, int grpid, ref int pos)
        {
            var reval = false;
            pos = -1;
            lock (lockObj)
            {
                //获取队列
                var list = GetQueue(grpid);
                if (list == null) { return reval; }
                //在这里入队了，有可能在别的地方被删除
                if (!list.Contains(deviceid))
                {
                    QueueJobObj job = new QueueJobObj() { DeviceID = deviceid, QueueJobType = QueueJobEnum.Enqueue, GrpID = grpid };
                    if (!toDoQueue.Contains(job)) { toDoQueue.Enqueue(job); }
                }
                var temPos = list.IndexOf(deviceid) + 1;
                if (temPos == 1)
                {
                    // 排第一：若组内仅此一车则门后无车；否则看第二位是否有车
                    if (list.Count == 1) temPos = (int)DoorArrayEnum.NoBehindCar;
                    else temPos = list[temPos] != 0 ? (int)DoorArrayEnum.BehindCar : (int)DoorArrayEnum.NoBehindCar;
                }
                else if (temPos > 1)
                {
                    // 排第二及以后：门前有车，再看其后是否有车
                    if (list.Count > temPos)
                        temPos = list[temPos] != 0 ? (int)DoorArrayEnum.FrontAndBehindCar : (int)DoorArrayEnum.FrontAndNoBehindCar;
                    else temPos = (int)DoorArrayEnum.FrontAndNoBehindCar;
                }
                // 不在队中（IndexOf=-1 → temPos=0）等异常情况视为门状态不存在
                if (temPos <= 0) { temPos = (int)DoorArrayEnum.NoExist; }
                pos = temPos;
                reval = true;
            }
            return reval;
        }

        /// <summary>
        /// 判断 AGV 在其涉及的所有组中是否都排第一（pos==1 才表示可进站）。
        /// 只要某一组它不在第一位（或未排队），立即返回 false，pos 置 int.MaxValue。
        /// 若未在队中且 addOrNot=true，则先申请入队（Enqueue）。
        /// </summary>
        /// <param name="deviceid">AGV 编号</param>
        /// <param name="groupIDs">要判断的组列表</param>
        /// <param name="addOrNot">未在队中是否自动申请入队</param>
        /// <param name="pos">输出：pos==1 表示在所有组均是第一位</param>
        /// <returns>成功遍历完所有组返回 true（配合 pos 判断是否可通行）；组不存在返回 false</returns>
        public bool QueryPosition_Normal(int deviceid, List<int> groupIDs, bool addOrNot, ref int pos)
        {
            var reval = false;
            pos = -1;
            lock (lockObj)
            {
                foreach (var grpid in groupIDs ?? Enumerable.Empty<int>())
                {
                    var list = GetQueue(grpid);
                    if (list == null) { return reval; }
                    //在这里入队了，有可能在别的地方被删除
                    if (!list.Contains(deviceid) && addOrNot)
                    {
                        Enqueue(deviceid, grpid);
                        //QueueJobObj job = new QueueJobObj() { DeviceID = deviceid, QueueJobType = QueueJobEnum.Enqueue, GrpID = grpid };
                        //if (!toDoQueue.Contains(job)) { toDoQueue.Enqueue(job); }
                    }
                    var temPos = list.IndexOf(deviceid) + 1;
                    if (temPos == 1)
                    {
                        pos = temPos;
                    }
                    else
                    {
                        pos = int.MaxValue;
                        return reval;
                    }
                    reval = true;
                }
            }
            return reval;
        }
        /// <summary>
        /// 单组排位查询（重载）：等价于以 [grpid] 调用多组版本，返回该组内的排队位置（1 为最前）。
        /// </summary>
        /// <param name="deviceid">AGV 编号</param>
        /// <param name="grpid">组号</param>
        /// <param name="addOrNot">未在队中是否自动申请入队</param>
        /// <param name="pos">输出：排位</param>
        /// <returns>组存在并查询成功返回 true</returns>
        public bool QueryPosition_Normal(int deviceid, int grpid, bool addOrNot, ref int pos)
        {
            return QueryPosition_Normal(deviceid, new int[] { grpid }, addOrNot, ref pos);
        }
        /// <summary>
        /// 仅当车辆在给定所有组中都排第一（或组为空）时才占用，返回 true 表示可一次性占用所有组。
        /// 任意一组已有别的车排在第一位则直接返回 false（无法占用），pos 置 1 表示全部可占。
        /// </summary>
        /// <param name="deviceid">AGV 编号</param>
        /// <param name="groupIDs">组号数组</param>
        /// <param name="pos">输出：成功时为 1（占所有组）；失败时不修改</param>
        /// <returns>true=所有组均可占用；false=存在组被占用/组不存在/组为空</returns>
        public bool QueryPosition_EnqueueOnOccupy(int deviceid, int[] groupIDs, ref int pos)
        {
            bool reval = false;
            if (groupIDs == null || groupIDs.Length == 0) { return reval; }
            lock (lockObj)
            {
                foreach (var grp in groupIDs ?? Enumerable.Empty<int>())
                {
                    var list = GetQueue(grp);
                    if (list == null) { return reval; }
                    // 组内已有车且队首不是本车 → 无法占用
                    if (list.Count > 0 && list[0] != deviceid)
                    {
                        return reval;
                    }
                }
                pos = 1;
                reval = true;
                return reval;
            }
        }
        /// <summary>
        /// QueryPosition_EnqueueOnOccupy 的 List 重载：仅当车辆在给定所有组都排第一（或组为空）时返回 true 并可占用（pos=1）。
        /// </summary>
        /// <param name="deviceid">AGV 编号</param>
        /// <param name="groupIDs">组号列表</param>
        /// <param name="addOrNot">保留参数（本重载未使用）</param>
        /// <param name="pos">输出：成功时为 1</param>
        /// <returns>true=所有组均可占用；否则 false</returns>
        public bool QueryPosition_EnqueueOnOccupy(int deviceid, List<int> groupIDs, bool addOrNot, ref int pos)
        {
            bool reval = false;
            if (groupIDs == null || groupIDs.Count == 0) { return reval; }
            lock (lockObj)
            {
                foreach (var grp in groupIDs ?? Enumerable.Empty<int>())
                {
                    var list = GetQueue(grp);
                    if (list == null) { return reval; }
                    // 组内已有车且队首不是本车 → 无法占用
                    if (list.Count > 0 && list[0] != deviceid)
                    {
                        return reval;
                    }
                }
                pos = 1;
                reval = true;
                return reval;
            }
        }

        /// <summary>
        /// 释放指定若干站点组的排队权（对每个组投递 Dequeue 作业）。
        /// </summary>
        /// <param name="deviceid">AGV 编号</param>
        /// <param name="grpids">要释放的组号数组</param>
        public void ReleaseGroups(int deviceid, int[] grpids)
        {
            if (grpids == null || grpids.Length == 0) { return; }
            lock (lockObj)
            {
                for (int i = 0; i < grpids.Length; i++)
                {
                    Dequeue(deviceid, grpids[i]);
                }
            }
        }


        /// <summary>
        /// 车辆从一个站点移动到另一个站点后，释放"旧站点有、新站点没有"的组（即已离开区域的排队权）。
        /// 如果旧/新站点任一无效则不做处理；两个站点共有的组保留不释放。
        /// </summary>
        /// <param name="deviceid">AGV 编号</param>
        /// <param name="AGVPreviousStation">上一站点</param>
        /// <param name="AGVCurrentStation">当前站点</param>
        public void Dequeue(int deviceid, int AGVPreviousStation, int AGVCurrentStation)
        {
            if (AGVPreviousStation == 0 || AGVCurrentStation == 0) return;
            var oldStation = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == AGVPreviousStation);
            var newStation = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == AGVCurrentStation);
            if (oldStation == null || newStation == null) return;
            var oldlist = oldStation.grps;
            var newlist = newStation.grps;
            lock (lockObj)
            {
                foreach (var groupid in oldlist)
                {
                    // 仅释放"旧站点独有"的组
                    if (!newlist.Contains(groupid))
                    {
                        Dequeue(deviceid, groupid);
                    }
                }
            }
        }

        /// <summary>
        /// 20240702 原版注释
        /// 根据车辆"尚未走过的路径(Path_Left)"与"已走过的路径(Path_Passed)"，释放已走过路径中不再需要的站点组排队。
        /// 用于车辆沿路线前进时，逐个回收它已离开的组以腾出队位给后车。
        /// </summary>
        /// <param name="deviceid">AGV 编号</param>
        /// <param name="Path_Left">剩余未走的站点列表</param>
        /// <param name="Path_Passed">已经走过的站点列表</param>
        public void ReleaseStation(int deviceid, List<int> Path_Left, List<int> Path_Passed)
        {
            List<int> PathLeftList = GetGroupFromStation(Path_Left);
            List<int> PathPassedList = GetGroupFromStation(Path_Passed);
            lock (lockObj)
            {
                foreach (int Passed in PathPassedList)
                {
                    if (!PathLeftList.Contains(Passed))
                    {
                        var list = GetQueue(Passed);
                        if (list.Contains(deviceid))
                        {
                            Dequeue(deviceid, Passed);
                        }
                    }
                }
            }
        }



        /// <summary>
        /// 把一组站点展开为它们所属的组号集合（去重）。用于"路径→组"的映射，便于按组判断排队关系。
        /// </summary>
        /// <param name="stations">站点列表</param>
        /// <returns>去重后的组号列表</returns>
        private List<int> GetGroupFromStation(List<int> stations)
        {
            List<int> lists = new List<int>();
            foreach (int station in stations)
            {
                var list = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == station);
                if (list != null)
                {
                    foreach (int id in list.grps)
                    {
                        if (!lists.Contains(id)) lists.Add(id);
                    }
                }
            }
            return lists;
        }
        /// <summary>
        /// 避让点避让判断与绕行路径计算。
        /// 判据（"对头死锁"）：当前站点组的队首车(nextpinelist[0])也在下一站点组里排队，
        /// 且下一站点组的队首车(curpinelist[0])也在当前站点组里排队，说明两台车互相要占对方所在工位、会互锁。
        /// 命中后从"当前站点的可用避让点策略(availablestring2)"中取出一个避让站点 station，
        /// 计算"当前站点→避让点"(path1) 与 "避让点→当前站点"(path2) 两段路径，供车辆先绕到避让点让对方通过。
        /// </summary>
        /// <param name="devid">AGV 编号</param>
        /// <param name="nextstation">下一个站点</param>
        /// <param name="curstation">当前站点</param>
        /// <param name="station">输出：避让站点编号（0 表示未找到）</param>
        /// <param name="path1">输出：当前站点→避让点的路径</param>
        /// <param name="path2">输出：避让点→当前站点的路径</param>
        /// <returns>true=发现冲突并给出避让方案；false=无冲突或无法避让</returns>
        public bool SolveConflict(int devid, int nextstation, int curstation,out int station,out List<int> path1, out List<int> path2)
        {
            bool b = false;
            path1=new List<int>();
            path2 = new List<int>();
            station = 0;
            lock (lockObj)
            {
                try 
                {
                    //下一个站点
                    var nextstationinfo = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == nextstation);
                    var nextgrps = nextstationinfo.grps;
                    //当前站点
                    var curstationinfo = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == curstation);
                    var curgrps = curstationinfo.grps;
                    if (nextgrps.Count == 0 || curgrps.Count == 0) return false;

                    var nextpinelists = Queue2D.Where(x => nextgrps.Contains(x.GroupID));
                    var curpinelists = Queue2D.Where(x => curgrps.Contains(x.GroupID));

                    foreach (var nextpinelist in nextpinelists)
                    {
                        // 至少要有两台车且第二位非空，才可能存在对头车
                        if (nextpinelist.Count < 2) continue;
                        if (nextpinelist[1] == 0) continue;
                        foreach (var curpinelist in curpinelists)
                        {
                            if (curpinelist.Count < 2) continue;
                            if (curpinelist[1] == 0) continue;
                            //查取是否冲突对象
                            // 互相在对方组的队首 → 判定为对头死锁
                            if (curpinelist.Contains(nextpinelist[0]) && nextpinelist.Contains(curpinelist[0]))
                            {
                                if (string.IsNullOrEmpty(curstationinfo.availablestring2)) continue;
                                // 从当前站点配置的避让点中取一个，计算往返两段路径
                                var stations = StringProcess.SplitInt(curstationinfo.availablestring2);
                                foreach (var s in stations)
                                {
                                    station = s;
                                    path1 = GlobalValues.GetStationNetwork().CalcShortestRoute(curstation, station);
                                    path2 = GlobalValues.GetStationNetwork().CalcShortestRoute(station, curstation);
                                    b = true;
                                    return b;
                                }
                            }
                        }
                    }

                }
                catch(Exception ex)
                {
                    logClass.Push($"处理避让点避让出现问题：{ex.Message}!");
                }
            }
            return b;
        }
    }
}
