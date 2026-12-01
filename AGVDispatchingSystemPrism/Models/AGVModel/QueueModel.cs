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
    public partial class QueueModel
    {
        private object lockObj = new object();
        private const int Cnt4EachQueue = 16;
        private Queue<QueueJobObj> toDoQueue = new Queue<QueueJobObj>();
        private Task toDoProcessTask;
        private List<PineList> Queue2D;
        private LogClass logClass { get; set; }
        public QueueModel()
        {
            logClass = new LogClass("队列日志");
            InitObjs();
        }
        /// <summary>
        /// 初始化所有对象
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
        /// 保存
        /// </summary>
        /// <returns></returns>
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
        /// 把队列当前站点所在组之外的设备编号都清空
        /// </summary>
        /// <param name="deviceid"></param>
        /// <param name="currentStation"></param>
        public void ReleaseAllGroups4Device(int deviceid, int currentStation)
        {
            AgvStationInfo stationNet_EF = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == currentStation);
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
        /// 把队列里面设备编号都清空
        /// </summary>
        /// <param name="deviceid"></param>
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
        public void Enqueue(int deviceid, int grpid)
        {
            if (grpid == 0) return;
            QueueJobObj job = new QueueJobObj() { DeviceID = deviceid, QueueJobType = QueueJobEnum.Enqueue, GrpID = grpid };
            lock (lockObj)
            {
                if (!toDoQueue.Contains(job)) { toDoQueue.Enqueue(job); }
            }
        }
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
        /// 从GetDataProcessClass()中加载单个List
        /// </summary>
        /// <param name="type"></param>
        /// <param name="list"></param>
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
                    break;
                }
            }
            Queue2D.Add(pl);
        }
        private PineList GetQueue(int grpid)
        {
            var list = Queue2D.Find((x) => x.GroupID == grpid);
            return list;
        }
        /// <summary>
        /// 入队、出队处理线程函数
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
        /// 只能由ToDoProcessFun线程函数调用，用于处理具体某一个设备的出入队事务
        /// </summary>
        /// <param name="todoItem"></param>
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
                    while (pineList.Contains(todoItem.DeviceID))
                    {
                        pineList.Remove(todoItem.DeviceID);
                        //LogClass.Push($"组{pineList.GroupID}删除{todoItem.DeviceID}");
                    }
                    break;
            }
        }


        /// <summary>
        /// 清空所有队列，谨慎使用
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

    public struct QueueJobObj
    {
        public int DeviceID { get; set; }
        public QueueJobEnum QueueJobType { get; set; }
        public int GrpID { get; set; }
    }
    public enum QueueJobEnum
    {
        //添加
        [Description("添加")]
        Enqueue = 1,
        //删除
        [Description("删除")]
        Dequeue = 2,
    }

    public class PineList : List<int>
    {
        public int GroupIndex { get; set; }
        public int GroupID { get; set; }
        public string Stations { get; set; }
        public PineList(int groupID, int groupIndex, string stations, int capacity = 16) : base(capacity)
        {
            GroupID = groupID;
            GroupIndex = groupIndex;
            Stations = stations;
        }
    }
}
