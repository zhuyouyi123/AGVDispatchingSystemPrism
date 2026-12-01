using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using Microsoft.Win32;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using Prism.Regions;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.ViewModels
{
    /// <summary>
    /// 地图导入页面：把 .smap 地图文件（JSON 格式的 advancedCurveList 路线 + advancedPointList 站点）
    /// 解析成系统的站点表 AgvStationInfo 与站间路线表 AgvStationNetInfo。
    /// 典型流程：选择文件(BtnOne) → 加载地图数据(BtnTwo) 预览站点/路线 → 写入数据(BtnThree) 落库；清空数据(BtnFour) 可整表清空。
    /// 注意：写入时会先删除整张路线表，再逐条重建，属于覆盖式导入。
    /// </summary>
    public class AGVMapImportViewModel : BaseViewModel<AgvMapTypeInfo>
    {

        private string filePath;

        /// <summary>
        /// 当前选中的地图文件完整路径（界面顶部显示，未选时为"请选择文件"）。
        /// </summary>
        public string FilePath
        {
            get { return filePath; }
            set { filePath = value; RaisePropertyChanged(); }
        }


        private ObservableCollection<RoutePointClass> routePointLists;
        /// <summary>
        /// 从地图文件解析出的路线集合（起点站-终点站），供界面预览、供写入时生成站间路线。
        /// </summary>
        public ObservableCollection<RoutePointClass> RoutePointLists
        {
            get { return routePointLists; }
            set { routePointLists = value; RaisePropertyChanged(); }
        }


        private ObservableCollection<StationPointClass> stationPointLists;
        /// <summary>
        /// 从地图文件解析出的站点集合（点位名与坐标），供界面预览、供写入时生成站点。
        /// </summary>
        public ObservableCollection<StationPointClass> StationPointLists
        {
            get { return stationPointLists; }
            set { stationPointLists = value; RaisePropertyChanged(); }
        }
        /// <summary>
        /// 构造函数：初始化文件路径占位文案，并创建空的路线/站点预览集合（本页不在构造时读库）。
        /// </summary>
        public AGVMapImportViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            FilePath = "请选择文件";
            RoutePointLists = new ObservableCollection<RoutePointClass>();
            StationPointLists= new ObservableCollection<StationPointClass>();
        }

        /// <summary>
        /// 选择文件按钮(BtnOne)：弹出文件对话框，只允许选择 *.smap 地图文件，选中后把完整路径写入 FilePath 供后续加载。
        /// </summary>
        public override void BtnOne()
        {
            lock ("BtnOne")
            {
                try
                {
                    OpenFileDialog openFileDialog = new OpenFileDialog();
                    openFileDialog.DefaultExt = "*.smap";
                    openFileDialog.Filter = "*|*.smap";
                    openFileDialog.Title = "请选择smap格式的地图文件!";
                    if (openFileDialog.ShowDialog() == true)
                    {
                        FilePath = openFileDialog.FileName;
                        GrowlModel.Success($"选择文件成功!");
                    }
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"选择文件报错：{ex.Message}！");
                }
            }
        }

        /// <summary>
        /// 加载地图数据按钮(BtnTwo)：读取 FilePath 指向的 smap 文件并按 JSON 解析，
        /// 分别填充路线预览 RoutePointLists（advancedCurveList）与站点预览 StationPointLists（advancedPointList），此步只解析不落库。
        /// </summary>
        public override void BtnTwo()
        {
            lock ("BtnTwo")
            {
                try
                {
                    StreamReader sr = new StreamReader(FilePath);
                    var paraStr = sr.ReadToEnd();
                    sr.Close();
                    // 先转 JObject 判断文件里包含哪些段，再按段反序列化，兼容缺少某段的文件
                    JObject jo = (JObject)JsonConvert.DeserializeObject(paraStr);
                    RoutePointLists.Clear();
                    if (jo.ContainsKey("advancedCurveList"))
                    {
                        // 路线：以"起点-终点"实例名作为显示名
                        RoutesCurve routesCurve = JsonConvert.DeserializeObject<RoutesCurve>(paraStr);
                        foreach (var routeClass in routesCurve.advancedCurveList)
                        {
                            RoutePointClass routePointClass = new RoutePointClass()
                            {
                                name = $"{routeClass.startPos.instanceName}-{routeClass.endPos.instanceName}",
                                startPos = routeClass.startPos.instanceName,
                                endPos = routeClass.endPos.instanceName,
                            };
                            RoutePointLists.Add(routePointClass);
                        }
                    }

                    StationPointLists.Clear();
                    if (jo.ContainsKey("advancedPointList"))
                    {
                        // 站点：读取点位实例名与 x/y 坐标
                        Stations stations = JsonConvert.DeserializeObject<Stations>(paraStr);
                        foreach (var stationClass in stations.advancedPointList)
                        {
                            StationPointClass stationPointClass = new StationPointClass()
                            {
                                instanceName = stationClass.instanceName,
                                x = stationClass.pos.x,
                                y = stationClass.pos.y,
                            };
                            StationPointLists.Add(stationPointClass);
                        }
                    }
                    GrowlModel.Success($"加载地图数据成功!");
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"加载地图数据报错：{ex.Message}！");
                }
            }
        }

        /// <summary>
        /// 写入数据按钮(BtnThree)：把当前预览的路线与站点落库。
        /// 1) 先整表清空 AgvStationNetInfo，再按路线预览逐条写入起点/终点站；
        /// 2) 再按站点预览逐条写入/更新 AgvStationInfo（已存在的站点只更新坐标，保留下方注释说明的前后置站点不覆盖）。
        /// </summary>
        public override void BtnThree()
        {
            lock ("BtnThree")
            {
                try
                {
                    // 覆盖式导入：先删掉整张路线表，再全量重建
                    GlobalValues.GetData().Delete<AgvStationNetInfo>();
                    foreach (var routePoint in RoutePointLists)
                    {
                        AgvStationNetInfo stationNet_EF = new AgvStationNetInfo();
                        // 点位名形如"LM123"，去掉前 2 位前缀后取数字作为站点编号
                        stationNet_EF.station0 = int.Parse(routePoint.startPos.Remove(0, 2));
                        stationNet_EF.station1 = int.Parse(routePoint.endPos.Remove(0, 2));
                        GlobalValues.GetData().Insert<AgvStationNetInfo>(stationNet_EF);
                    }
                    foreach (var stationPoint in StationPointLists)
                    {
                        AgvStationInfo station_EF = new AgvStationInfo();
                        station_EF.station = int.Parse(stationPoint.instanceName.Remove(0, 2));
                        station_EF.x = stationPoint.x;
                        station_EF.y = stationPoint.y;
                        // 从前置路线（终点为该站）推断前置站点
                        var front = RoutePointLists.FirstOrDefault(x => x.endPos == stationPoint.instanceName);
                        if (front != null)
                        {
                            station_EF.frontsite = int.Parse(front.startPos.Remove(0, 2));
                        }
                        // 从后置路线（起点为该站）推断后置站点
                        var back = RoutePointLists.FirstOrDefault(x => x.startPos == stationPoint.instanceName);
                        if (back != null)
                        {
                            station_EF.backsite = int.Parse(back.endPos.Remove(0, 2));
                        }

                        // 默认每个站点自成一组（后续可在站点管理里改分组）
                        station_EF.groups = $"{station_EF.station}";
                        var agvstationinfo = GlobalValues.GetData().FirstOrDefault<AgvStationInfo>(x => x.station == station_EF.station);
                        if (agvstationinfo == null)
                        {
                            GlobalValues.GetData().Insert<AgvStationInfo>(station_EF);
                        }
                        else
                        {
                            // 已存在的站点仅更新坐标
                            agvstationinfo.x = station_EF.x;
                            agvstationinfo.y = station_EF.y;
                            ////注意修改站点前后置站点  20260716注释
                            //agvstationinfo.frontsite = station_EF.frontsite;
                            //agvstationinfo.backsite = station_EF.backsite;
                            GlobalValues.GetData().Update<AgvStationInfo>(agvstationinfo);
                        }
                    }
                    GrowlModel.Success($"写入数据成功!");
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"写入数据报错：{ex.Message}!");
                }
            }
        }


        /// <summary>
        /// 清空数据按钮(BtnFour)：清空站间路线表、站点表与排队表（AgvStationNetInfo/AgvStationInfo/AgvQueueInfo），
        /// 用于重新导入地图前彻底清理旧数据，操作不可恢复。
        /// </summary>
        public override void BtnFour()
        {
            lock ("BtnFour")
            {
                try
                {
                    // 依次整表清空：路线 → 站点 → 排队（排队依赖站点分组，需一并清掉）
                    GlobalValues.GetData().Delete<AgvStationNetInfo>();
                    GlobalValues.GetData().Delete<AgvStationInfo>();
                    GlobalValues.GetData().Delete<AgvQueueInfo>();
                    GrowlModel.Success($"清空数据成功!");
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"清空数据报错：{ex.Message}!");
                }
            }
        }
    }
}
