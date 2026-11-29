using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    public partial class AGVQueueModel
    {

        private List<PineList> pineLists { get; set; }
        string lockQueueName { get; set; } = "AddOrDelete";
        /// <summary>
        /// 返回集合
        /// </summary>
        /// <returns></returns>
        public List<PineList> GetPineLists()
        {
            return pineLists;
        }
        /// <summary>
        /// 用去排队
        /// </summary>
        /// <param name="groupid"></param>
        /// <param name="devid"></param>
        /// <param name="isadd"></param>
        /// <returns></returns>
        public bool AddOrDelete(int groupid, int devid, bool isadd = true)
        {
            bool b = false;
            lock (lockQueueName)
            {
                var list = pineLists.FirstOrDefault(x => x.GroupID == groupid);
                if (list == null) return b;
                if (isadd)
                {
                    if (!list.Contains(devid))
                    {
                        list.Add(devid);
                    }
                    b = list.Contains(devid);
                }
                else
                {
                    while (list.Contains(devid))
                    {
                        list.Remove(devid);
                    }
                    b = !list.Contains(devid);
                }
            }
            return b;
        }
        /// <summary>
        /// 先进行排队，判断是否都是第一个，如果不是就释放
        /// </summary>
        /// <param name="groupids"></param>
        /// <param name="devid"></param>
        /// <returns></returns>
        public bool QueryPositionOne(List<int> groupids, int devid)
        {
            bool b = false;
            lock (lockQueueName)
            {
                foreach (var groupid in groupids)
                {
                    b = AddOrDelete(groupid, devid);
                    if (b)
                    {
                        var list = pineLists.FirstOrDefault(x => x.GroupID == groupid);
                        if (list == null)
                        {
                            b = false;
                            return b;
                        }
                        var temPos = list.IndexOf(devid);
                        b = temPos == 0;
                    }
                    if (!b) break;
                }
            }
            return b;
        }
        public bool QueryPositionOneOldOne(List<int> groupids, int devid)
        {
            bool b = false;
            bool isContains = false;
            List<int> doors = GlobalValues.GetData().Query<AgvAutomaticDoorInfo>().Select(x => x.groupid).ToList();
            lock (lockQueueName)
            {
                foreach (var groupid in groupids)
                {
                    if (!isContains)
                    {
                        isContains = doors.Contains(groupid);
                    }
                    b = AddOrDelete(groupid, devid);
                    if (b)
                    {
                        var list = pineLists.FirstOrDefault(x => x.GroupID == groupid);
                        if (list == null)
                        {
                            b = false;
                            return b;
                        }
                        var temPos = list.IndexOf(devid);
                        b = temPos == 0;
                    }
                    if (!b) break;
                }
                if (!isContains && !b)
                {
                    foreach (var groupid in groupids)
                    {
                        AddOrDelete(groupid, devid, false);
                    }
                }
            }
            return b;
        }
        public bool QueryPositionOneOld(List<int> groupids, int devid)
        {
            bool b = false;
            bool isContains = false;
            List<int> doors = GlobalValues.GetData().Query<AgvAutomaticDoorInfo>().Select(x => x.groupid).ToList();
            lock (lockQueueName)
            {
                foreach (var groupid in groupids)
                {
                    if (!isContains)
                    {
                        isContains = doors.Contains(groupid);
                    }
                    b = AddOrDelete(groupid, devid);
                    if (b)
                    {
                        var list = pineLists.FirstOrDefault(x => x.GroupID == groupid);
                        if (list == null) return b;
                        var temPos = list.IndexOf(devid);
                        b = temPos == 0;
                    }
                    if (!b) break;
                }
                if (!isContains)
                {
                    foreach (var groupid in groupids)
                    {
                        AddOrDelete(groupid, devid, false);
                    }
                }
            }
            return b;
        }
        /// <summary>
        /// 是否都是排队第一
        /// </summary>
        /// <param name="groupids"></param>
        /// <param name="devid"></param>
        /// <returns></returns>
        public bool QueryPositionTwo(List<int> groupids, int devid)
        {
            bool b = false;
            lock (lockQueueName)
            {
                foreach (var groupid in groupids)
                {
                    var list = pineLists.FirstOrDefault(x => x.GroupID == groupid);
                    if (list == null) return b;
                    var temPos = list.IndexOf(devid);
                    b = temPos == 0;
                    if (!b) break;
                }
            }
            return b;
        }
        /// <summary>
        /// 自动门使用
        /// </summary>
        /// <param name="groupid"></param>
        /// <param name="devid"></param>
        /// <returns></returns>
        public bool QueryPositionThree(int groupid, int devid, out int index)
        {
            bool b = false;
            index = -1;
            lock (lockQueueName)
            {
                //获取队列
                var list = pineLists.FirstOrDefault(x => x.GroupID == groupid);
                if (list == null) { return b; }
                //在这里入队了，有可能在别的地方被删除
                if (!list.Contains(devid))
                {
                    AddOrDelete(groupid, devid);
                }
                var temPos = list.IndexOf(devid) + 1;
                if (temPos == 1)
                {
                    if (list.Count == 1)
                    {
                        temPos = (int)DoorArrayEnum.NoBehindCar;
                    }
                    else
                    {
                        temPos = list[temPos] != 0 ? (int)DoorArrayEnum.BehindCar : (int)DoorArrayEnum.NoBehindCar;
                    }
                    index = temPos;
                    b = true;
                    return b;
                }
                if (temPos > 1)
                {
                    if (list.Count > temPos)
                    {
                        temPos = list[temPos] != 0 ? (int)DoorArrayEnum.FrontAndBehindCar : (int)DoorArrayEnum.FrontAndNoBehindCar;
                    }
                    else
                    {
                        temPos = (int)DoorArrayEnum.FrontAndNoBehindCar;
                    }
                    index = temPos;
                    b = true;
                    return b;
                }
                if (temPos < 0)
                {
                    temPos = (int)DoorArrayEnum.NoExist;
                    index = temPos;
                    b = true;
                    return b;
                }
            }
            return b;
        }
        /// <summary>
        /// 只排队
        /// </summary>
        /// <param name="groupids"></param>
        /// <param name="devid"></param>
        /// <returns></returns>
        public bool QueryPositionFour(List<int> groupids, int devid, bool isadd = true)
        {
            bool b = false;
            lock (lockQueueName)
            {
                foreach (var groupid in groupids)
                {
                    b = AddOrDelete(groupid, devid, isadd);
                    if (!b) break;
                }
            }
            return b;
        }
        /// <summary>
        /// 删除队列集合里面的设备编号
        /// </summary>
        /// <param name="groupids"></param>
        /// <param name="devid"></param>
        /// <param name="isadd"></param>
        /// <returns></returns>
        public bool QueryPositionFive(int devid)
        {
            bool b = false;
            lock (lockQueueName)
            {
                var lists = pineLists.Where(x => x.Contains(devid));
                foreach (var list in lists)
                {
                    AddOrDelete(list.GroupID, devid, false);
                }
            }
            b = true;
            return b;
        }
        /// <summary>
        /// 删除或新增队列
        /// </summary>
        /// <param name="groupid"></param>
        /// <param name="devid"></param>
        /// <param name="isadd"></param>
        /// <returns></returns>
        public bool QueryPositionFive(int groupid, int devid, bool isadd = true)
        {
            bool b = AddOrDelete(groupid, devid, isadd);
            return b;
        }
        /// <summary>
        /// 除当前队列其他都删除掉
        /// </summary>
        /// <param name="groupids"></param>
        /// <param name="devid"></param>
        /// <returns></returns>
        public bool QueryPositionSix(List<int> groupids, int devid)
        {
            bool b = false;
            lock (lockQueueName)
            {
                foreach (var list in pineLists)
                {
                    if (groupids.Contains(list.GroupID)) continue;
                    AddOrDelete(list.GroupID, devid, false);
                }
            }
            b = true;
            return b;
        }
        /// <summary>
        /// 反馈队列数据
        /// </summary>
        /// <param name="groupids"></param>
        /// <returns></returns>
        public List<PineList> QueryPositionSeven(List<int> groupids)
        {
            lock (lockQueueName)
            {
                return pineLists.Where(x => groupids.Contains(x.GroupID)).ToList();
            }
        }
        /// <summary>
        /// 清除队列
        /// </summary>
        public void ClearAllQueue()
        {
            lock (lockQueueName)
            {
                foreach (var pineList in pineLists)
                {
                    pineList?.Clear();
                }
            }
        }

        /// <summary>
        /// 避让点避让
        /// </summary>
        /// <param name="devid">AGV编号</param>
        /// <param name="nextstation">下一个站点</param>
        /// <param name="curstation">当前站点</param>
        /// <returns></returns>
        public bool SolveConflict(int devid, int nextstation, int curstation, out int station, out List<int> path1, out List<int> path2)
        {
            bool b = false;
            path1 = new List<int>();
            path2 = new List<int>();
            station = 0;
            try
            {
                lock (lockQueueName)
                {
                    //下一个站点
                    var nextstationinfo = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == nextstation);
                    var nextgrps = nextstationinfo.grps;
                    //当前站点
                    var curstationinfo = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == curstation);
                    var curgrps = curstationinfo.grps;
                    if (nextgrps.Count == 0 || curgrps.Count == 0) return false;

                    var nextpinelists = pineLists.Where(x => nextgrps.Contains(x.GroupID));
                    var curpinelists = pineLists.Where(x => curgrps.Contains(x.GroupID));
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
                                //var agvModel = AGVModel.AGVModels.FirstOrDefault(x => x.agvinfo.devid == curpinelist[0]);
                                //if (agvModel == null) continue;
                                //List<int> left = agvModel.WalkingModel.walkingRoutePackage.Select(x => x.station).ToList();
                                foreach (var s in stations)
                                {
                                    //if (!left.Contains(s))
                                    //{
                                    station = s;
                                    path1 = GlobalValues.GetStationNetwork().CalcShortestRoute(curstation, station);
                                    path2 = GlobalValues.GetStationNetwork().CalcShortestRoute(station, curstation);
                                    b = true;
                                    return b;
                                    //}
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                logClass.Push($"处理避让点避让出现问题：{ex.Message}!");
            }
            return b;
        }

    }
    public class PineList : List<int>
    {
        public int GroupIndex { get; set; }
        public int GroupID { get; set; }
        public string Stations { get; set; }
        public PineList(AgvQueueInfo agvQueueInfo, int capacity = 16) : base(capacity)
        {
            GroupID = agvQueueInfo.groupid;
            GroupIndex = agvQueueInfo.id;
            Stations = agvQueueInfo.stations;
            var type = typeof(AgvQueueInfo);
            for (int i = 1; i <= capacity; i++)
            {
                string propName = $"No{i:D2}";
                var proInfo = type.GetProperty(propName);
                var devStr = proInfo.GetValue(agvQueueInfo)?.ToString();
                var isSucceed = int.TryParse(devStr, out int devid);
                if (isSucceed && devid != 0)
                {
                    this.Add(devid);
                }
                else
                {
                    break;
                }
            }
        }
    }
  
}
