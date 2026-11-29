using RCSAlgorithm;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PathAlgorithm
{
    public class StationNetwork
    {
        List<Node> Nodes { get; set; }
        RoutePlanner routePlanner { get; set; }
        List<string> agvStations { get; set; }
        List<AGVStationClass> stationClasses { get; set; }
        public StationNetwork(List<AGVStationNetClass> stationnetclasses,List<AGVStationClass> stationclasses)
        {
            Nodes = new List<Node>();
            routePlanner = new RoutePlanner();
            stationClasses = stationclasses;
            agvStations = stationClasses.Select(x=>x.station).ToList();
         
            foreach (var station in agvStations)
            {
                var lists = stationnetclasses.Where(x => x.station0 == station).ToList();
                var station0 = stationClasses.FirstOrDefault(x => x.station == station);
                if (station0 == null) continue;
                Node node = new Node(station);
                foreach (var list in lists)
                {
                    var station1 = stationClasses.FirstOrDefault(e => e.station == list.station1);
                    if (station1 == null) continue;
                    var x = GetDifference(station1.x, station0.x);
                    var y = GetDifference(station1.y, station0.y);
                    Edge Edge = new Edge()
                    {
                        StartNodeID = list.station0,
                        EndNodeID = list.station1,
                        Weight = (x * x + y * y),
                    };
                    node.EdgeList.Add(Edge);
                }
                Nodes.Add(node);
            }
        }
        /// <summary>
        /// 计算两个double差值，取绝对值
        /// </summary>
        /// <param name="d1"></param>
        /// <param name="d2"></param>
        /// <returns></returns>
        private double GetDifference(double d1, double d2)
        {
            d1 = d1 - d2;
            return Math.Abs(d1);
        }
        /// <summary>
        /// 计算最短路径
        /// </summary>
        /// <param name="station1">起始站点</param>
        /// <param name="station2">终止站点</param>
        /// <returns>路径列表</returns>
        public List<int> CalcShortestRoute(string station1, string station2)
        {
            List<int> al = new List<int>();
            if (agvStations.Contains(station1) && agvStations.Contains(station2))
            {
                var lists = routePlanner.Paln(Nodes, station1, station2);
                foreach (var list in lists)
                {
                    if (int.TryParse(list, out int result))
                    {
                        al.Add(result);
                    }
                    else
                    {
                        return null;
                    }
                }
            }
            return al;
        }
        /// <summary>
        /// 锁定路线
        /// </summary>
        /// <param name="station1"></param>
        /// <param name="station2"></param>
        public void LockWeight(string station1, string station2)
        {
            UpdateWeightOne(station1, station2);
            UpdateWeightOne(station2, station1);
        }
        private void UpdateWeightOne(string station1, string station2)
        {
            var node = Nodes.FirstOrDefault(x => x.ID == station1);
            if (node != null)
            {
                var edges = node.EdgeList.Where(x => x.StartNodeID == station1 && x.EndNodeID == station2);
                foreach (var edge in edges)
                {
                    edge.Weight = double.MaxValue;
                }
            }
        }
        /// <summary>
        /// 解锁路线
        /// </summary>
        /// <param name="station1"></param>
        /// <param name="station2"></param>
        public void UnLockWeight(string station1, string station2)
        {
            UpdateWeightTwo(station1, station2);
            UpdateWeightTwo(station2, station1);
        }
        private void UpdateWeightTwo(string station1, string station2)
        {
            var node = Nodes.FirstOrDefault(x => x.ID == station1);
            if (node != null)
            {
                var stationclass1 = stationClasses.FirstOrDefault(e => e.station == station1);
                var stationclass2 = stationClasses.FirstOrDefault(e => e.station == station2);
                if (stationclass1 == null || stationclass2 == null) return;
                var x = GetDifference(stationclass1.x, stationclass2.x);
                var y = GetDifference(stationclass1.y, stationclass2.y);
                var weight = (x * x + y * y);
                var edges = node.EdgeList.Where(e => e.StartNodeID == station1 && e.EndNodeID == station2);
                foreach (var edge in edges)
                {
                    edge.Weight = weight;
                }
            }
        }
    }
    public class AGVStationNetClass
    {
        public string station0 {  get; set; }
        public string station1 { get; set; }
    }
    public class AGVStationClass
    {
        public string station { get; set; }
        public double x { get; set; }
        public double y { get; set; }
    }
}
