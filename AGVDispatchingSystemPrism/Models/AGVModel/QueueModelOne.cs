using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    public partial class AGVQueueModel
    {
        LogClass logClass { get; set; }
        public AGVQueueModel()
        {
            LoadQueueNetwork();
        }
        /// <summary>
        /// 加载
        /// </summary>
        private void LoadQueueNetwork()
        {
            var aqs = GlobalValues.GetData().Query<AgvQueueInfo>();
            pineLists = new List<PineList>();
            foreach (var item in aqs)
            {
                PineList pineList = new PineList(item);
                pineLists.Add(pineList);
            }
            logClass = new LogClass("队列日志");
        }
        /// <summary>
        /// 获取内存数据
        /// </summary>
        /// <returns></returns>
        public List<AgvQueueInfo> AgvQueueInfos()
        {
            Type tp = typeof(AgvQueueInfo);
            List<AgvQueueInfo> lists = new List<AgvQueueInfo>();
            var plists =GetPineLists();
            for (int i = 0; i < plists.Count; i++)
            {
                var qagvc = plists[i];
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
                for (; n < 16; n++)
                {
                    var p = tp.GetProperty($"No{n + 1:D2}");
                    p.SetValue(list, 0);
                }
                lists.Add(list);
            }
            return lists;
        }
        /// <summary>
        /// 保存
        /// </summary>
        /// <returns></returns>
        public bool Save2Db()
        {

            List<AgvQueueInfo> lists = AgvQueueInfos();
            GlobalValues.GetData().Update<AgvQueueInfo>(lists);
            return true;
        }
      
        /// <summary>
        /// 除站点之外所有组都释放掉
        /// </summary>
        /// <param name="devid"></param>
        /// <param name="station"></param>
        public void ReleaseAllGroups4Device(int devid, int station)
        {
            var list = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == station);
            if (list != null)
            {
                QueryPositionSix(list.grps, devid);
            }
        }
        /// <summary>
        /// 路过站点释放队列
        /// </summary>
        /// <param name="devid"></param>
        /// <param name="Path_Left"></param>
        /// <param name="Path_Passed"></param>
        public void ReleaseStation(int devid,  List<int> DicLeft, List<int> DicPassed)
        {
            List<int> PathLeftList = GetGroupFromStation(DicLeft);
            List<int> PathPassedList = GetGroupFromStation(DicPassed);
            foreach (int Passed in PathPassedList)
            {
                if (!PathLeftList.Contains(Passed))
                {
                    QueryPositionFive(Passed, devid, false);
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
                        if (!lists.Contains(id))
                        {
                            lists.Add(id);
                        }
                    }
                }
            }
            return lists;
        }
    }
}
