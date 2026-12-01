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
        /// 数字1位排在最前面，≤0以及最大值为没有排队
        /// 当队列中没有该设备id时，提交入队申请到待办任务线程，由该线程执行入队，本次查询将返回最大值
        /// </summary>
        /// <param name="deviceid"></param>
        /// <param name="groupIDs"></param>
        /// <param name="addOrNot"></param>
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
                    if (!list.Contains(deviceid) && addOrNot)
                    {
                        QueueJobObj job = new QueueJobObj() { DeviceID = deviceid, QueueJobType = QueueJobEnum.Enqueue, GrpID = grpid };
                        if (!toDoQueue.Contains(job)) { toDoQueue.Enqueue(job); }
                    }
                    var temPos = list.IndexOf(deviceid) + 1;
                    if (temPos <= 0) { temPos = int.MaxValue; }
                    if (temPos > pos) { pos = temPos; }
                    reval = true;
                }
            }
            return reval;
        }

        /// <summary>
        /// 自动门使用
        /// </summary>
        /// <param name="deviceid"></param>
        /// <param name="grpid"></param>
        /// <param name="pos"></param>
        /// <returns></returns>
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
                    if (list.Count == 1) temPos = (int)DoorArrayEnum.NoBehindCar;
                    else temPos = list[temPos] != 0 ? (int)DoorArrayEnum.BehindCar : (int)DoorArrayEnum.NoBehindCar;
                }
                else if (temPos > 1)
                {
                    if (list.Count > temPos)
                        temPos = list[temPos] != 0 ? (int)DoorArrayEnum.FrontAndBehindCar : (int)DoorArrayEnum.FrontAndNoBehindCar;
                    else temPos = (int)DoorArrayEnum.FrontAndNoBehindCar;
                }
                if (temPos <= 0) { temPos = (int)DoorArrayEnum.NoExist; }
                pos = temPos;
                reval = true;
            }
            return reval;
        }

        /// <summary>
        /// AGV在站点所对应的组中是否占第一位
        /// </summary>
        /// <param name="deviceid"></param>
        /// <param name="groupIDs"></param>
        /// <param name="addOrNot"></param>
        /// <param name="pos"></param>
        /// <param name="action"></param>
        /// <returns></returns>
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
        public bool QueryPosition_Normal(int deviceid, int grpid, bool addOrNot, ref int pos)
        {
            return QueryPosition_Normal(deviceid, new int[] { grpid }, addOrNot, ref pos);
        }
        /// <summary>
        /// 只有在所有队列都能占用到的情况下才去占有
        /// 返回true表示正常，具体位置看pos，1表示占有所有组
        /// 返回false则为异常情况，组不存在，或者组为空值
        /// </summary>
        /// <param name="deviceid"></param>
        /// <param name="groupIDs"></param>
        /// <param name="pos"></param>
        /// <returns></returns>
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
        /// 释放站点组，供外部调用
        /// </summary>
        /// <param name="deviceid"></param>
        /// <param name="grpids"></param>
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
                    if (!newlist.Contains(groupid))
                    {
                        Dequeue(deviceid, groupid);
                    }
                }
            }
        }

        /// <summary>
        /// 20240702 原版注释
        /// </summary>
        /// <param name="deviceid"></param>
        /// <param name="Path_Left"></param>
        /// <param name="Path_Passed"></param>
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
        /// 避让点避让
        /// </summary>
        /// <param name="devid">AGV编号</param>
        /// <param name="nextstation">下一个站点</param>
        /// <param name="curstation">当前站点</param>
        /// <returns></returns>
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
                        if (nextpinelist.Count < 2) continue;
                        if (nextpinelist[1] == 0) continue;
                        foreach (var curpinelist in curpinelists)
                        {
                            if (curpinelist.Count < 2) continue;
                            if (curpinelist[1] == 0) continue;
                            //查取是否冲突对象
                            if (curpinelist.Contains(nextpinelist[0]) && nextpinelist.Contains(curpinelist[0]))
                            {
                                if (string.IsNullOrEmpty(curstationinfo.availablestring2)) continue;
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
