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
    public class AGVMapImportViewModel : BaseViewModel<AgvMapTypeInfo>
    {

        private string filePath;

        public string FilePath
        {
            get { return filePath; }
            set { filePath = value; RaisePropertyChanged(); }
        }


        private ObservableCollection<RoutePointClass> routePointLists;
        public ObservableCollection<RoutePointClass> RoutePointLists
        {
            get { return routePointLists; }
            set { routePointLists = value; RaisePropertyChanged(); }
        }


        private ObservableCollection<StationPointClass> stationPointLists;
        public ObservableCollection<StationPointClass> StationPointLists
        {
            get { return stationPointLists; }
            set { stationPointLists = value; RaisePropertyChanged(); }
        }
        public AGVMapImportViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            FilePath = "请选择文件";
            RoutePointLists = new ObservableCollection<RoutePointClass>();
            StationPointLists= new ObservableCollection<StationPointClass>();
        }

        /// <summary>
        /// 选择文件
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
        /// 加载地图数据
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
                    JObject jo = (JObject)JsonConvert.DeserializeObject(paraStr);
                    RoutePointLists.Clear();
                    if (jo.ContainsKey("advancedCurveList"))
                    {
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
        /// 写入数据
        /// </summary>
        public override void BtnThree()
        {
            lock ("BtnThree")
            {
                try
                {
                    GlobalValues.GetData().Delete<AgvStationNetInfo>();
                    foreach (var routePoint in RoutePointLists)
                    {
                        AgvStationNetInfo stationNet_EF = new AgvStationNetInfo();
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
                        var front = RoutePointLists.FirstOrDefault(x => x.endPos == stationPoint.instanceName);
                        if (front != null)
                        {
                            station_EF.frontsite = int.Parse(front.startPos.Remove(0, 2));
                        }
                        var back = RoutePointLists.FirstOrDefault(x => x.startPos == stationPoint.instanceName);
                        if (back != null)
                        {
                            station_EF.backsite = int.Parse(back.endPos.Remove(0, 2));
                        }

                        station_EF.groups = $"{station_EF.station}";
                        var agvstationinfo = GlobalValues.GetData().FirstOrDefault<AgvStationInfo>(x => x.station == station_EF.station);
                        if (agvstationinfo == null)
                        {
                            GlobalValues.GetData().Insert<AgvStationInfo>(station_EF);
                        }
                        else
                        {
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
        /// 清空数据
        /// </summary>
        public override void BtnFour()
        {
            lock ("BtnFour")
            {
                try
                {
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
