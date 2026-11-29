using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    /// <summary>
    /// 行走方向
    /// </summary>
    public enum WalkDirection
    {
        [Description("默认不设置")]
        defaultWalk= 0,
        [Description("正走")]
        forward = 1,
        [Description("倒走")]
        backward = 2
    }
    /// <summary>
    /// 报错类型
    /// </summary>
    public enum SystemType
    {
        /// <summary>
        /// 车体报错
        /// </summary>
        [Description("车体报错")]
        One = 1,
        /// <summary>
        /// 系统报错
        /// </summary>
        [Description("系统报错")]
        Two,
    }
    /// <summary>
    /// 通讯协议
    /// </summary>
    public enum CommunicationType
    {
        /// <summary>
        /// S7
        /// </summary>
        [Description("S7")]
        One = 1,
        /// <summary>
        /// ModbusTcp
        /// </summary>
        [Description("ModbusTcp")]
        Two,
        /// <summary>
        /// 三菱-MC
        /// </summary>
        [Description("三菱-MC")]
        Three,
        /// <summary>
        /// 基恩士-MC
        /// </summary>
        [Description("基恩士-MC")]
        Four,
        /// <summary>
        /// 欧姆龙 FINS TCP
        /// </summary>
        [Description("欧姆龙")]
        Five,
    }
    /// <summary>
    /// 西门子PLC类型
    /// </summary>
    public enum PLCCpuType
    {
        [Description("西门子-S7200")]
        S7200 = 0,
        [Description("西门子-Logo0BA8")]
        Logo0BA8 = 1,
        [Description("西门子-S7200Smart")]
        S7200Smart = 2,
        [Description("西门子-S7300")]
        S7300 = 10,
        [Description("西门子-S7400")]
        S7400 = 20,
        [Description("西门子-S71200")]
        S71200 = 30,
        [Description("西门子-S71500")]
        S71500 = 40
    }
    /// <summary>
    /// MC协议的PLC类型
    /// </summary>
    public enum McType
    {
        [Description("MC-MC1E")]
        MC1E = 4,
        [Description("MC-MC3E")]
        MC3E = 11,
        [Description("MC-MC4E")]
        MC4E = 0xF
    }
    /// <summary>
    /// PLC数据类型
    /// </summary>
    public enum PLCDataType
    {
        /// <summary>
        /// 数据类型S7-string
        /// </summary>
        [Description("S7-string")]
        One = 1,
        /// <summary>
        /// 数据类型string
        /// </summary>
        [Description("string")]
        Two,
        /// <summary>
        /// 数据类型int
        /// </summary>
        [Description("int")]
        Three,
        /// <summary>
        /// 数据类型bit
        /// </summary>
        [Description("bit")]
        Four,
        /// <summary>
        /// 数据类型bool
        /// </summary>
        [Description("bool")]
        Five,
        /// <summary>
        /// 数据类型uint
        /// </summary>
        [Description("uint")]
        Six,
    }
    /// <summary>
    /// modbus 区域类型
    /// </summary>
    public enum ModbusAreaType
    {
        /// <summary>
        /// 可读可写布尔量-0x
        /// </summary>
        [Description("可读可写布尔量-0x")]
        One = 1,
        /// <summary>
        /// 只读布尔量-1x
        /// </summary>
        [Description("只读布尔量-1x")]
        Two,
        /// <summary>
        /// 只读寄存器-3x
        /// </summary>
        [Description("只读寄存器-3x")]
        Three,
        /// <summary>
        /// 可读可写寄存器-4x
        /// </summary>
        [Description("可读可写寄存器-4x")]
        Four,
    }
    /// <summary>
    /// MC区域类型
    /// </summary>
    public enum MCDeviceType
    {
        /// <summary>
        /// M-内部继电器
        /// </summary>
        [Description("M-内部继电器")]
        M = 144,
        /// <summary>
        /// L-数据寄存器
        /// </summary>
        [Description("L-数据寄存器")]
        L = 146,
        /// <summary>
        /// D-数据寄存器
        /// </summary>
        [Description("D-数据寄存器")]
        D = 168,
        /// <summary>
        /// W-数据寄存器
        /// </summary>
        [Description("W-数据寄存器")]
        W = 180,
    }
    /// <summary>
    /// 读写
    /// </summary>
    public enum ReadOrWriteType
    {
        /// <summary>
        /// 读取
        /// </summary>
        [Description("读取")]
        Read = 1,
        /// <summary>
        /// 写入
        /// </summary>
        [Description("写入")]
        Write,
        /// <summary>
        /// 写入并读取
        /// </summary>
        [Description("写入并读取")]
        WriteOrRead,
    }
    /// <summary>
    /// 默认任务类型
    /// </summary>
    public enum TaskTypeEnum
    {
        [Description("充电")]
        Charge=1,
        [Description("休息")]
        Rest,
        [Description("离开休息区")]
        LeaveRest,
    }
    /// <summary>
    /// PDA下拉框选择的任务类型
    /// </summary>
    public enum ActionTypeEnum
    {
        [Description("充电或者休息")]
        Action0=0,
        [Description("取满放满")]
        Action1,
        [Description("取空放空")]
        Action2,
        [Description("取满取空放满放空")]
        Action3,
        [Description("取空取满放空放满")]
        Action4,
    }
    /// <summary>
    /// AGV类型
    /// </summary>
    public enum AGVTypeEnum
    {
        /// <summary>
        /// 举升式AGV
        /// </summary>
        [Description("举升式AGV")]
        LiftAGV = 1,
        /// <summary>
        /// 牵引式AGV
        /// </summary>
        [Description("牵引式AGV")]
        TowAGV,
        /// <summary>
        /// 地牛式AGV
        /// </summary>
        [Description("地牛式AGV")]
        CattleAGV,
        /// <summary>
        /// 卷筒堆垛式AGV
        /// </summary>
        [Description("卷筒堆垛式AGV")]
        StackingAGV,
        /// <summary>
        /// 插齿堆垛式AGV
        /// </summary>
        [Description("插齿堆垛式AGV")]
        GearAGV,
        /// <summary>
        /// 悬臂轴AGV
        /// </summary>
        [Description("悬臂轴AGV")]
        CantileverAxisAGV,
        /// <summary>
        /// 双举升AGV
        /// </summary>
        [Description("双举升AGV")]
        DualLiftAGV,
        /// <summary>
        /// 所有AGV
        /// </summary>
        [Description("所有AGV")]
        AllAGV = 100,

    }
    /// <summary>
    /// AGV站点动作
    /// </summary>
    public enum AGVActionEnum
    {
        [Description("AGV点位下降")]
        AGVRadar01 = 1,
        [Description("AGV点位上升")]
        AGVRadar02,
        [Description("AGV高度举升")]
        AGVRadar03,
        [Description("AGV高度检测并举升")]
        AGVRadar04,
        [Description("AGV有货检测")]
        AGVRadar05,
        [Description("AGV无货检测")]
        AGVRadar06,
        [Description("AGV发出动作开始提示")]
        AGVRadar07,
        [Description("AGV关闭动作开始提示")]
        AGVRadar08,
        [Description("AGV开始执行实时动作")]
        AGVRadar09,
        [Description("AGV结束执行实时动作")]
        AGVRadar10,
        [Description("双举升AGV检测满料-有料")]
        AGVRadar11,
        [Description("双举升AGV检测满料-无料")]
        AGVRadar12,
        [Description("双举升AGV检测空轴-有料")]
        AGVRadar13,
        [Description("双举升AGV检测空轴-无料")]
        AGVRadar14,
        [Description("双举升AGV打开前雷达-空轴")]
        AGVRadar15,
        [Description("双举升AGV关闭前雷达-空轴")]
        AGVRadar16,
        [Description("双举升AGV打开后雷达-满料")]
        AGVRadar17,
        [Description("双举升AGV关闭后雷达-满料")]
        AGVRadar18,
        [Description("双举升AGV根据主机左右同向纠偏")]
        AGVRadar19,
        [Description("双举升AGV纠偏复位")]
        AGVRadar20,
        [Description("AGV复位动作点位")]
        AGVRadar21,
        [Description("双举升AGV根据数据宽度调整")]
        AGVRadar22,
        [Description("双举升AGV打开左右雷达1")]
        AGVRadar23,
        [Description("双举升AGV关闭左右雷达1")]
        AGVRadar24,
        [Description("双举升AGV打开左右雷达2")]
        AGVRadar25,
        [Description("双举升AGV关闭左右雷达2")]
        AGVRadar26,
        [Description("双举升AGV打开触摸屏侧相机自动定位")]
        AGVRadar27,
        [Description("双举升AGV打开触摸屏对面侧相机自动定位")]
        AGVRadar28,
        [Description("双举升AGV放好状态-放好")]
        AGVRadar29,
        [Description("双举升AGV放好状态-未放好")]
        AGVRadar30,
        [Description("双举升AGV根据主机左右异向纠偏")]
        AGVRadar31,
        [Description("双举升AGV根据主机AB轴写入数据类型")]
        AGVRadar32,
        [Description("双举升AGV复位AGV取料信号")]
        AGVRadar33,
        [Description("双举升AGV给AGV当前是取料")]
        AGVRadar34,


        [Description("缓存架有货检测/托盘缓存架无货检查")]
        CacheStatus01=50,
        [Description("缓存架无货检测/托盘缓存架有货检查")]
        CacheStatus02,
        [Description("托盘缓存架有货检测-取消")]
        CacheStatus03,
        [Description("托盘缓存架OHT-申请取货进入并允许")]
        CacheStatus04,
        [Description("托盘缓存架OHT-取货完成并收到")]
        CacheStatus05,
        [Description("托盘缓存架OHT-申请放货进入并允许")]
        CacheStatus06,
        [Description("托盘缓存架OHT-放货完成并收到")]
        CacheStatus07,
        [Description("输送线-申请取货进入并允许")]
        CacheStatus08,
        [Description("输送线-取货完成并收到")]
        CacheStatus09,
        [Description("输送线-取货清空信号")]
        CacheStatus10,
        [Description("输送线-申请放货进入并允许")]
        CacheStatus11,
        [Description("输送线-放货完成并收到")]
        CacheStatus12,
        [Description("输送线-放货清空信号")]
        CacheStatus13,
        [Description("托盘缓存架OHT-取货清空信号")]
        CacheStatus14,
        [Description("托盘缓存架OHT-放货清空信号")]
        CacheStatus15,
        [Description("提升机-申请取货进入并允许")]
        CacheStatus16,
        [Description("提升机-取货完成并收到")]
        CacheStatus17,
        [Description("提升机-取货清空信号")]
        CacheStatus18,
        [Description("提升机-清空任务号")]
        CacheStatus19,
        [Description("提升机-托盘类型给0")]
        CacheStatus20,
        [Description("提升机-托盘类型给1-空卷筒")]
        CacheStatus21,



        [Description("系统内缓存架解绑")]
        SysStatus01=100,
        [Description("系统内缓存架绑定")]
        SysStatus02,
        [Description("系统内删除物料信息")]
        SysStatus03,
        [Description("系统内记录取料完成")]
        SysStatus04,
        [Description("系统内记录释放AGV所在队列")]
        SysStatus05,
        [Description("系统内停顿让AGV停顿")]
        SysStatus06,
        [Description("输送线送料申请进入")]
        SysStatus07,
        [Description("输送线取料申请进入")]
        SysStatus08,
        [Description("输送线送料完成")]
        SysStatus09,
        [Description("输送线取料完成")]
        SysStatus10,
        [Description("系统内缓存架绑定空托")]
        SysStatus11,
        [Description("系统内缓存架任务释放")]
        SysStatus12,
        [Description("系统内缓存架禁用")]
        SysStatus13,



        [Description("辊分主机-是否报警")]
        OtherDevice01 = 200,
        [Description("辊分主机-复核叫料信号")]
        OtherDevice02,
        [Description("辊分主机-上料申请进入并收到允许进入")]
        OtherDevice03,
        [Description("辊分主机-上料纠偏值进行同向纠偏")]
        OtherDevice04,
        [Description("辊分主机-上料纠偏值进行异向纠偏")]
        OtherDevice05,
        [Description("辊分主机-上料完成并收到允许离开")]
        OtherDevice06,
        [Description("辊分主机-上料允许离开收到")]
        OtherDevice07,
        [Description("辊分主机-信号复位")]
        OtherDevice08,
        [Description("辊分主机-下料申请进入并收到允许进入")]
        OtherDevice09,
        [Description("辊分主机-下料离开")]
        OtherDevice10,
        [Description("辊分主机-夹紧完成")]
        OtherDevice11,
        [Description("辊分主机-松开完成")]
        OtherDevice12,
        [Description("辊分主机-写入条码")]
        OtherDevice13,


        [Description("涂布主机-上料口复核叫料信号")]
        OtherDevice20=221,
        [Description("涂布主机-上料送料申请并收到允许进入")]
        OtherDevice21,
        [Description("涂布主机-纠偏值进行同向纠偏")]
        OtherDevice22,
        [Description("涂布主机-纠偏值进行异向纠偏")]
        OtherDevice23,
        [Description("涂布主机-上料送料到达并夹紧夹头")]
        OtherDevice24,
        [Description("涂布主机-上料送料离开")]
        OtherDevice25,
        [Description("涂布主机-信号复位")]
        OtherDevice26,
        [Description("涂布主机-下料取料申请进入并收到允许进入")]
        OtherDevice27,
        [Description("涂布主机-下料送料到达并送开夹头")]
        OtherDevice28,
        [Description("涂布主机-下料取料离开")]
        OtherDevice29,
        [Description("涂布主机-下料口复核叫料信号")]
        OtherDevice30,
        [Description("涂布主机-写入条码")]
        OtherDevice31,

    }
    /// <summary>
    /// 自动刷新类型
    /// </summary>
    public enum AutomaticTypeEnum
    {
        [Description("提升机物料检测")]
        One=1,
        [Description("涂布上料缓存架备料")]
        Two,
        [Description("涂布上料口任务")]
        Three,
        [Description("涂布下料口任务")]
        Four,
        [Description("辊压上料口任务")]
        Five,
        [Description("辊压下料小极卷库送满料")]
        Six,
        [Description("辊压下料小极卷库取空托盘")]
        Seven,
    }

    /// <summary>
    /// 物料类型
    /// </summary>
    public enum MaterialTypeEnum
    {
        [Description("空载具")]
        One = 1,
        [Description("满卷")]
        Two,
    }
    /// <summary>
    /// 扫地机器人动作类型
    /// </summary>
    public enum OperationEnum
    {
        [Description("加水")]
        AddWater = 1,
        [Description("开始扫地")]
        WashStart,
        [Description("结束扫地")]
        WashEnd,
    }
    /// <summary>
    /// PLC状态
    /// </summary>
    public enum PLCStateEnum
    {
        [Description("手动")]
        One = 1,
        [Description("故障")]
        Two,
        [Description("自动")]
        Three,
    }
    /// <summary>
    /// PLC动作类型
    /// </summary>
    public enum PLCActionEnum
    {
        [Description("复位")]
        Zero = 0,
        [Description("举升")]
        One,
        [Description("横移")]
        Two,
        [Description("屏幕侧相机定位")]
        Three,
        [Description("对面侧相机定位")]
        Four,
    }
    /// <summary>
    /// 任务状态
    /// </summary>
    public enum TaskStateEnum
    {
        /// <summary>
        /// 等待中
        /// </summary>
        [Description("等待中")]
        Waiting = 0,
        /// <summary>
        /// 执行中
        /// </summary>
        [Description("【执行中】")]
        Serving,
        /// <summary>
        /// 取料完成
        /// </summary>
        [Description("取料完成")]
        PickServed,
        /// <summary>
        /// 任务完成
        /// </summary>
        [Description("任务完成")]
        Served,
        /// <summary>
        /// 放弃
        /// </summary>
        [Description("放弃")]
        Delete = 99,

    }
    /// <summary>
    /// 优先级
    /// </summary>
    public enum PriorityEnum
    {
        /// <summary>
        /// 一级
        /// </summary>
        [Description("一级")]
        One = 0,
        /// <summary>
        /// 二级
        /// </summary>
        [Description("二级")]
        Two,
        /// <summary>
        /// 三级
        /// </summary>
        [Description("三级")]
        Three,
    }
    /// <summary>
    /// 接口类型
    /// </summary>
    public enum InterfaceEnum
    {
        [Description("日志上传")]
        TaskLogUpload = 1,
        [Description("立库申请出入库")]
        WMSRequestInOut,
        [Description("立库任务申请删除")]
        WMSDeleteTask,
        [Description("立库申请进入输送线")]
        WMSApplyEnter,
        [Description("立库任务完成")]
        WMSTaskComplete,
        [Description("获取MES物料信息")]
        MESMaterial,
    }
    /// <summary>
    /// 设备类型定义
    /// </summary>
    public enum DeviceTypeEnum
    {
        /// <summary>
        /// 充电站点
        /// </summary>
        [Description("充电站点")]
        AGVCharger = 1,
        /// <summary>
        /// 休息站点
        /// </summary>
        [Description("休息站点")]
        AGVRest,
    }

    /// <summary>
    /// 自动门队列信息状态
    /// </summary>
    public enum DoorArrayEnum
    {
        /// <summary>
        /// 后无车
        /// </summary>
        [Description("后无车")]
        NoBehindCar = 1,
        /// <summary>
        /// 后有车
        /// </summary>
        [Description("后有车")]
        BehindCar,
        /// <summary>
        /// 前有车后无车
        /// </summary>
        [Description("前有车_后无车")]
        FrontAndNoBehindCar,
        /// <summary>
        /// 前有车后有车
        /// </summary>
        [Description("前有车_后有车")]
        FrontAndBehindCar,
        /// <summary>
        /// 不存在
        /// </summary>
        [Description("不存在")]
        NoExist = 404,
    }
    /// <summary>
    /// 反馈给上层系统的任务状态
    /// </summary>
    public enum SchTaskState
    {
        /// <summary>
        /// 取料执行中
        /// </summary>
        [Description("取料执行中")]
        ReceivedTask = 1,
        /// <summary>
        /// 完成取料
        /// </summary>
        [Description("完成取料")]
        CompleteReclaim,
        /// <summary>
        /// 终点任务执行
        /// </summary>
        [Description("终点任务执行")]
        FReceivedTask,
        /// <summary>
        /// 已将物料送到目标位置
        /// </summary>
        [Description("已将物料送到目标位置")]
        FinishTask,
        /// <summary>
        /// 任务取消
        /// </summary>
        [Description("任务取消")]
        CanceledTask,
    }
    /// <summary>
    /// 站点动作
    /// </summary>
    public enum StationActionEnum
    {
        /// <summary>
        /// 提前避让
        /// </summary>
        [Description("提前避让")]
        EarlyAvoidance = 1,
        /// <summary>
        /// 释放队列
        /// </summary>
        [Description("释放队列")]
        ReleaseAGVQueue,
        /// <summary>
        /// 离开休息区
        /// </summary>
        [Description("离开休息区")]
        LeaveRest,
    }
    /// <summary>
    /// 主机任务类型
    /// </summary>
    public enum HostTaskTypeEnum
    {
        /// <summary>
        /// 无任务
        /// </summary>
        [Description("无任务")]
        Zero = 0,
        /// <summary>
        /// 上料
        /// </summary>
        [Description("上料")]
        One,
        /// <summary>
        /// 下料
        /// </summary>
        [Description("下料")]
        Two,
        /// <summary>
        /// 换料
        /// </summary>
        [Description("换料")]
        Three,
    }

    public enum GYHostTaskTypeEnum
    {
        /// <summary>
        /// 无任务
        /// </summary>
        [Description("无任务")]
        Zero = 0,
        /// <summary>
        /// 换料
        /// </summary>
        [Description("换料")]
        One,
        /// <summary>
        /// 下料
        /// </summary>
        [Description("下料")]
        Two,
        /// <summary>
        /// 上料
        /// </summary>
        [Description("上料")]
        Three,
        /// <summary>
        /// 取消
        /// </summary>
        [Description("取消")]
        Four,
    }
    /// <summary>
    /// 请求来源
    /// </summary>
    public enum WMSReqSource
    {
        /// <summary>
        /// 辊压段
        /// </summary>
        [Description("辊压段")]
        One=1,
        /// <summary>
        /// 切卷段
        /// </summary>
        [Description("切卷段")]
        Two,
    }
    /// <summary>
    /// 库区
    /// </summary>
    public enum WMSWareHouse
    {
        /// <summary>
        /// 正极库
        /// </summary>
        [Description("正极库")]
        One=1,
        /// <summary>
        /// 负极库
        /// </summary>
        [Description("负极库")]
        Two,
    }
    /// <summary>
    /// 出入库
    /// </summary>
    public enum WMSInOut
    {
        /// <summary>
        /// 入库
        /// </summary>
        [Description("入库")]
        One=1,
        /// <summary>
        /// 出库
        /// </summary>
        [Description("出库")]
        Two,
    }
}
