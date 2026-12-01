using AGVDispatchingSystemPrism.Common;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    /// <summary>
    /// 站点网络类，用于处理与路径有关的计算
    /// </summary>
    public class StationNetwork
    {
        List<Node> nodeList;
        RoutePlanner routePlanner;
        List<int> agvStations;
        /// <summary>
        /// 站点网络类
        /// </summary>
        /// <param name="">数据库</param>
        /// <param name="agvg">agv图形对象</param>
        public StationNetwork()//, AgvGraph agvg, StationQueue queue)
        {
            CreateNetWork();
           
        }
        /// <summary>
        /// 计算最短路径
        /// </summary>
        /// <param name="station1">起始站点</param>
        /// <param name="station2">终止站点</param>
        /// <returns>路径列表</returns>
        public List<int> CalcShortestRoute(int station1, int station2)
        {
            List<int> al = new List<int>();
            if (agvStations.Contains(station1) && agvStations.Contains(station2))
            {
                RoutePlanResult result = routePlanner.Plan(nodeList, station1, station2);
                int[] pids = null;
                if (result?.getPassedNodeIDs() == null && station1 == station2)
                {
                    pids = new int[] { station1 };
                }
                else
                {
                    pids = result.getPassedNodeIDs();
                }
                //int[] pids = result.getPassedNodeIDs();
                for (int i = 0; i < pids.Length; i++)
                {
                    al.Add(pids[i]);
                }
                al.Add(station2);
            }
            return al;
        }
        /// <summary>
        /// 创建路网
        /// </summary>
        private void CreateNetWork()
        {
            routePlanner = new RoutePlanner();
            nodeList = new List<Node>();
            agvStations = GlobalValues.GetAgvStationNetInfos().GroupBy(x => x.station0)
                           .Select(grp => grp.FirstOrDefault().station0).ToList();
            foreach (var stn in agvStations)
            {
                var connections = GlobalValues.GetAgvStationNetInfos().Where(x => x.station0 == stn);
                var node = new Node(stn);
                foreach (var c in connections)
                {
                    var edge = new Edge();
                    edge.StartNodeID = stn;
                    edge.EndNodeID = c.station1;
                    edge.Weight = 1d;
                    node.EdgeList.Add(edge);
                }
                nodeList.Add(node);
            }
        }
    }
    /// <summary>
    /// 有向图中的边
    /// </summary>
    class Edge
    {
        public int StartNodeID;
        public int EndNodeID;
        public double Weight; //权值，代价        
    }
    /// <summary>
    /// 图中的节点
    /// </summary>
    class Node
    {
        private int iD;
        private List<Edge> edgeList;//Edge的集合－－出边表
        public Node(int id)
        {
            this.iD = id;
            this.edgeList = new List<Edge>();
        }
        #region property
        public int ID
        {
            get
            {
                return this.iD;
            }
        }
        public List<Edge> EdgeList
        {
            get
            {
                return this.edgeList;
            }
        }
        #endregion
    }
    /// <summary>
    /// PassedPath 用于缓存计算过程中的到达某个节点的权值最小的路径
    /// </summary>
    class PassedPath
    {
        private int curNodeID;
        private bool beProcessed;   //是否已被处理
        private double weight;        //累积的权值
        private List<int> passedIDList; //路径
        public PassedPath(int ID)
        {
            this.curNodeID = ID;
            this.weight = double.MaxValue;
            this.passedIDList = new List<int>();
            this.beProcessed = false;
        }
        #region property
        public bool BeProcessed
        {
            get
            {
                return this.beProcessed;
            }
            set
            {
                this.beProcessed = value;
            }
        }
        public int CurNodeID
        {
            get
            {
                return this.curNodeID;
            }
        }
        public double Weight
        {
            get
            {
                return this.weight;
            }
            set
            {
                this.weight = value;
            }
        }
        public List<int> PassedIDList
        {
            get
            {
                return this.passedIDList;
            }
        }
        #endregion
    }
    /// <summary>
    /// PlanCourse 缓存从源节点到其它任一节点的最小权值路径＝》路径表
    /// </summary>
    class PlanCourse
    {
        private Hashtable htPassedPath;
        #region ctor
        public PlanCourse(List<Node> nodeList, int originID)
        {
            this.htPassedPath = new Hashtable();
            Node originNode = null;
            foreach (Node node in nodeList)
            {
                if (node.ID == originID)
                {
                    originNode = node;
                }
                else
                {
                    PassedPath pPath = new PassedPath(node.ID);
                    this.htPassedPath.Add(node.ID, pPath);
                }
            }
            if (originNode == null)
            {
                throw new Exception("The origin node is not exist !");
            }
            this.InitializeWeight(originNode);
        }
        private void InitializeWeight(Node originNode)
        {
            if ((originNode.EdgeList == null) || (originNode.EdgeList.Count == 0))
            {
                return;
            }
            foreach (Edge edge in originNode.EdgeList)
            {
                PassedPath pPath = this[edge.EndNodeID];
                if (pPath == null)
                {
                    continue;
                }
                pPath.PassedIDList.Add(originNode.ID);
                pPath.Weight = edge.Weight;
            }
        }
        #endregion
        public PassedPath this[int nodeID]
        {
            get
            {
                return (PassedPath)this.htPassedPath[nodeID];
            }
        }
    }
    /// <summary>
    /// RoutePlanner 提供图算法中常用的路径规划功能。
    /// 2005.09.06
    /// </summary>
    class RoutePlanner
    {
        public RoutePlanner()
        {
        }
        #region Plan
        //获取权值最小的路径
        public RoutePlanResult Plan(List<Node> nodeList, int originID, int destID)
        {
            PlanCourse planCourse = new PlanCourse(nodeList, originID);
            Node curNode = this.GetMinWeightRudeNode(planCourse, nodeList, originID);
            #region 计算过程
            while (curNode != null)
            {
                PassedPath curPath = planCourse[curNode.ID];
                foreach (Edge edge in curNode.EdgeList)
                {
                    PassedPath targetPath = planCourse[edge.EndNodeID];
                    if (targetPath == null) continue;
                    double tempWeight = curPath.Weight + edge.Weight;
                    if (tempWeight < targetPath.Weight)
                    {
                        targetPath.Weight = tempWeight;
                        targetPath.PassedIDList.Clear();
                        for (int i = 0; i < curPath.PassedIDList.Count; i++)
                        {
                            targetPath.PassedIDList.Add((int)(curPath.PassedIDList[i]));
                        }
                        targetPath.PassedIDList.Add(curNode.ID);
                    }
                }
                //标志为已处理
                planCourse[curNode.ID].BeProcessed = true;
                //获取下一个未处理节点
                curNode = this.GetMinWeightRudeNode(planCourse, nodeList, originID);
            }
            #endregion
            //表示规划结束
            return this.GetResult(planCourse, destID);
        }
        #endregion
        #region private method
        #region GetResult
        //从PlanCourse表中取出目标节点的PassedPath，这个PassedPath即是规划结果
        private RoutePlanResult GetResult(PlanCourse planCourse, int destID)
        {
            PassedPath pPath = planCourse[destID];
            if (pPath == null) return null;
            if (pPath.Weight == int.MaxValue)
            {
                RoutePlanResult result1 = new RoutePlanResult(null, int.MaxValue);
                return result1;
            }
            int[] passedNodeIDs = new int[pPath.PassedIDList.Count];
            for (int i = 0; i < passedNodeIDs.Length; i++)
            {
                passedNodeIDs[i] = (int)(pPath.PassedIDList[i]);
            }
            RoutePlanResult result = new RoutePlanResult(passedNodeIDs, pPath.Weight);
            return result;
        }
        #endregion
        #region GetMinWeightRudeNode
        //从PlanCourse取出一个当前累积权值最小，并且没有被处理过的节点
        private Node GetMinWeightRudeNode(PlanCourse planCourse, List<Node> nodeList, int originID)
        {
            double weight = double.MaxValue;
            Node destNode = null;
            foreach (Node node in nodeList)
            {
                if (node.ID == originID)
                {
                    continue;
                }
                PassedPath pPath = planCourse[node.ID];
                if (pPath.BeProcessed)
                {
                    continue;
                }
                if (pPath.Weight < weight)
                {
                    weight = pPath.Weight;
                    destNode = node;
                }
            }
            return destNode;
        }
        #endregion
        #endregion
    }
    /// <summary>
    /// 路径结果类
    /// </summary>
    class RoutePlanResult
    {
        private int[] passedNodeIDs;
        private double weight;
        public RoutePlanResult(int[] ints, double d)
        {
            this.passedNodeIDs = ints;
            this.weight = d;
        }
        /**
        * @return Returns the passedNodeIDs.
        */
        public int[] getPassedNodeIDs()
        {
            return passedNodeIDs;
        }
        /**
        * @param passedNodeIDs The passedNodeIDs to set.
        */
        public void setPassedNodeIDs(int[] passedNodeIDs)
        {
            this.passedNodeIDs = passedNodeIDs;
        }
        /**
        * @return Returns the weight.
        */
        public double getWeight()
        {
            return weight;
        }
        /**
        * @param weight The weight to set.
        */
        public void setWeight(double weight)
        {
            this.weight = weight;
        }
    }
}
