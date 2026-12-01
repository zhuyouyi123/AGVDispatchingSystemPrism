using AGVDispatchingSystemPrism.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;

namespace AGVDispatchingSystemPrism.ViewModels
{
    /// <summary>
    /// 地图上一条"线段"图元 ViewModel（对应 LineView），用于绘制车辆路径中相邻两个站点之间的连线。
    /// 坐标已是画布坐标系（PathViewModel 换算好后再写入），并用 Stroke 颜色区分整条路线/已排队/已通过。
    /// </summary>
    public class LineViewModel : BaseMinViewModelTemplate
    {
        //public double Left { get; private set; }
        //public double Top { get; private set; }
        //public int ZIndex { get; set; }
        /// <summary>线段起点 X（画布坐标）</summary>
        public double X1 { get; set; } = 0;
        /// <summary>线段起点 Y（画布坐标）</summary>
        public double Y1 { get; set; } = 0;
        /// <summary>线段终点 X（画布坐标）</summary>
        public double X2 { get; set; } = 0;
        /// <summary>线段终点 Y（画布坐标）</summary>
        public double Y2 { get; set; } = 0;

        /// <summary>线段起始站点号</summary>
        public int station1 { get; set; } = 0;
        /// <summary>线段结束站点号，PathViewModel 靠它定位"车辆当前经过哪一段"</summary>
        public int station2 { get; set; } = 0;

        private Brush stroke = Brushes.Red;
        /// <summary>线段颜色：整条路线/已排队/已通过三种状态使用不同画刷</summary>
        public Brush Stroke
        {
            get { return stroke; }
            set { stroke = value; RaisePropertyChanged(); }
        }
        /// <summary>线段粗细（像素）</summary>
        public double StrokeThickness { get; set; } = 5;
    }
}
