using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    /// <summary>
    /// 站点分组排队（路权/进站顺序）核心类，由 GlobalValues.GetQueueModel() 全局单例持有。
    /// 把站点按"组"划分，车辆进入某站点前须先申请该站点所属组并获得排位；pos==1 时才允许进站，避免多车抢同一工位。
    /// 内存状态：Queue2D 为二维队列，每个元素 PineList 表示一个组，组内按到达顺序保存 AGV 编号（每组最多 Cnt4EachQueue=16 台）。
    /// 出入队通过 toDoQueue 消息队列 + ToDoProcessFun 后台线程串行化处理，避免多线程直接改 Queue2D 造成竞争；
    /// Save2Db 负责把内存队列落库到 AgvQueueInfo（No01..No16 列）。
    /// </summary>
    public partial class QueueModel
    {
        // 保护 Queue2D / toDoQueue 的互斥锁
        private object lockObj = new object();
        // 每组最大可容纳的车辆数（对应 AgvQueueInfo.No01~No16）
        private const int Cnt4EachQueue = 16;
        // 待处理的出入队作业消息
        private Queue<QueueJobObj> toDoQueue = new Queue<QueueJobObj>();
        // 处理出入队消息的后台线程
        private Task toDoProcessTask;
        // 二维队列：每个 PineList 为一组，组内为已排队 AGV 编号
        private List<PineList> Queue2D;
        private LogClass logClass { get; set; }
        public QueueModel()
        {
            logClass = new LogClass("队列日志");
            InitObjs();
        }
        /// <summary>
        /// 初始化所有对象：从 AgvQueueInfo 表逐组还原内存队列 Queue2D，并启动出入队处理线程 ToDoProcessFun。
        /// </summary>
        public void InitObjs()
        {
            try
            {
                var queueList = GlobalValues.GetData().Query<AgvQueueInfo>();
                Queue2D = new List<PineList>(queueList.Count());
                var type = typeof(AgvQueueInfo);
                foreach (var q in queueList)
                {
                    InitQueue_Single(type, q);
                }
                toDoProcessTask = new Task(ToDoProcessFun, TaskCreationOptions.LongRunning);
                toDoProcessTask.Start();
            }
            catch (Exception ex)
            {
                logClass.Push($"初始化队列报错：{ex.Message}!");
            }
        }
        /// <summary>
        /// 把内存队列 Queue2D 落库到 AgvQueueInfo：按组号找到对应记录，依次把组内车辆写入 No01..No16。
        /// 未占用的位置统一写 0；写库前会先把组内所有位置清 0，避免残留旧值。
        /// </summary>
        /// <returns>恒返回 true（实际写库异常由 EF 层处理）</returns>
        public bool Save2Db()
        {
            Type tp = typeof(AgvQueueInfo);
            List<AgvQueueInfo> lists = new List<AgvQueueInfo>();
            for (int i = 0; i < Queue2D.Count; i++)
            {
                var qagvc = Queue2D[i];
                var qef = GlobalValues.GetData().FirstOrDefault<AgvQueueInfo>(x => x.groupid == qagvc.GroupID);
                if (qef == null) continue;
                int devcnt = qagvc.Count;
                //从内存中将queue拷贝到EF中
                int n = 0;
                for (; n < devcnt; n++)
                {
                    var p = tp.GetProperty($"No{n + 1:D2}");
                    p.SetValue(qef, qagvc[n]);
                }
                //无设备ID的位置清空为0
                for (; n < Cnt4EachQueue; n++)
                {
                    var p = tp.GetProperty($"No{n + 1:D2}");
                    p.SetValue(qef, 0);
                }
                lists.Add(qef);
            }
            GlobalValues.GetData().Update<AgvQueueInfo>(lists);
            return true;
        }

        /// <summary>
        /// 以"复制"方式导出当前内存队列为 AgvQueueInfo 列表（不改动数据库实体），供界面展示或快照使用。
        /// 仅复制 id/groupid/stations 与 No01..No16 车辆列，未占用位置补 0。
        /// </summary>
        /// <returns>内存队列对应的 AgvQueueInfo 快照列表</returns>
        public List<AgvQueueInfo> AgvQueueInfos()
        {
            Type tp = typeof(AgvQueueInfo);
            List<AgvQueueInfo> lists = new List<AgvQueueInfo>();
            for (int i = 0; i < Queue2D.Count; i++)
            {
                var qagvc = Queue2D[i];
                var qef = GlobalValues.GetData().FirstOrDefault<AgvQueueInfo>(x => x.groupid == qagvc.GroupID);
                var list = new AgvQueueInfo()
                {
                    id = qef.id,
                    groupid = qef.groupid,
                    stations = qef.stations,
                };
                int devcnt = qagvc.Count;
                //从内存中将queue拷贝到EF中
                int n = 0;
                for (; n < devcnt; n++)
                {
                    var p = tp.GetProperty($"No{n + 1:D2}");
                    p.SetValue(list, qagvc[n]);
                }
                //无设备ID的位置清空为0
                for (; n < Cnt4EachQueue; n++)
                {
                    var p = tp.GetProperty($"No{n + 1:D2}");
                    p.SetValue(list, 0);
                }
                lists.Add(list);
            }
            return lists;
        }


        /// <summary>
        /// 把内存队列还原到从数据库查出的 AgvQueueInfo 实体上（与 Save2Db 类似，但返回实体列表而不直接写库）。
        /// 供需要先修改再统一保存的场景使用。
        /// </summary>
        /// <returns>已填入内存队列数据的 AgvQueueInfo 实体列表</returns>
        public List<AgvQueueInfo> AgvQueueInfosOne()
        {
            Type tp = typeof(AgvQueueInfo);
            List<AgvQueueInfo> lists = new List<AgvQueueInfo>();
            for (int i = 0; i < Queue2D.Count; i++)
            {
                var qagvc = Queue2D[i];
                var qef = GlobalValues.GetData().FirstOrDefault<AgvQueueInfo>(x => x.groupid == qagvc.GroupID);
                int devcnt = qagvc.Count;
                //从内存中将queue拷贝到EF中
                int n = 0;
                for (; n < devcnt; n++)
                {
                    var p = tp.GetProperty($"No{n + 1:D2}");
                    p.SetValue(qef, qagvc[n]);
                }
                //无设备ID的位置清空为0
                for (; n < Cnt4EachQueue; n++)
                {
                    var p = tp.GetProperty($"No{n + 1:D2}");
                    p.SetValue(qef, 0);
                }
                lists.Add(qef);
            }
            return lists;
        }

        /// <summary>
        /// 释放某车在所有组中的排队，仅保留"当前站点所在组"的排队（通行后自动清理已离开区域的排队权）。
        /// 用于车辆移动后回收它离开的站点组，避免该车占着不再需要的组位。
        /// </summary>
        /// <param name="deviceid">AGV 编号</param>
        /// <param name="currentStation">车辆当前所在站点</param>
        public void ReleaseAllGroups4Device(int deviceid, int currentStation)
        {
            AgvStationInfo stationNet_EF = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == currentStation);
            // 找出"不包含当前站点所在组"且"包含该车"的所有组，逐个释放
            List<PineList> relases = Queue2D.FindAll(x => !stationNet_EF.grps.Contains(x.GroupID) && x.Contains(deviceid));
            lock (lockObj)
            {
                foreach (var relase in relases)
                {
                    Dequeue(deviceid, relase.GroupID);
                }
            }
        }
        /// <summary>
        /// 把该车在"所有组"中的排队全部清空（例如车辆下电/任务结束时的彻底释放）。
        /// </summary>
        /// <param name="deviceid">AGV 编号</param>
        public void ReleaseAllGroups4Device(int deviceid)
        {
            List<PineList> relases = Queue2D.FindAll(x => x.Contains(deviceid));
            lock (lockObj)
            {
                foreach (var relase in relases)
                {
                    Dequeue(deviceid, relase.GroupID);
                }
            }
        }
        /// <summary>
        /// 申请进入指定组排队：把一条 Enqueue 作业放入 toDoQueue，由后台线程串行执行入队。
        /// 重复消息会被去重（toDoQueue 中已存在则不再加入），grpid==0 直接忽略。
        /// </summary>
        /// <param name="deviceid">AGV 编号</param>
        /// <param name="grpid">组号</param>
        public void Enqueue(int deviceid, int grpid)
        {
            if (grpid == 0) return;
            QueueJobObj job = new QueueJobObj() { DeviceID = deviceid, QueueJobType = QueueJobEnum.Enqueue, GrpID = grpid };
            lock (lockObj)
            {
                if (!toDoQueue.Contains(job)) { toDoQueue.Enqueue(job); }
            }
        }
        /// <summary>
        /// 释放指定组的排队权：把一条 Dequeue 作业放入 toDoQueue，由后台线程串行执行出队。
        /// 重复消息去重，grpid==0 直接忽略。
        /// </summary>
        /// <param name="deviceid">AGV 编号</param>
        /// <param name="grpid">组号</param>
        public void Dequeue(int deviceid, int grpid)
        {
            if (grpid == 0) return;
            QueueJobObj job = new QueueJobObj() { DeviceID = deviceid, QueueJobType = QueueJobEnum.Dequeue, GrpID = grpid };
            lock (lockObj)
            {
                if (!toDoQueue.Contains(job)) { toDoQueue.Enqueue(job); }
            }
        }

        /// <summary>
        /// 从一条 AgvQueueInfo 记录还原单个组队列：依次读取 No01..No16，遇到 0 或非数字即停止（视为后续全空）。
        /// 还原顺序即排队先后顺序，下标越小排位越靠前。
        /// </summary>
        /// <param name="type">AgvQueueInfo 类型（用于反射取列）</param>
        /// <param name="list">数据库中的组记录</param>
        private void InitQueue_Single(Type type, AgvQueueInfo list)
        {
            var propName = "";
            PineList pl = new PineList(list.groupid, list.id, list.stations, Cnt4EachQueue);
            for (int i = 1; i <= Cnt4EachQueue; i++)
            {
                propName = $"No{i:D2}";
                var proInfo = type.GetProperty(propName);
                var devStr = proInfo.GetValue(list)?.ToString();
                var isSucceed = int.TryParse(devStr, out int devid);
                if (isSucceed && devid != 0)
                {
                    pl.Add(devid);
                }
                else
                {
                    // 遇到空位即结束，保证组内是连续有效的排队序列
                    break;
                }
            }
            Queue2D.Add(pl);
        }
        /// <summary>
        /// 按组号查找内存中的组队列，找不到返回 null。
        /// </summary>
        /// <param name="grpid">组号</param>
        /// <returns>对应组的 PineList；不存在则 null</returns>
        private PineList GetQueue(int grpid)
        {
            var list = Queue2D.Find((x) => x.GroupID == grpid);
            return list;
        }
        /// <summary>
        /// 入队、出队处理线程函数：循环从 toDoQueue 取作业并串行处理，队列为空时短暂延时。
        /// 所有对 Queue2D 的增删都集中在此线程（配合 lockObj），避免多线程并发修改。
        /// </summary>
        private void ToDoProcessFun()
        {
            while (GlobalValues.isClosing)
            {
                if (toDoQueue.Count == 0)
                {
                    Task.Delay(PineMath.MinTime).Wait();
                    continue;
                }
                lock (lockObj)
                {
                    var toDoItem = toDoQueue.Dequeue();
                    ToDoItemProcess(toDoItem);
                }
            }
        }
        /// <summary>
        /// 处理单条出入队作业（仅允许 ToDoProcessFun 线程调用）：
        /// Enqueue 在队尾追加（若组内不存在该车）；Dequeue 循环移除组内所有该车编号（去重，防止重复入队残留）。
        /// </summary>
        /// <param name="todoItem">待处理的作业消息</param>
        private void ToDoItemProcess(QueueJobObj todoItem)
        {
            var pineList = GetQueue(todoItem.GrpID);
            if (pineList == null) { return; }
            switch (todoItem.QueueJobType)
            {
                case QueueJobEnum.Enqueue:
                    if (!pineList.Contains(todoItem.DeviceID))
                    {
                        pineList.Add(todoItem.DeviceID);
                        //LogClass.Push($"组{pineList.GroupID}添加{todoItem.DeviceID}");
                    }
                    break;
                case QueueJobEnum.Dequeue:
                    // 循环删除以清理可能出现的重复编号
                    while (pineList.Contains(todoItem.DeviceID))
                    {
                        pineList.Remove(todoItem.DeviceID);
                        //LogClass.Push($"组{pineList.GroupID}删除{todoItem.DeviceID}");
                    }
                    break;
            }
        }


        /// <summary>
        /// 清空所有队列，谨慎使用（通常在系统复位/重启排空前调用）。
        /// </summary>
        public void ClearAllQueue()
        {
            lock (lockObj)
            {
                foreach (var q in Queue2D)
                {
                    q?.Clear();
                }

            }
        }
    }

    /// <summary>
    /// 排队作业消息：描述"哪台车对哪个组做入队还是出队"，作为 toDoQueue 的载荷由后台线程串行处理。
    /// 作为值类型（struct），其值相等性用于 toDoQueue.Contains 去重。
    /// </summary>
    public struct QueueJobObj
    {
        // AGV 编号
        public int DeviceID { get; set; }
        // 作业类型：入队/出队
        public QueueJobEnum QueueJobType { get; set; }
        // 组号
        public int GrpID { get; set; }
    }
    /// <summary>
    /// 排队作业类型：Enqueue=入队(申请排队权)，Dequeue=出队(释放排队权)。
    /// </summary>
    public enum QueueJobEnum
    {
        //添加
        [Description("添加")]
        Enqueue = 1,
        //删除
        [Description("删除")]
        Dequeue = 2,
    }

    /// <summary>
    /// 站点组队列：继承 List&lt;int&gt;，元素为排队的 AGV 编号（下标 0 为排位第一，即 pos==1）。
    /// 每组最多容纳 Cnt4EachQueue=16 台车；GroupID 为组号，GroupIndex 为组序号（对应 AgvQueueInfo.id），Stations 为组内站点串。
    /// </summary>
    public class PineList : List<int>
    {
        // 组序号（对应数据库 AgvQueueInfo.id）
        public int GroupIndex { get; set; }
        // 组号
        public int GroupID { get; set; }
        // 组内包含的站点串
        public string Stations { get; set; }
        public PineList(int groupID, int groupIndex, string stations, int capacity = 16) : base(capacity)
        {
            GroupID = groupID;
            GroupIndex = groupIndex;
            Stations = stations;
        }
    }
}
