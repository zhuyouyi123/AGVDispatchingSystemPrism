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
    /// <summary>
    /// 缓存架状态监控页面（数据源为库位表 AgvLocationInfo 中的夹紧式料架）。
    /// 只取 points 点位串非空且 pointscount==5 的库位，逐点位读取 PLC 实时信号，
    /// 展示通讯状态、有料、松开/夹紧信号与到位状态，并提示该库位是否已有物料任务信息。
    /// 页面为只读监控：刷新(BtnOne) 重新采集一次实时状态，搜索框(BtnEleven) 在本次快照中按设备编号过滤。
    /// </summary>
    public class AGVCacheMgrViewModel : BaseViewModel<CacheStatusClass>
    {

        /// <summary>
        /// 构造函数：基类绑定命令后立即调用 BtnOne 采集一次缓存架实时状态。
        /// </summary>
        public AGVCacheMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }
        /// <summary>
        /// 刷新按钮(BtnOne)：筛选出配置了 5 个 PLC 点位的缓存库位，依次读取
        /// 有料/松开信号/松开到位/夹紧信号/夹紧到位 5 路 DI，并查询 TaskMaterialInfo 判断库位是否已有物料台账；
        /// 结果同时写入界面列表 Lists 和快照 hisls（供搜索使用）。读取过程中任一点位异常会中断并提示失败的设备编号。
        /// </summary>
        public override void BtnOne()
        {
            AgvLocationInfo agvLocationInfo = null;
            try
            {
                List<CacheStatusClass> cacheStatusClasses = new List<CacheStatusClass>();
                // 仅处理配置了 5 个点位的夹紧式缓存架，其他普能库位不在本页展示
                var lightCaches = GlobalValues.GetAgvLocationInfos().Where(x =>!string.IsNullOrEmpty(x.points)&&x.pointscount==5);
                foreach (var cache in lightCaches)
                {
                    agvLocationInfo = cache;
                    var points = StringProcess.SplitInt(cache.points).ToList();//plc点位集合
                    // 点位数量不足 5 个说明配置不完整，跳过该缓存架
                    if (points.Count < cache.pointscount) continue;
                    CacheStatusClass cacheStatusClass = new CacheStatusClass();
                    cacheStatusClass.devid = cache.devid;
                    // 第 1 点位兼作通讯检测点，连不上则标记通讯异常
                    bool isdoconnect=GlobalValues.IsConnected(points[0]);
                    cacheStatusClass.isconnect= isdoconnect==true? "【通讯正常】" : "_";
                    // 以下 5 路按位读取：有料、松开信号、松开到位、夹紧信号、夹紧到位，为 true 才显示文案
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
                    // 是否有物料任务关联到该库位，存在即认为库位台账已占用
                    var tm = GlobalValues.GetData().FirstOrDefault<TaskMaterialInfo>(x => x.agvlocationinfoid == cache.id);
                    cacheStatusClass.isfull = tm != null ? "有物料信息" : "_";
                    cacheStatusClasses.Add(cacheStatusClass);
                }
                Lists.Clear();
                Lists.AddRange(cacheStatusClasses);
                // 保存一份快照，供搜索时在本地过滤，避免为搜索重新读 PLC
                hisls.Clear();
                hisls.AddRange(cacheStatusClasses);
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"刷新-{agvLocationInfo.devid} 失败：{ex.Message}！");
            }
        }
        /// <summary>
        /// 搜索框(BtnEleven)：在上一次刷新得到的快照 hisls 中，按设备编号"包含"匹配过滤列表（本地筛选，不重新读 PLC）。
        /// </summary>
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

    /// <summary>
    /// 缓存架行视图模型：把一台夹紧式缓存架的 5 路 PLC 点位状态转换成界面展示用的中文文案。
    /// </summary>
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


    /// <summary>
    /// 缓存架（光电/按钮/三色灯型）行视图模型：用于展示带光电检测、按钮与红黄绿三色灯的另一类缓存架状态。
    /// </summary>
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
