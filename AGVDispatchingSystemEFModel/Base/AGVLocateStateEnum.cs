using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    /// <summary>
    /// AGV 定位状态：由车体上报的当前定位结果
    /// </summary>
    public enum AGVLocateStateEnum
    {
        /// <summary>
        /// 定位失败
        /// </summary>
        Fail = 0,//失败
        //定位正确
        /// <summary>
        /// 定位正确
        /// </summary>
        LocateCorrect = 1,
        //正在重新定位
        /// <summary>
        /// 正在重新定位
        /// </summary>
        ReLocating = 2,
        //定位完成
        /// <summary>
        /// 定位完成
        /// </summary>
        LocateDone = 3,

    }
    /// <summary>
    /// AGV 导航任务执行状态：调度下发导航指令后由车体反馈
    /// </summary>
    public enum AGVNavigateStateEnum
    {
        /// <summary>
        /// 无导航任务
        /// </summary>
        None = 0,
        /// <summary>
        /// 等待导航执行
        /// </summary>
        WaitForNavExe,
        /// <summary>
        /// 导航中
        /// </summary>
        Navigating,
        /// <summary>
        /// 导航暂停
        /// </summary>
        NavPause,
        /// <summary>
        /// 已到达目标点
        /// </summary>
        Arrived,
        /// <summary>
        /// 导航失败
        /// </summary>
        Failed,
        /// <summary>
        /// 导航被取消
        /// </summary>
        Canceled,
        /// <summary>
        /// 导航超时
        /// </summary>
        Timeout,
    }
    /// <summary>
    /// AGV 导航模式：决定按点位自由导航还是按路径导航等
    /// </summary>
    public enum AGVNavigateModeEnum
    {
        /// <summary>
        /// 未指定导航模式
        /// </summary>
        None = 0,
        /// <summary>
        /// 自由导航到任意坐标点
        /// </summary>
        FreeNavToAnyPt,
        /// <summary>
        /// 自由导航到站点
        /// </summary>
        FreeNavToStation,
        /// <summary>
        /// 沿规划路径导航到站点
        /// </summary>
        PathNavToStation,
        /// <summary>
        /// 钻货架（潜入货架底部取货）
        /// </summary>
        DrillIntoShelf,//钻货架
        /// <summary>
        /// 跟随前车行驶
        /// </summary>
        Follow,
        /// <summary>
        /// 平移+旋转组合移动
        /// </summary>
        FlapMove_Rotate,
        /// <summary>
        /// 磁导航
        /// </summary>
        MaganeticNav,
        /// <summary>
        /// 其它自定义模式
        /// </summary>
        Other = 100,

    }
    /// <summary>
    /// 地图加载状态：车体加载调度下发的地图文件的结果
    /// </summary>
    public enum AGVMapLoadStateEnum
    {
        /// <summary>
        /// 地图加载失败
        /// </summary>
        LoadMapFailed = 0,
        /// <summary>
        /// 地图加载成功
        /// </summary>
        LoadMapSucceed,
        /// <summary>
        /// 地图加载中
        /// </summary>
        Loading,
    }
    /// <summary>
    /// AGV 调度状态：单车模式 / 调度模式 / 调度模式下通讯断开
    /// </summary>
    public enum AGVDispatchingStateEnum
    {
        /// <summary>
        /// 单车（单机）模式，不受调度管控
        /// </summary>
        SingleMode = 0,
        /// <summary>
        /// 调度模式，由调度系统统一下发任务
        /// </summary>
        DispatchingMode,
        /// <summary>
        /// 调度模式下与调度系统失去连接
        /// </summary>
        DispatchingMode_LostConnection,
    }
    /// <summary>
    /// AGV 障碍物检测来源类型
    /// </summary>
    public enum AGVObstacleEnum
    {
        /// <summary>
        /// 超声波传感器
        /// </summary>
        UltrasoundSensor = 0,
        /// <summary>
        /// 激光避障雷达
        /// </summary>
        LaserDetector,
        /// <summary>
        /// 防跌落传感器
        /// </summary>
        FallStopSensor,
        /// <summary>
        /// 防撞条（碰撞传感器）
        /// </summary>
        CollisionSensor,
        /// <summary>
        /// 红外传感器
        /// </summary>
        InfraredSensor,
        /// <summary>
        /// AGV 急停/锁车开关
        /// </summary>
        AGVLockSwitch,
        /// <summary>
        /// 动态障碍物（运动中检测到的）
        /// </summary>
        DynamicObstacle,
        /// <summary>
        /// 虚拟激光点（地图上配置的虚拟障碍）
        /// </summary>
        VirtualLaserPt,
        /// <summary>
        /// 3D 相机
        /// </summary>
        Camera3D = 8,
    }
    /// <summary>
    /// 举升机构（顶升）动作状态
    /// </summary>
    public enum JackingStateEnum
    {
        /// <summary>
        /// 正在上升
        /// </summary>
        Rising = 0,
        /// <summary>
        /// 上升到位
        /// </summary>
        RiseDone,
        /// <summary>
        /// 正在下降
        /// </summary>
        Descending,//下降
        /// <summary>
        /// 下降到位
        /// </summary>
        DescendDone,
        /// <summary>
        /// 已停止
        /// </summary>
        Stop,
        /// <summary>
        /// 举升动作失败
        /// </summary>
        Failed = 0xff,
    }
    /// <summary>
    /// 辊筒动作状态
    /// </summary>
    public enum RollerStateEnum
    {
        /// <summary>
        /// 等待执行
        /// </summary>
        Waiting = 0,
        /// <summary>
        /// 执行中
        /// </summary>
        Executing,
        /// <summary>
        /// 执行完成
        /// </summary>
        Done,
        /// <summary>
        /// 执行失败
        /// </summary>
        Failed = 0xff
    }
    /// <summary>
    /// 车体控制模式：控制模式可下发指令，监控模式只读状态
    /// </summary>
    public enum SRC_ModeEnum
    {
        /// <summary>
        /// 控制模式
        /// </summary>
        ControlMode,
        /// <summary>
        /// 监控模式
        /// </summary>
        MonitorMode,
    }
    /// <summary>
    /// 平移旋转动作模式
    /// </summary>
    public enum Move_Rotate_ModeEnum
    {
        //里程模式
        /// <summary>
        /// 里程模式：按行驶距离执行
        /// </summary>
        MileageMode = 0,
        //定位模式
        /// <summary>
        /// 定位模式：按目标坐标定位执行
        /// </summary>
        LocateMode
    }

    /// <summary>
    /// 用户手动触发 AGV 执行指令的类型
    /// </summary>
    //用户触发AGV执行某些指令的值
    public enum AGVTriggerEnum
    {
        /// <summary>
        /// 未触发
        /// </summary>
        None = 0,
        /// <summary>
        /// 触发执行动作
        /// </summary>
        Action = 1
    }
}
