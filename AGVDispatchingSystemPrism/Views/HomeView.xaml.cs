using AGVDispatchingSystemPrism.Common;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace AGVDispatchingSystemPrism.Views
{
    /// <summary>
    /// HomeView.xaml 的交互逻辑
    /// 首页地图：滚轮以光标为中心缩放，左键拖动平移，双击回到整图
    /// </summary>
    public partial class HomeView : UserControl
    {
        #region 地图缩放/拖动

        private readonly ScaleTransform mapScale = new ScaleTransform(1, 1);
        private readonly TranslateTransform mapOffset = new TranslateTransform(0, 0);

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

        public HomeView()
        {
            InitializeComponent();

            TransformGroup transformGroup = new TransformGroup();
            transformGroup.Children.Add(mapScale);   //先缩放
            transformGroup.Children.Add(mapOffset);  //再平移：屏幕坐标 = 地图坐标 * 比例 + 偏移
            MapItems.RenderTransform = transformGroup;
            MapItems.RenderTransformOrigin = new Point(0, 0);

            Loaded += HomeView_Loaded;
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

            mapScale.ScaleX = scale;
            mapScale.ScaleY = scale;
            mapOffset.X = (viewWidth - bounds.Width * scale) / 2 - bounds.X * scale;
            mapOffset.Y = 20 - bounds.Y * scale;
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

            mapScale.ScaleX = scale;
            mapScale.ScaleY = scale;
            mapOffset.X = (viewWidth - bounds.Width * scale) / 2 - bounds.X * scale;
            mapOffset.Y = (viewHeight - bounds.Height * scale) / 2 - bounds.Y * scale;
        }

        /// <summary>
        /// 鼠标滚轮：以光标位置为中心放大缩小
        /// </summary>
        private void MapRoot_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (e.Delta == 0) return;

            double oldScale = mapScale.ScaleX;
            double newScale = e.Delta > 0 ? oldScale * ZoomStep : oldScale / ZoomStep;
            newScale = Math.Max(MinScale, Math.Min(newScale, MaxScale));
            if (Math.Abs(newScale - oldScale) < 0.000001) return;

            double factor = newScale / oldScale;
            Point cursor = e.GetPosition(this);

            mapScale.ScaleX = newScale;
            mapScale.ScaleY = newScale;
            mapOffset.X = cursor.X - (cursor.X - mapOffset.X) * factor;
            mapOffset.Y = cursor.Y - (cursor.Y - mapOffset.Y) * factor;

            e.Handled = true;
        }

        private void MapRoot_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            //双击回到整图
            if (e.ClickCount == 2)
            {
                FitAll();
                isMouseDown = false;
                isDragging = false;
                e.Handled = true;
                return;
            }

            isMouseDown = true;
            isDragging = false;
            dragStartPoint = e.GetPosition(this);
            dragStartOffsetX = mapOffset.X;
            dragStartOffsetY = mapOffset.Y;
            //按下就捕获，保证光标移出地图区域后仍能收到移动事件（图标自己的左键行为不受影响）
            if (Mouse.Captured != MapRoot)
            {
                Mouse.Capture(MapRoot, CaptureMode.Element);
            }
        }

        private void MapRoot_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (!isMouseDown || e.LeftButton != MouseButtonState.Pressed) return;

            Point current = e.GetPosition(this);
            double dx = current.X - dragStartPoint.X;
            double dy = current.Y - dragStartPoint.Y;
            if (!isDragging && Math.Abs(dx) < DragThreshold && Math.Abs(dy) < DragThreshold) return;

            isDragging = true;
            mapOffset.X = dragStartOffsetX + dx;
            mapOffset.Y = dragStartOffsetY + dy;
            MapRoot.Cursor = Cursors.SizeAll;
            //注意：必须捕获到 MapRoot 自己。捕获到 HomeView 的话，MapRoot 不在事件路由里，后续的移动事件收不到，拖一下就停
            if (Mouse.Captured != MapRoot)
            {
                Mouse.Capture(MapRoot, CaptureMode.Element);
            }
            e.Handled = true;
        }

        private void MapRoot_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (isDragging)
            {
                e.Handled = true;
            }
            EndDrag();
        }

        /// <summary>
        /// 结束拖动：释放鼠标捕获，恢复光标
        /// </summary>
        private void EndDrag()
        {
            //不管有没有真正拖动，都要把捕获放掉，否则鼠标会一直被 MapRoot 占着
            if (Mouse.Captured == MapRoot)
            {
                Mouse.Capture(null);
            }
            MapRoot.Cursor = null;
            isMouseDown = false;
            isDragging = false;
        }

        private void MapRoot_LostMouseCapture(object sender, MouseEventArgs e)
        {
            MapRoot.Cursor = null;
            isMouseDown = false;
            isDragging = false;
        }
    }
}
