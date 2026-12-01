using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Common
{
    #region 高级曲线
    /// <summary>
    /// 高级曲线集合：地图中以站点对描述的一段段路线（起终点），用于绘制弯曲/分段路径。
    /// </summary>
    public class RoutesCurve
    {
        /// <summary>所有曲线段（每段由起点、终点两个站点确定）</summary>
        public List<RouteClass> advancedCurveList { get; set; } = new List<RouteClass>();
    }
    /// <summary>
    /// 一条曲线段：由起点站与终点站描述。
    /// </summary>
    public class RouteClass
    {
        /// <summary>曲线起点站点</summary>
        public StationClass startPos { get; set; }
        /// <summary>曲线终点站点</summary>
        public StationClass endPos { get; set; }
    }
    #endregion

    #region 高级站点
    /// <summary>
    /// 高级站点集合：地图文件解析出的工位点列表容器。
    /// </summary>
    public class Stations
    {
        /// <summary>全部高级站点</summary>
        public List<StationClass> advancedPointList { get; set; } = new List<StationClass>();
    }
    /// <summary>
    /// 高级站点：带实例名、坐标与朝向的工位点。
    /// </summary>
    public class StationClass
    {
        /// <summary>站点实例名</summary>
        public string instanceName { get; set; }
        /// <summary>站点坐标（x/y）</summary>
        public StationPoint pos { get; set; }
        /// <summary>站点朝向（角度）</summary>
        public double dir { get; set; }
    }

    /// <summary>
    /// 站点名称对，部分接口需要同时携带两个站点名称时使用。
    /// </summary>
    public class StationNameClass
    {
        /// <summary>名称一</summary>
        public string name1 { get; set; }
        /// <summary>名称二</summary>
        public string name2 { get; set; }
    }
    #endregion

    #region 普通点
    /// <summary>
    /// 普通点集合：地图中以纯坐标表示的点（无朝向/实例名）。
    /// </summary>
    public class SpotClass
    {
        /// <summary>普通坐标点列表</summary>
        public List<StationPoint> normalPosList { get; set; }
    }
    #endregion
    /// <summary>
    /// 地图上的一个平面坐标点。
    /// </summary>
    public class StationPoint
    {
        /// <summary>X 坐标</summary>
        public double x { get; set; }
        /// <summary>Y 坐标</summary>
        public double y { get; set; }
    }


    /// <summary>
    /// 带实例名的坐标点（用于把站点名与其坐标一起序列化）。
    /// </summary>
    public class StationPointClass
    {
        /// <summary>站点实例名</summary>
        public string instanceName { get; set; }
        /// <summary>X 坐标</summary>
        public double x { get; set; }
        /// <summary>Y 坐标</summary>
        public double y { get; set; }
    }

    /// <summary>
    /// 路线点描述：以名称引用起终点，用于路线导入导出。
    /// </summary>
    public class RoutePointClass
    {
        /// <summary>路线名称</summary>
        public string name { get; set; }
        /// <summary>起点站点名称</summary>
        public string startPos { get; set; }
        /// <summary>终点站点名称</summary>
        public string endPos { get; set; }
    }
}
