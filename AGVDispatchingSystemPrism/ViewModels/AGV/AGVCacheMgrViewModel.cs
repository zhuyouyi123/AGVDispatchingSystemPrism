using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Models;
using Prism.Regions;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.ViewModels
{
    public class AGVCacheMgrViewModel : BaseViewModel<CacheStatusClass>
    {

        public AGVCacheMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }
        public override void BtnOne()
        {
            AgvLocationInfo agvLocationInfo = null;
            try
            {
                List<CacheStatusClass> cacheStatusClasses = new List<CacheStatusClass>();
                var lightCaches = GlobalValues.GetAgvLocationInfos().Where(x =>!string.IsNullOrEmpty(x.points)&&x.pointscount==5);
                foreach (var cache in lightCaches)
                {
                    agvLocationInfo = cache;
                    var points = StringProcess.SplitInt(cache.points).ToList();//plc点位集合
                    if (points.Count < cache.pointscount) continue;
                    CacheStatusClass cacheStatusClass = new CacheStatusClass();
                    cacheStatusClass.devid = cache.devid;
                    bool isdoconnect=GlobalValues.IsConnected(points[0]);
                    cacheStatusClass.isconnect= isdoconnect==true? "【通讯正常】" : "_";
                    bool? ismaterial = GlobalValues.ProcessPoint(points[0], ReadOrWriteType.Read, true, out object v1);
                    cacheStatusClass.ismaterial = ismaterial == true ? "【有料】" : "_";
                    bool? isrelease = GlobalValues.ProcessPoint(points[1], ReadOrWriteType.Read, true, out object v2);
                    cacheStatusClass.isrelease = isrelease == true ? "【松开信号】" : "_";
                    bool? isreleaseplace = GlobalValues.ProcessPoint(points[2], ReadOrWriteType.Read, true, out object v3);
                    cacheStatusClass.isreleaseplace = isreleaseplace == true ? "【松开到位】" : "_";
                    bool? isclamp = GlobalValues.ProcessPoint(points[3], ReadOrWriteType.Read, true, out object v4);
                    cacheStatusClass.isclamp = isclamp == true ? "【夹紧信号】" : "_";
                    bool? isclampplace = GlobalValues.ProcessPoint(points[4], ReadOrWriteType.Read, true, out object v5);
                    cacheStatusClass.isclampplace = isclampplace == true ? "【夹紧到位】" : "_";
                    var tm = GlobalValues.GetData().FirstOrDefault<TaskMaterialInfo>(x => x.agvlocationinfoid == cache.id);
                    cacheStatusClass.isfull = tm != null ? "有物料信息" : "_";
                    cacheStatusClasses.Add(cacheStatusClass);
                }
                Lists.Clear();
                Lists.AddRange(cacheStatusClasses);
                hisls.Clear();
                hisls.AddRange(cacheStatusClasses);
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"刷新-{agvLocationInfo.devid} 失败：{ex.Message}！");
            }
        }
        public override void BtnEleven(object obj)
        {
            try
            {
                string value = $"{obj}";
                var querylists = hisls.Where(x => x.devid.Contains(value));
                Lists.Clear();
                Lists.AddRange(querylists);
                GrowlModel.Success($"模糊查询-{obj}成功！");
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"模糊查询-{obj}失败：{ex.Message}！");
            }
        }
    }

    public class CacheStatusClass
    {
        /// <summary>
        /// 设备编号
        /// </summary>
        public string devid { get; set; }
        /// <summary>
        /// 是否连接
        /// </summary>
        public string isconnect { get; set; }
        /// <summary>
        /// 是否有料
        /// </summary>
        public string ismaterial { get; set; }
        /// <summary>
        /// 是否松开信号
        /// </summary>
        public string isrelease { get; set; }
        /// <summary>
        /// 是否松开到位
        /// </summary>
        public string isreleaseplace { get; set; }
        /// <summary>
        /// 是否夹紧
        /// </summary>
        public string isclamp { get; set; }
        /// <summary>
        /// 是否夹紧到位
        /// </summary>
        public string isclampplace { get; set; }
        /// <summary>
        ///数据信息
        /// </summary>
        public string isfull { get; set; }
    }


    public class CacheStatusOneClass
    {
        /// <summary>
        /// 设备编号
        /// </summary>
        public string devid { get; set; }
        /// <summary>
        /// 是否连接
        /// </summary>
        public string isconnect { get; set; }
        /// <summary>
        /// 光电检测1
        /// </summary>
        public string isfull1 { get; set; }
        /// <summary>
        /// 光电检测2
        /// </summary>
        public string isfull2 { get; set; }
        /// <summary>
        /// 按钮1 黄色
        /// </summary>
        public string isbtn { get; set; }
        /// <summary>
        /// 按钮2 绿色
        /// </summary>
        public string isbtn2 { get; set; }
        /// <summary>
        /// 红灯
        /// </summary>
        public string isred { get; set; }
        /// <summary>
        /// 黄灯
        /// </summary>
        public string isyellow { get; set; }
        /// <summary>
        /// 绿灯
        /// </summary>
        public string isgreen { get; set; }
        /// <summary>
        ///数据信息
        /// </summary>
        public string isfull3 { get; set; }
    }
}
