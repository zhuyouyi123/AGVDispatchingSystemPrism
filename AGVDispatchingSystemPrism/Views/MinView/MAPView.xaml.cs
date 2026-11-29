using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using AGVDispatchingSystemPrism.Common;

namespace AGVDispatchingSystemPrism.Views
{
    /// <summary>
    /// MAPView.xaml 的交互逻辑
    /// </summary>
    public partial class MAPView : UserControl
    {

        static JObject jobject = null;
        static string paraStr = null;
        public MAPView()
        {
            InitializeComponent();
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            if (jobject == null || string.IsNullOrEmpty(paraStr))
            {
                this.MAPName.Children.Clear();
                LoadControls(this.MAPName, 0, GlobalValues.GetSetting().MapName);
                LoadControls(this.MAPName, GlobalValues.GetSetting().MapNameHeight, GlobalValues.GetSetting().MapName);
            }
        }

        private void LoadControls(Canvas canvas, double height,string mapName)
        {
            float StationProportionX = GlobalValues.GetSetting().StationProportionX;
            float StationProportionY = GlobalValues.GetSetting().StationProportionY;
            if (!File.Exists(mapName)) return;
            if (jobject == null || string.IsNullOrEmpty(paraStr))
            {
                StreamReader sr = new StreamReader(mapName);
                paraStr = sr.ReadToEnd();
                sr.Close();
                jobject = (JObject)JsonConvert.DeserializeObject(paraStr);
            }
            //路线
            if (jobject.ContainsKey("advancedCurveList"))
            {
                RoutesCurve routes = JsonConvert.DeserializeObject<RoutesCurve>(paraStr);
                routes = JsonConvert.DeserializeObject<RoutesCurve>(paraStr);
                foreach (RouteClass routeClass in routes.advancedCurveList)
                {
                    Line line = new Line();
                    line.Stroke = ColorProcess.Route;
                    line.StrokeThickness = 8;
                    line.Opacity =1;
                    line.X1 = Math.Abs((routeClass.startPos.pos.x + GlobalValues.GetSetting().OffsetX) * StationProportionX);
                    line.X2 = Math.Abs((routeClass.endPos.pos.x + GlobalValues.GetSetting().OffsetX) * StationProportionX);
                    line.Y1 = Math.Abs((routeClass.startPos.pos.y - GlobalValues.GetSetting().OffsetY) * StationProportionY) + height;
                    line.Y2 = Math.Abs((routeClass.endPos.pos.y - GlobalValues.GetSetting().OffsetY) * StationProportionY) + height;

                    Line line1 = new Line();
                    line1.Stroke = ColorProcess.Route1;
                    line1.StrokeThickness = 10;
                    line1.Opacity = 1;
                    line1.X1 = line.X1;
                    line1.X2 = line.X2;
                    line1.Y1 = line.Y1;
                    line1.Y2 = line.Y2;
                    canvas.Children.Add(line1);
                    canvas.Children.Add(line);
                   
                }
            }
            //站点点位
            if (jobject.ContainsKey("advancedPointList"))
            {
                Stations s = JsonConvert.DeserializeObject<Stations>(paraStr);
                Style lmstyle = (Style)this.FindResource("LMStyle");
                Style topcpstyle = (Style)this.FindResource("TopCPStyle");
                Style rightcpstyle = (Style)this.FindResource("RightCPStyle");
                Style leftcpStyle = (Style)this.FindResource("LeftCPStyle");
                Style apstyle = (Style)this.FindResource("APStyle");
                foreach (StationClass stationClass in s.advancedPointList)
                {
                    Label label = new Label();
                    if (stationClass.instanceName.Contains("CP"))
                    {
                        double dir = Math.Abs(stationClass.dir);
                        if(dir>=3.14||dir<0.75)
                        {
                            label.Style = leftcpStyle;
                        }
                        else if (dir>=1.5)
                        {
                            label.Style = rightcpstyle;
                        }
                        else
                        {
                            label.Style = stationClass.dir<0? apstyle: topcpstyle;
                        }
                        Canvas.SetLeft(label, Math.Abs((stationClass.pos.x+ GlobalValues.GetSetting().OffsetX) * StationProportionX) - 10);
                        Canvas.SetTop(label, Math.Abs((stationClass.pos.y- GlobalValues.GetSetting().OffsetY) * StationProportionY) - 10 + height);
                    }
                    else if (stationClass.instanceName.Contains("AP"))
                    {
                        label.Style = apstyle;
                        Canvas.SetLeft(label, Math.Abs((stationClass.pos.x + GlobalValues.GetSetting().OffsetX) * StationProportionX)-8);
                        Canvas.SetTop(label, Math.Abs((stationClass.pos.y - GlobalValues.GetSetting().OffsetY) * StationProportionY)-8 + height);
                    }
                    else
                    {
                        label.Style = lmstyle;
                        Canvas.SetLeft(label, Math.Abs((stationClass.pos.x + GlobalValues.GetSetting().OffsetX) * StationProportionX) - 6);
                        Canvas.SetTop(label, Math.Abs((stationClass.pos.y - GlobalValues.GetSetting().OffsetY) * StationProportionY) - 6 + height);
                    }
                    label.Content = stationClass.instanceName;
                    canvas.Children.Add(label);
                }
            }
        }
    }


}
