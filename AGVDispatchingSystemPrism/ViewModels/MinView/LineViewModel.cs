using AGVDispatchingSystemPrism.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;

namespace AGVDispatchingSystemPrism.ViewModels
{
    public class LineViewModel : BaseMinViewModelTemplate
    {
        //public double Left { get; private set; }
        //public double Top { get; private set; }
        //public int ZIndex { get; set; }
        public double X1 { get; set; } = 0;
        public double Y1 { get; set; } = 0;
        public double X2 { get; set; } = 0;
        public double Y2 { get; set; } = 0;

        public int station1 { get; set; } = 0;
        public int station2 { get; set; } = 0;

        private Brush stroke = Brushes.Red;
        public Brush Stroke
        {
            get { return stroke; }
            set { stroke = value; RaisePropertyChanged(); }
        }
        public double StrokeThickness { get; set; } = 5;
    }
}
