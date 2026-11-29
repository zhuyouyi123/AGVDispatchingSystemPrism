using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    public enum AGVStateEnum
    {
        //初始状态
        Zero=0, 
        //队列初始化完成状态
        One=1, 
        Two=2,
        Three=3,
    }
    public enum AGVLocateStateEnum
    {
        Fail = 0,//失败
        //定位正确
        LocateCorrect = 1,
        //正在重新定位
        ReLocating = 2,
        //定位完成
        LocateDone = 3,

    }
    public enum AGVNavigateStateEnum
    {
        None = 0,
        WaitForNavExe,
        Navigating,
        NavPause,
        Arrived,
        Failed,
        Canceled,
        Timeout,
    }
    public enum AGVNavigateModeEnum
    {
        None = 0,
        FreeNavToAnyPt,
        FreeNavToStation,
        PathNavToStation,
        DrillIntoShelf,//钻货架
        Follow,
        FlapMove_Rotate,
        MaganeticNav,
        Other = 100,

    }
    public enum AGVMapLoadStateEnum
    {
        LoadMapFailed = 0,
        LoadMapSucceed,
        Loading,
    }
    public enum AGVDispatchingStateEnum
    {
        SingleMode = 0,
        DispatchingMode,
        DispatchingMode_LostConnection,
    }
    public enum AGVObstacleEnum
    {
        UltrasoundSensor = 0,
        LaserDetector,
        FallStopSensor,
        CollisionSensor,
        InfraredSensor,
        AGVLockSwitch,
        DynamicObstacle,
        VirtualLaserPt,
        Camera3D = 8,
    }
    public enum JackingStateEnum
    {
        Rising = 0,
        RiseDone,
        Descending,//下降
        DescendDone,
        Stop,
        Failed = 0xff,
    }
    public enum RollerStateEnum
    {
        Waiting = 0,
        Executing,
        Done,
        Failed = 0xff
    }
    public enum SRC_ModeEnum
    {
        ControlMode,
        MonitorMode,
    }
    public enum Move_Rotate_ModeEnum
    {
        //里程模式
        MileageMode = 0,
        //定位模式
        LocateMode
    }

    //用户触发AGV执行某些指令的值
    public enum AGVTriggerEnum
    {
        None = 0,
        Action = 1
    }

    /// <summary>
    /// 尺寸类型,大或者小
    /// </summary>
    public enum PineSizeType
    {
        Unknow,
        Small = 99,
        Big = 999,
    }
}
