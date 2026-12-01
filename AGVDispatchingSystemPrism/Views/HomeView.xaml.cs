using AGVDispatchingSystemPrism.Common;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace AGVDispatchingSystemPrism.Views
{
    /// <summary>
    /// 首页看板视图，对应 HomeViewModel。
    /// 首页地图：滚轮以光标为中心缩放，左键拖动平移，双击整图居中；
    /// 地图图层内的 AGV/设备/自动门图元由 HomeViewModel 提供的图元集合经数据模板绘制，本类只处理地图的缩放与平移交互。
    /// </summary>
    public partial class HomeView : UserControl
    {
        #region 地图缩放/拖动

        private const double MinScale = 0.05;
        private const double MaxScale = 6;
        private const double ZoomStep = 1.15;
        private const double DragThreshold = 4;

        private bool isMouseDown;
        private bool isDragging;
        private Point dragStartPoint;
        private double dragStartOffsetX;
        private double dragStartOffsetY;

        private int fitRetry;
        private bool hasFitOnce;

        #endregion

        /// <summary>
        /// 构造函数：调用 InitializeComponent 加载 XAML 中定义的界面。
        /// </summary>
        public HomeView()
        {
            InitializeComponent();
            Loaded += HomeView_Loaded;
            Unloaded += (s, e) => EndDrag();
        }

        private void HomeView_Loaded(object sender, RoutedEventArgs e)
        {
            //等地图画完（MAPView.Loaded 里绘制）再定位
            fitRetry = 0;
            Dispatcher.BeginInvoke(new Action(TryInitView), DispatcherPriority.ApplicationIdle);
        }

        /// <summary>
        /// 地图范围还没算出来时（站点数据加载稍慢）重试几次
        /// </summary>
        private void TryInitView()
        {
            if (!GlobalValues.MapRect.IsEmpty && ActualWidth > 10 && ActualHeight > 10)
            {
                if (!hasFitOnce)
                {
                    hasFitOnce = true;
                    FitWidth();
                }
                return;
            }
            if (++fitRetry > 10) return;

            DispatcherTimer timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromMilliseconds(200);
            timer.Tick += (s, e) =>
            {
                timer.Stop();
                TryInitView();
            };
            timer.Start();
        }

        /// <summary>
        /// 宽度铺满、从地图左上角开始显示（地图比窗口大时靠拖动浏览）
        /// </summary>
        public void FitWidth()
        {
            Rect bounds = GlobalValues.MapRect;
            if (bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0) return;

            double viewWidth = Math.Max(ActualWidth, 1);
            double scale = Math.Min(1.0, viewWidth * 0.98 / bounds.Width);
            scale = Math.Max(MinScale, Math.Min(scale, MaxScale));

            MapScale.ScaleX = scale;
            MapScale.ScaleY = scale;
            MapTranslate.X = (viewWidth - bounds.Width * scale) / 2 - bounds.X * scale;
            MapTranslate.Y = 0 - bounds.Y * scale;
        }

        /// <summary>
        /// 整张地图等比缩放到窗口内
        /// </summary>
        public void FitAll()
        {
            Rect bounds = GlobalValues.MapRect;
            if (bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0) return;

            double viewWidth = Math.Max(ActualWidth, 1);
            double viewHeight = Math.Max(ActualHeight, 1);
            double scale = Math.Min(viewWidth * 0.96 / bounds.Width, viewHeight * 0.96 / bounds.Height);
            scale = Math.Max(MinScale, Math.Min(scale, MaxScale));

            MapScale.ScaleX = scale;
            MapScale.ScaleY = scale;
            MapTranslate.X = (viewWidth - bounds.Width * scale) / 2 - bounds.X * scale;
            MapTranslate.Y = (viewHeight - bounds.Height * scale) / 2 - bounds.Y * scale;
        }

        /// <summary>
        /// 鼠标滚轮：以光标位置为中心放大缩小
        /// </summary>
        private void UserControl_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (e.Delta == 0) return;

            double oldScale = MapScale.ScaleX;
            double newScale = e.Delta > 0 ? oldScale * ZoomStep : oldScale / ZoomStep;
            newScale = Math.Max(MinScale, Math.Min(newScale, MaxScale));
            if (Math.Abs(newScale - oldScale) < 0.000001) return;

            double factor = newScale / oldScale;
            Point cursor = e.GetPosition(MapCanvas);

            MapScale.ScaleX = newScale;
            MapScale.ScaleY = newScale;
            MapTranslate.X = cursor.X - (cursor.X - MapTranslate.X) * factor;
            MapTranslate.Y = cursor.Y - (cursor.Y - MapTranslate.Y) * factor;

            e.Handled = true;
        }

        private void UserControl_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            isMouseDown = true;
            isDragging = false;
            dragStartPoint = e.GetPosition(this);
            dragStartOffsetX = MapTranslate.X;
            dragStartOffsetY = MapTranslate.Y;
            //按下就捕获，保证光标移出地图区域后仍能收到移动事件
            if (Mouse.Captured != MapContainer)
            {
                Mouse.Capture(MapContainer, CaptureMode.Element);
            }
        }

        private void UserControl_MouseMove(object sender, MouseEventArgs e)
        {
            if (!isMouseDown || e.LeftButton != MouseButtonState.Pressed) return;

            Point current = e.GetPosition(this);
            double dx = current.X - dragStartPoint.X;
            double dy = current.Y - dragStartPoint.Y;
            if (!isDragging && Math.Abs(dx) < DragThreshold && Math.Abs(dy) < DragThreshold) return;

            isDragging = true;
            MapTranslate.X = dragStartOffsetX + dx;
            MapTranslate.Y = dragStartOffsetY + dy;
            MapContainer.Cursor = Cursors.SizeAll;
            //注意：必须捕获到图层容器自己。捕获到 HomeView 的话，容器不在事件路由里，后续移动事件收不到，拖一下就停
            if (Mouse.Captured != MapContainer)
            {
                Mouse.Capture(MapContainer, CaptureMode.Element);
            }
            e.Handled = true;
        }

        private void UserControl_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (isDragging)
            {
                e.Handled = true;
            }
            EndDrag();
        }

        /// <summary>
        /// 双击：整张地图居中显示
        /// </summary>
        private void UserControl_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            FitAll();
            isMouseDown = false;
            isDragging = false;
            e.Handled = true;
        }

        /// <summary>
        /// 结束拖动：释放鼠标捕获，恢复光标
        /// </summary>
        private void EndDrag()
        {
            //不管有没有真正拖动，都要把捕获放掉，否则鼠标会一直被容器占着
            if (Mouse.Captured == MapContainer)
            {
                Mouse.Capture(null);
            }
            if (MapContainer != null)
            {
                MapContainer.Cursor = null;
            }
            isMouseDown = false;
            isDragging = false;
        }
    }
}
