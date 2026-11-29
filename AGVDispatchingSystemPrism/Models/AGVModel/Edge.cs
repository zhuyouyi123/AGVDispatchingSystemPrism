using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RCSAlgorithm
{
    /// <summary>
    /// 有向边
    /// </summary>
    public class Edge
    {
        public string StartNodeID;
        public string EndNodeID;
        public double Weight;//权值，代价
    }
    /// <summary>
    /// 节点
    /// </summary>
    public class Node
    {
        private string iD;
        private List<Edge> edgeList;//Edge的集合－－出边表

        public Node(string id)
        {
            this.iD = id;
            this.edgeList = new List<Edge>();
        }

        #region property
        public string ID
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


        /// <summary>
        /// PassedPath 用于缓存计算过程中的到达某个节点的权值最小的路径
        /// </summary>
        public class PassedPath
        {
            private string curNodeID;
            private bool beProcessed;   //是否已被处理
            private double weight;        //累积的权值
            private List<string> passedIDList; //路径

            public PassedPath(string ID)
            {
                this.curNodeID = ID;
                this.weight = double.MaxValue;
                this.passedIDList = new List<string>();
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

            public string CurNodeID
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

            public List<string> PassedIDList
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
        public class PlanCourse
        {
            private Hashtable htPassedPath;

            #region ctor
            public PlanCourse(List<Node> nodeList, string originID, out Node originNode)
            {
                this.htPassedPath = new Hashtable();
                originNode = null;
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
                this.InitializeWeight(originNode);
            }

            private void InitializeWeight(Node originNode)
            {
                if (originNode == null || originNode.EdgeList == null || originNode.EdgeList.Count == 0)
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

            public PassedPath this[string nodeID]
            {
                get
                {
                    return (PassedPath)this.htPassedPath[nodeID];
                }
            }
        }
    }
}
