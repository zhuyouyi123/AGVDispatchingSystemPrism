using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Models;
using AGVDispatchingSystemPrism.Properties;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace AGVDispatchingSystemPrism.ViewModels
{
    public class PathViewModel : BaseMinViewModelTemplate
    {
        private AGVModel AGVModel { get; set; }
        public ObservableCollection<LineViewModel> LineViewModels { get; set; } = new ObservableCollection<LineViewModel>();

        public PathViewModel(AGVModel agvmodel)
        {
            AGVModel= agvmodel;
        }
        public void Path_Total(List<int> stations, double height = 0)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                try
                {

                    LineViewModels.Clear();
                    if (stations == null)
                    {
                        return;
                    }
                    int index = stations.Count;
                    AgvStationInfo station = new AgvStationInfo();
                    for (int i = 0; i < index; i++)
                    {
                        int number = stations[i];
                        var s = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == number);
                        if (s == null)
                        {
                            continue;
                        }
                        if (i != 0)
                        {
                            if (station.station != s.station)
                            {
                                LineViewModel lineViewModel = new LineViewModel();
                                double x1, y1, x2, y2;
                                GlobalValues.MapToCanvas(station.x, station.y, out x1, out y1, height);
                                GlobalValues.MapToCanvas(s.x, s.y, out x2, out y2, height);
                                lineViewModel.X1 = x1;
                                lineViewModel.Y1 = y1;
                                lineViewModel.X2 = x2;
                                lineViewModel.Y2 = y2;
                                lineViewModel.station1 = station.station;
                                lineViewModel.station2 = s.station;
                                lineViewModel.Stroke = ColorProcess.PathTotal;
                                LineViewModels.Add(lineViewModel);
                            }
                        }
                        station = s;
                    }

                }
                catch (Exception ex)
                {
                    AGVModel.logclass.Push($"加载路线出现错误：{ex.Message}!");
                    LineViewModels.Clear();
                }
            });
        }

        public void Path_Queued(int station)
        {
            LoadStroke(station, ColorProcess.PathQueued);
        }
        public void Path_Passed(int station)
        {
            LoadStroke(station, ColorProcess.PathPassed);
        }
        private void LoadStroke(int stations, Brush brush)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                LineViewModel lineViewModel = LineViewModels.FirstOrDefault(x => x.station2 == stations && x.Stroke != brush);
                if (lineViewModel == null) return;
                stations = LineViewModels.IndexOf(lineViewModel);
                for (int i = 0; i <= stations; i++)
                {
                    LineViewModels[i].Stroke = brush;
                }
            });
        }
        public void PathClear()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                LineViewModels.Clear();
            });
        }
    }
}
