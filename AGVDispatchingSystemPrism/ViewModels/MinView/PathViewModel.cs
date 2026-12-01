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
    /// <summary>
    /// 首页地图上的"车辆路径"图元 ViewModel（对应 PathView）。
    /// 把一台车规划的站点序列(stations)换算成画布坐标下的一串折线(LineViewModel)，
    /// 并通过改线段颜色区分状态：整条路线(PathTotal)、已排队(PathQueued)、已通过(PathPassed)。
    /// 每台 AGV 对应一个本对象，随 AGVModel 一起创建。
    /// </summary>
    public class PathViewModel : BaseMinViewModelTemplate
    {
        /// <summary>路径所属的 AGV 运行时模型（取其日志对象记录异常）</summary>
        private AGVModel AGVModel { get; set; }
        /// <summary>构成路径的所有线段，界面用 ItemsControl 绑定绘制</summary>
        public ObservableCollection<LineViewModel> LineViewModels { get; set; } = new ObservableCollection<LineViewModel>();

        /// <summary>
        /// 构造函数：绑定所属 AGV 模型。
        /// </summary>
        /// <param name="agvmodel">该路径对应的车辆</param>
        public PathViewModel(AGVModel agvmodel)
        {
            AGVModel= agvmodel;
        }

        /// <summary>
        /// 重绘整条路径：把站点号序列逐个转成画布坐标，相邻站点连成线段。
        /// </summary>
        /// <param name="stations">规划后的站点号序列，按车辆经过顺序排列</param>
        /// <param name="height">额外的纵向偏移（用于多车路径错开显示，避免重叠）</param>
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
                                //站点坐标从"地图坐标系"换算到"画布坐标系"：先加偏移量 Offset，再乘以站距比例 StationProportion
                                LineViewModel lineViewModel = new LineViewModel();
                                lineViewModel.X1 = Math.Abs((station.x + GlobalValues.GetSetting().OffsetX) * GlobalValues.GetSetting().StationProportionX);
                                lineViewModel.Y1 = Math.Abs((station.y - GlobalValues.GetSetting().OffsetY) * GlobalValues.GetSetting().StationProportionY) + height;
                                lineViewModel.X2 = Math.Abs((s.x + GlobalValues.GetSetting().OffsetX) * GlobalValues.GetSetting().StationProportionX);
                                lineViewModel.Y2 = Math.Abs((s.y - GlobalValues.GetSetting().OffsetY) * GlobalValues.GetSetting().StationProportionY) + height;
                                lineViewModel.station1 = station.station;
                                lineViewModel.station2 = s.station;
                                //全部先画成"整条路线"色，后续再按排队/通过逐段改色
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

        /// <summary>
        /// 把路径标记为"已排队"：从起点到该站点为止的线段统一改成排队配色。
        /// </summary>
        /// <param name="station">已排队的站点号</param>
        public void Path_Queued(int station)
        {
            LoadStroke(station, ColorProcess.PathQueued);
        }

        /// <summary>
        /// 把路径标记为"已通过"：从起点到该站点为止的线段统一改成已通过配色。
        /// </summary>
        /// <param name="station">当前已通过的站点号</param>
        public void Path_Passed(int station)
        {
            LoadStroke(station, ColorProcess.PathPassed);
        }

        /// <summary>
        /// 按站点号找到对应线段，并把它及之前的所有线段统一改成指定颜色。
        /// </summary>
        /// <param name="stations">目标站点号</param>
        /// <param name="brush">要涂的颜色</param>
        private void LoadStroke(int stations, Brush brush)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                //用 station2 定位"以该站点为终点"的线段，即车辆刚走过或即将进入的那一段
                LineViewModel lineViewModel = LineViewModels.FirstOrDefault(x => x.station2 == stations && x.Stroke != brush);
                if (lineViewModel == null) return;
                //该线段及它之前的全部线段一起改色，形成"已走到第几段"的进度效果
                stations = LineViewModels.IndexOf(lineViewModel);
                for (int i = 0; i <= stations; i++)
                {
                    LineViewModels[i].Stroke = brush;
                }
            });
        }

        /// <summary>
        /// 清空路径（任务结束或车辆重新规划路线时调用）。
        /// </summary>
        public void PathClear()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                LineViewModels.Clear();
            });
        }
    }
}
