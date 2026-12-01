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
    /// 站点网络类，用于处理与路径有关的计算。
    /// 由 GlobalValues.GetStationNetwork() 全局持有：构造时把 AgvStationNetInfo 的站间路线构建为有向图（Node + Edge），
    /// 对外提供 CalcShortestRoute 用 Dijkstra 计算任意两站点间的最短路（返回站点序列）。
    /// 内存状态：nodeList（所有节点及其出边）、agvStations（路网中出现的所有站点编号）。
    /// </summary>
    public class StationNetwork
    {
        // 路网节点列表，每个 Node 持有若干出边 Edge
        List<Node> nodeList;
        // 最短路规划器（Dijkstra 实现）
        RoutePlanner routePlanner;
        // 路网中出现过的所有站点编号（用于快速判断起止点是否有效）
        List<int> agvStations;
        /// <summary>
        /// 站点网络类：构造时立即根据数据库路线数据构建路网。
        /// </summary>
        public StationNetwork()//, AgvGraph agvg, StationQueue queue)
        {
            CreateNetWork();
           
        }
        /// <summary>
        /// 计算最短路径（Dijkstra）。
        /// 仅当起止站点都存在于路网中才计算；起点终点相同直接返回该点。
        /// 返回的列表中包含起点与终点的完整站点序列；无法到达或站点不在路网中时返回空列表。
        /// </summary>
        /// <param name="station1">起始站点</param>
        /// <param name="station2">终止站点</param>
        /// <returns>路径列表（站点序列）</returns>
        public List<int> CalcShortestRoute(int station1, int station2)
        {
            List<int> al = new List<int>();
            if (agvStations.Contains(station1) && agvStations.Contains(station2))
            {
                RoutePlanResult result = routePlanner.Plan(nodeList, station1, station2);
                int[] pids = null;
                // 起止点相同时规划结果可能为空，需要特殊返回单点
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
                // 结果中的已过节点不含终点，这里补上
                al.Add(station2);
            }
            return al;
        }
        /// <summary>
        /// 创建路网：以 AgvStationNetInfo 记录为有向边（station0→station1），
        /// 把出现过的 station0 去重后作为节点，每个节点挂上以其为起点的所有出边（权值统一为 1）。
        /// </summary>
        private void CreateNetWork()
        {
            routePlanner = new RoutePlanner();
            nodeList = new List<Node>();
            // 收集所有作为"起点"的站点，去重后作为路网节点
            agvStations = GlobalValues.GetAgvStationNetInfos().GroupBy(x => x.station0)
                           .Select(grp => grp.FirstOrDefault().station0).ToList();
            foreach (var stn in agvStations)
            {
                // 以该站点为起点的所有连接，逐条转为出边
                var connections = GlobalValues.GetAgvStationNetInfos().Where(x => x.station0 == stn);
                var node = new Node(stn);
                foreach (var c in connections)
                {
                    var edge = new Edge();
                    edge.StartNodeID = stn;
                    edge.EndNodeID = c.station1;
                    // 边权统一为 1，因此最短路等价于最少跳数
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
        // 起点站点编号
        public int StartNodeID;
        // 终点站点编号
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
        /// <summary>
        /// 初始化起点节点的出边：为起点的每个直连节点设置初始权值（即一条边的权重），并把起点记入其已过节点表。
        /// </summary>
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
        /// <summary>
        /// Dijkstra 主流程：反复取"当前累积权值最小且未处理"的节点，松弛其出边更新到达各节点的最短权值与路径，
        /// 直至所有可达节点处理完毕，最后返回目标节点的规划结果。
        /// </summary>
        /// <param name="nodeList">全部节点</param>
        /// <param name="originID">起点站点</param>
        /// <param name="destID">终点站点</param>
        /// <returns>规划结果（含路径与总权值）；目标不可达时权值为 int.MaxValue</returns>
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
                    // 松弛：经当前节点到目标节点若更短，则更新权值与路径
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
        /// <summary>
        /// 从规划表 PlanCourse 中取出目标节点的 PassedPath 作为最终结果：
        /// 组装路径数组与总权值；目标不可达（权值为 int.MaxValue）时返回权值为 int.MaxValue 的空路径结果。
        /// </summary>
        /// <param name="planCourse">规划表</param>
        /// <param name="destID">终点站点</param>
        /// <returns>路径结果；目标节点不存在时返回 null</returns>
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
        /// <summary>
        /// 从规划表中选出"当前累积权值最小且尚未处理"的节点（Dijkstra 的取最小距离步骤）。
        /// 跳过起点与已处理节点；若所有节点都已处理，返回 null 表示规划结束。
        /// </summary>
        /// <param name="planCourse">规划表</param>
        /// <param name="nodeList">全部节点</param>
        /// <param name="originID">起点站点（跳过）</param>
        /// <returns>权值最小的未处理节点；无可用节点返回 null</returns>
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
        // 已过节点序列（不含终点）
        private int[] passedNodeIDs;
        // 路径总权值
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
