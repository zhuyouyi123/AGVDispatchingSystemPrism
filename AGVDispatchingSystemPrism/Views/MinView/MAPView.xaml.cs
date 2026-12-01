using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Shapes;

namespace AGVDispatchingSystemPrism.Views
{
    /// <summary>
    /// 首页地图底图视图，对应 MAPViewModel（该 ViewModel 仅作图元占位，不含数据）。
    /// 地图点位与线路全部来自数据库：agvstationinfo（站点表）+ agvstationnetinfo（站点关系表），
    /// 在 Loaded 时绘制到画布上，并同步计算地图范围 GlobalValues.MapRect 供 HomeView 定位缩放。
    /// </summary>
    public partial class MAPView : UserControl
    {
        /// <summary>
        /// 构造函数：调用 InitializeComponent 加载 XAML 中定义的界面。
        /// </summary>
        public MAPView()
        {
            InitializeComponent();
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            //视图每次重建都要重画，否则从别的页面切回来地图会空
            this.MAPName.Children.Clear();
            GlobalValues.MapRect = Rect.Empty;
            LoadMapFromDb(this.MAPName);
        }

        private void LoadMapFromDb(Canvas canvas)
        {
            try
            {
                List<AgvStationInfo> stations = GlobalValues.GetAgvStationInfos();
                if (stations == null || stations.Count == 0)
                {
                    GrowlModel.Error("站点表 agvstationinfo 没有数据，首页无法绘制地图！");
                    return;
                }

                //站点号 -> 站点，重复站点号只取第一个
                Dictionary<int, AgvStationInfo> stationDic = new Dictionary<int, AgvStationInfo>();
                foreach (AgvStationInfo station in stations)
                {
                    if (!stationDic.ContainsKey(station.station))
                    {
                        stationDic.Add(station.station, station);
                    }
                }

                double minX = double.MaxValue, maxX = double.MinValue, minY = double.MaxValue, maxY = double.MinValue;

                //线路：站点关系表，站点0 -> 站点1
                //同时记录哪些站点是有线路的，没线路的孤立站点不显示
                List<AgvStationNetInfo> nets = GlobalValues.GetAgvStationNetInfos();
                HashSet<int> lineStations = new HashSet<int>();
                if (nets != null)
                {
                    foreach (AgvStationNetInfo net in nets)
                    {
                        AgvStationInfo from, to;
                        if (!stationDic.TryGetValue(net.station0, out from)) continue;
                        if (!stationDic.TryGetValue(net.station1, out to)) continue;

                        lineStations.Add(net.station0);
                        lineStations.Add(net.station1);

                        double x1, y1, x2, y2;
                        GlobalValues.MapToCanvas(from.x, from.y, out x1, out y1);
                        GlobalValues.MapToCanvas(to.x, to.y, out x2, out y2);

                        //底层粗线 + 上层细线，做出描边效果
                        Line back = new Line();
                        back.Stroke = ColorProcess.Route1;
                        back.StrokeThickness = 10;
                        back.X1 = x1;
                        back.Y1 = y1;
                        back.X2 = x2;
                        back.Y2 = y2;
                        canvas.Children.Add(back);

                        Line front = new Line();
                        front.Stroke = ColorProcess.Route;
                        front.StrokeThickness = 8;
                        front.X1 = x1;
                        front.Y1 = y1;
                        front.X2 = x2;
                        front.Y2 = y2;
                        canvas.Children.Add(front);

                        minX = Math.Min(minX, Math.Min(x1, x2));
                        maxX = Math.Max(maxX, Math.Max(x1, x2));
                        minY = Math.Min(minY, Math.Min(y1, y2));
                        maxY = Math.Max(maxY, Math.Max(y1, y2));
                    }
                }

                //站点：绿色小圆点。只画站点关系表里出现过的站点，孤立站点（没有线路）不画
                Style stationStyle = (Style)this.FindResource("LMStyle");
                foreach (AgvStationInfo station in stationDic.Values)
                {
                    if (lineStations.Count > 0 && !lineStations.Contains(station.station)) continue;

                    double px, py;
                    GlobalValues.MapToCanvas(station.x, station.y, out px, out py);

                    Label label = new Label();
                    label.Style = stationStyle;
                    label.Content = station.station;
                    Canvas.SetLeft(label, px - 5);
                    Canvas.SetTop(label, py - 5);
                    canvas.Children.Add(label);

                    minX = Math.Min(minX, px);
                    maxX = Math.Max(maxX, px);
                    minY = Math.Min(minY, py);
                    maxY = Math.Max(maxY, py);
                }

                if (maxX > minX && maxY > minY)
                {
                    //多留 20px 边距，缩放后边缘不会贴着窗体
                    GlobalValues.MapRect = new Rect(minX - 20, minY - 20, maxX - minX + 40, maxY - minY + 40);
                }
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"绘制地图报错：{ex.Message}！");
            }
        }
    }
}
