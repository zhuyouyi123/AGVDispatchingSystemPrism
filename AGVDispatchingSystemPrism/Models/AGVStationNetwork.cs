using AGVDispatchingSystemPrism.Common;
using PathAlgorithm;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    public class AGVStationNetwork
    {
        StationNetwork stationNetwork { get; set; }
        public AGVStationNetwork()
        {
            LoadStationNetwork();
        }
        private void LoadStationNetwork()
        {
            List<AGVStationNetClass> agvstationNetClasses = new List<AGVStationNetClass>();
            var sns = GlobalValues.GetAgvStationNetInfos();
            foreach (var s in sns)
            {
                AGVStationNetClass agvstationNetClass = new AGVStationNetClass()
                {
                    station0 = $"{s.station0}",
                    station1 = $"{s.station1}",
                };
                agvstationNetClasses.Add(agvstationNetClass);
            }
            var ss = GlobalValues.GetAgvStationInfos();
            List<AGVStationClass> agvstationClasses = new List<AGVStationClass>();
            foreach (var s in ss)
            {
                AGVStationClass agvstationClass = new AGVStationClass()
                {
                    station = $"{s.station}",
                    x = s.x,
                    y = s.y,
                };
                agvstationClasses.Add(agvstationClass);
            }
            stationNetwork = new StationNetwork(agvstationNetClasses, agvstationClasses);
        }
        /// <summary>
        /// 有路线就返回集合，没有路线就返回null
        /// </summary>
        /// <param name="startstation"></param>
        /// <param name="endstation"></param>
        /// <returns></returns>
        public List<int> CalcShortestRoute(int startstation, int endstation)
        {
            List<int> paths = new List<int>();
            if (stationNetwork != null)
            {
                string sstatioin = $"{startstation}";
                string estatioin = $"{endstation}";
                paths=stationNetwork.CalcShortestRoute(sstatioin, estatioin);
            }
            return paths;
        }
        /// <summary>
        /// 封锁或解锁路线
        /// </summary>
        /// <param name="startstation"></param>
        /// <param name="endstation"></param>
        /// <param name="islock"></param>
        public void LockOrUnLockWeight(int startstation, int endstation, bool islock)
        {
            if (stationNetwork != null)
            {
                string sstatioin = $"{startstation}";
                string estatioin = $"{endstation}";
                if (islock)
                {
                    stationNetwork.LockWeight(sstatioin, estatioin);
                }
                else
                {
                    stationNetwork.UnLockWeight(sstatioin, estatioin);
                }
            }
        }
    }
}
