using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    #region 系统基础

    /// <summary>
    /// AGV类型
    /// </summary>
    public enum AGVTypeEnum
    {
        /// <summary>
        /// 辊筒AGV
        /// </summary>
        [Description("辊筒AGV")]
        RollerAGV = 1,

        /// <summary>
        /// 举升式AGV
        /// </summary>
        [Description("举升式AGV")]
        LiftAGV,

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
        /// 堆垛式AGV
        /// </summary>
        [Description("堆垛式AGV")]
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
        AllAGV,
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
        [Description("【执行中...】")]
        Serving,

        /// <summary>
        /// 取料完成
        /// </summary>
        [Description("【取料完成】")]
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
    /// 任务状态(旧项目)
    /// </summary>
    public enum TaskStatusEnum
    {
        /// <summary>
        /// 等待中
        /// </summary>
        [Description("等待中")]
        Waiting = 0,

        /// <summary>
        /// 执行中
        /// </summary>
        [Description("执行中")]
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
        Delete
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
    /// 行走方向
    /// </summary>
    public enum WalkDirection
    {
        /// <summary>
        /// 默认不设置，由车体自行决定
        /// </summary>
        [Description("默认不设置")]
        defaultWalk = 0,

        /// <summary>
        /// 正走（车头朝前行驶）
        /// </summary>
        [Description("正走")]
        forward = 1,

        /// <summary>
        /// 倒走（车尾朝前行驶）
        /// </summary>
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
    /// 尺寸类型,大或者小
    /// </summary>
    public enum PineSizeType
    {
        /// <summary>
        /// 未知尺寸
        /// </summary>
        Unknow,
        /// <summary>
        /// 小尺寸
        /// </summary>
        Small = 99,
        /// <summary>
        /// 大尺寸
        /// </summary>
        Big = 999,
    }

    /// <summary>
    /// 站点动作流程方向枚举（拆包区与输送线之间的两个方向）
    /// </summary>
    public enum ActionTypeTwoEnum
    {
        /// <summary>
        /// 1-拆包区-输送线
        /// </summary>
        [Description("拆包区-输送线")]
        Front = 4,

        /// <summary>
        /// 2-输送线-拆包区
        /// </summary>
        [Description("输送线-拆包区")]
        Bck,
    }

    /// <summary>
    /// 自动刷新类型
    /// </summary>
    public enum AutomaticTypeEnum
    {
        /// <summary>
        /// 拆包区-输送线
        /// </summary>
        [Description("拆包区-输送线")]
        Front = 4,

        /// <summary>
        /// 输送线-拆包区
        /// </summary>
        [Description("输送线-拆包区")]
        Back,
    }

    /// <summary>
    /// 物料类型
    /// </summary>
    public enum MaterialTypeEnum
    {
        /// <summary>
        /// B1-1#
        /// </summary>
        [Description("B1-1#")]
        One = 1,

        /// <summary>
        /// B1-2#
        /// </summary>
        [Description("B1-2#")]
        Two,
    }

    /// <summary>
    /// 库位名称
    /// </summary>
    public enum LocationNameEnum
    {
        /// <summary>
        /// 输送线1
        /// </summary>
        [Description("输送线1")]
        one = 1,

        /// <summary>
        /// 输送线2
        /// </summary>
        [Description("输送线2")]
        Two,

        /// <summary>
        /// 输送线3
        /// </summary>
        [Description("输送线3")]
        Three,
    }

    #endregion 系统基础

    #region PLC通讯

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

        [Description("1-开左门")]
        One,

        [Description("2-开右门")]
        Two,

        [Description("3-开中间门")]
        Three,

        [Description("4-关左门")]
        Four,

        [Description("5-关右门")]
        Five,

        [Description("6-关中间门 ")]
        Six,

        [Description("7-关所有门&升阻挡")]
        Seven,
    }

    #endregion PLC通讯

    #region 任务接口

    /// <summary>
    /// 接口类型
    /// </summary>
    public enum InterfaceEnum
    {
        [Description("日志上传")]
        TaskLogUpload = 1,

        /// <summary>
        /// AGV-申请进入
        /// </summary>
        [Description("AGV-申请进入")]
        ApplyEnter,

        /// <summary>
        /// AGV-取货完成/放货完成
        /// </summary>
        [Description("AGV-取货完成/放货完成")]
        TaskComplete,


        /// <summary>
        /// 请求WMS入库口i
        /// </summary>
        [Description("请求WMS入库口")]
        WMS_Kt_Back,

    }

    /// <summary>
    /// 默认任务类型
    /// </summary>
    public enum TaskTypeEnum
    {
        [Description("充电")]
        Charge = 1,

        [Description("休息")]
        Rest,

        [Description("离开休息区")]
        LeaveRest,


        /// <summary>
        /// 100：缓存架空托_到_原丝机台
        /// </summary>
        [Description("100：缓存架空托_到_原丝机台")]
        task100 = 100,
        /// <summary>
        /// 101：原丝机台满_到_缓存架
        /// </summary>
        [Description("101：原丝机台满托_到_缓存架")]
        task101 = 101,

        /// <summary>
        /// 102：缓存架满托_到_立库
        /// </summary>
        [Description("102：缓存架满托_到_立库")]
        task102 = 102,

        /// <summary>
        /// 103：立库口空托_到_缓存架
        /// </summary>
        [Description("103：立库口空托_到_缓存架")]
        task103 = 103,






        /// <summary>
        /// 200-室外满托出库
        /// </summary>
        [Description("200-室外满托出库")]
        out_mt =200,
        /// <summary>
        /// 201-室外空托入库
        /// </summary>
        [Description("201-室外空托入库")]
        out_kt = 201,



        /// <summary>
        /// 300：不合格满托出库
        /// </summary>
        [Description("300-不合格满托出库")]
        task300 = 300,
        /// <summary>
        /// 301-不合格空托盘入库
        /// </summary>
        [Description("301-不合格空托盘入库")]
        task301 = 301,
    }

    /// <summary>
    /// PDA下拉框选择的任务类型
    /// </summary>
    public enum ActionTypeEnum
    {
        /// <summary>
        /// 满料站点搬运
        /// </summary>
        [Description("满料站点搬运")]
        Action7=7,
        /// <summary>
        /// 空轴站点搬运
        /// </summary>
        [Description("空轴站点搬运")]
        Action8,
        /// <summary>
        /// 室外AGV空托入库
        /// </summary>
        [Description("室外AGV空托入库")]
        Action9,
        /// <summary>
        /// 室外AGV满托去碳化
        /// </summary>
        [Description("室外AGV满托  去  碳化")]
        Action10,
        /// <summary>
        /// 50-炭化转运
        /// </summary>
        [Description("50-炭化转运")]
        CarbonizationTransfer = 50,

        /// <summary>
        /// 51-炭化转运-后续
        /// </summary>
        [Description("51-炭化转运-后续")]
        CarbonizationTransferFollowUp = 51,

        /// <summary>
        /// 60-炭化退库
        /// </summary>
        [Description("60-炭化退库")]
        CarbonizationReturn = 60,

        /// <summary>
        /// 61-炭化退库-后续
        /// </summary>
        [Description("61-炭化退库-后续")]
        CarbonizationReturnFollowUp = 61,

        /// <summary>
        /// 70-空管回收
        /// </summary>
        [Description("70-空管回收")]
        EmptyTubeRecycle = 70,

        /// <summary>
        /// 80-爆仓移库
        /// </summary>
        [Description("80-爆仓移库")]
        FullWarehouseMove = 80,

        /// <summary>
        /// 81-爆仓移库-后续
        /// </summary>
        [Description("81-爆仓移库-后续")]
        FullWarehouseMoveFollowUp = 81,
                
        /// <summary>
        /// 充电休息
        /// </summary>
        [Description("充电/休息")]
        Action100 = 100,
    }

    /// <summary>
    /// AWMS_申请进入接口-枚举
    /// </summary>
    public enum AgvApplyEnum
    {
        /// <summary>
        /// WMS_申请放货
        /// </summary>
        [Description("WMS_申请放货")]
        ApplyWMSPut = 1,

        /// <summary>
        /// WMS_申请取货
        /// </summary>
        [Description("WMS_申请取货")]
        ApplyWMSGet = 2
    }

    /// <summary>
    /// WMS_取放货完成接口-枚举
    /// </summary>
    public enum TaskCompleteEnum
    {
        /// <summary>
        /// WMS_放货完成
        /// </summary>
        [Description("WMS_放货完成")]
        WMSPutComplete = 1,

        /// <summary>
        /// WMS_取货完成
        /// </summary>
        [Description("WMS_取货完成")]
        WMSGetComplete = 2
    }

    #endregion 任务接口

    #region 站点动作

    /// <summary>
    /// AGV站点动作
    /// </summary>
    public enum AGVActionEnum
    {
        /// <summary>
        /// AGV 点位下降（放货）
        /// </summary>
        [Description("1-**AGV点位下降**")]
        AGVFetch = 1,

        /// <summary>
        /// AGV点位上升
        /// </summary>
        [Description("2-**AGV点位上升**")]
        AGVFeed,

        /// <summary>
        /// AGV高度举升
        /// </summary>
        [Description("3-AGV高度举升")]
        AGVForkLift01,

        /// <summary>
        /// AGV高度检测并举升
        /// </summary>
        [Description("4-AGV高度检测并举升")]
        AGVForkLift02,

        /// <summary>
        /// AGV有货检测
        /// </summary>
        [Description("5-AGV有货检测")]
        AGVDetection01,

        /// <summary>
        /// AGV无货检测
        /// </summary>
        [Description("6-AGV无货检测")]
        AGVDetection02,

        /// <summary>
        /// 释放AGV所在队列
        /// </summary>
        [Description("7-释放AGV所在队列")]
        ReleaseAGVQueue,

        /// <summary>
        /// 缓存架有货检测
        /// </summary>
        [Description("缓存架有货检测")]
        CacheStatus01,

        /// <summary>
        /// 缓存架无货检测
        /// </summary>
        [Description("缓存架无货检测")]
        CacheStatus02,

        /// <summary>
        /// 系统内缓存架解绑
        /// </summary>
        [Description("系统内缓存架解绑")]
        SysStatus01,

        /// <summary>
        /// 系统内缓存架绑定
        /// </summary>
        [Description("系统内缓存架绑定")]
        SysStatus02,

        /// <summary>
        /// 系统内删除物料信息
        /// </summary>
        [Description("系统内删除物料信息")]
        SysStatus03,

        /// <summary>
        /// 系统内记录取料完成
        /// </summary>
        [Description("系统内记录取料完成")]
        SysStatus04,

        /// <summary>
        /// 系统内记录释放AGV所在队列
        /// </summary>
        [Description("系统内记录释放AGV所在队列")]
        SysStatus05,

        /// <summary>
        /// 系统内停顿让AGV停顿
        /// </summary>
        [Description("系统内停顿让AGV停顿")]
        SysStatus06,

        /// <summary>
        /// 16-等待后续任务生成
        /// </summary>
        [Description("16-等待后续任务生成")]
        SysStatus07,

        /// <summary>
        ///系统内缓存架有物料信息
        /// </summary>
        [Description("系统内缓存架有物料信息")]
        SysStatus08,


        /// <summary>
        /// 【中复室外agv】充电伸出
        /// </summary>
        [Description("【中复室外agv】充电伸出，且到位")]
        BrushReachOut = 31, 
        /// <summary>
        /// 【中复室外agv】充电缩回
        /// </summary>
        [Description("【中复室外agv】充电缩回，且到位")]
        BrushReachIn=33,
  
        /// <summary>
        /// 【中复室外agv】左门
        /// </summary>
        [Description("【中复室外agv】左门开")]
        LeftDoorOpen=35,
        /// <summary>
        /// 【中复室外agv】左门开到位信号
        /// </summary>
        [Description("【中复室外agv】左门开到位")]
        LeftDoorOpenOK,
        /// <summary>
        /// 【中复室外agv】左门关闭
        /// </summary>
        [Description("【中复室外agv】左门关闭")]
        LeftDoorClose,
        /// <summary>
        /// 【中复室外agv】左门关闭到位信号
        /// </summary>
        [Description("【中复室外agv】左门关闭到位")]
        LeftDoorCloseOK,
        /// <summary>
        /// 【中复室外agv】右门
        /// </summary>
        [Description("【中复室外agv】右门开")]
        RightDoorOpen = 40,
        /// <summary>
        /// 【中复室外agv】右门开到位信号
        /// </summary>
        [Description("【中复室外agv】右门开到位")]
        RightDoorOpenOK,
        /// <summary>
        /// 【中复室外agv】右门关闭
        /// </summary>
        [Description("【中复室外agv】右门关闭")]
        RightDoorClose,
        /// <summary>
        /// 【中复室外agv】右门关闭到位信号
        /// </summary>
        [Description("【中复室外agv】右门关闭到位")]
        RightDoorCloseOK,
        /// <summary>
        /// 【中复室外agv】中间门
        /// </summary>
        [Description("【中复室外agv】中间门开")]
        MiddleDoorOpen = 45,
        /// <summary>
        /// 【中复室外agv】中间门开到位信号
        /// </summary>
        [Description("【中复室外agv】中间门开到位")]
        MiddleDoorOpenOK,
        /// <summary>
        /// 【中复室外agv】中间门关闭
        /// </summary>
        [Description("【中复室外agv】中间门关闭")]
        MiddleDoorClose,
        /// <summary>
        /// 【中复室外agv】中间门关闭到位信号
        /// </summary>
        [Description("【中复室外agv】中间门关闭到位")]
        MiddleDoorCloseOK,
        /// <summary>
        /// 7关所有门且升阻挡
        /// </summary>   
        [Description("【中复室外agv】7关所有门且升阻挡")]     
        door_7,
        /// <summary>
        /// 【中复室外agv】复位门信号
        /// </summary>
        [Description("【中复室外agv】复位门信号")]
        ResetDoor = 50,         
        /// <summary>
        /// 59-按钮确认di0,换向
        /// </summary>
        [Description("59-按钮确认di0,换向")]
        btnChange = 59,
        /// <summary>
        /// 60-按钮确认di0,生成返空任务
        /// </summary>
        [Description("60-按钮确认di0,生成返空任务")]
        buttonOk = 60,
        /// <summary>
        /// 暂时不用【中复WMS】申请立库-放货-等待允许
        /// </summary>
        [Description("【中复WMS】申请立库-放货-等待允许")]
        WMS_Put_Apply,
        /// <summary>
        /// 【中复WMS】放货完成
        /// </summary>
        [Description("【中复WMS】放货完成")]
        WMS_Put_ApplyFinish,
        /// <summary>
        /// 暂时不用【中复WMS】申请立库-取货-等待允许
        /// </summary>
        [Description("【中复WMS】申请立库-取货-等待允许")]
        WMS_Get_Apply,
        /// <summary>
        /// 【中复WMS】取货完成
        /// </summary>
        [Description("【中复WMS】取货完成")]
        WMS_Get_ApplyFinish,
        /// <summary>
        /// 【中复立库输送线】AGV申请取货,等待允许1
        /// </summary>
        [Description("【中复立库输送线】AGV申请取货,等待允许-申请1")]
        AGV_ApplyGet_1,
        /// <summary>
        /// 【中复立库输送线】AGV申请取货，等待允许（第2路）
        /// </summary>
        [Description("【中复立库输送线】AGV申请取货,等待允许-申请2")]
        AGV_ApplyGet_2,
        /// <summary>
        /// 【中复立库输送线】AGV申请取货，等待允许（第3路）
        /// </summary>
        [Description("【中复立库输送线】AGV申请取货,等待允许-申请3")]
        AGV_ApplyGet_3,
        /// <summary>
        /// 【中复立库输送线】AGV取货完成,等待反馈1
        /// </summary>
        [Description("【中复立库输送线】AGV取货完成,等待反馈-1")]
        AGV_GetFinish_1,
        /// <summary>
        /// 【中复立库输送线】AGV取货完成，等待反馈（第2路）
        /// </summary>
        [Description("【中复立库输送线】AGV取货完成,等待反馈-2")]
        AGV_GetFinish_2,
        /// <summary>
        /// 【中复立库输送线】AGV取货完成，等待反馈（第3路）
        /// </summary>
        [Description("【中复立库输送线】AGV取货完成,等待反馈-3")]
        AGV_GetFinish_3, 
        /// <summary>
        /// 【中复立库输送线】 取货PLC信号复位
        /// </summary>
        [Description("【中复立库输送线】 取货PLC信号复位")]
        AGV_GetReset,
        /// <summary>
        /// 【中复立库输送线】AGV申请放空货，等待允许（第1路）
        /// </summary>
        [Description("【中复立库输送线】AGV申请放空货,等待允许-申请1")]
        AGV_ApplyPut_1,
        /// <summary>
        /// 【中复立库输送线】AGV申请放空货，等待允许（第2路）
        /// </summary>
        [Description("【中复立库输送线】AGV申请放空货,等待允许-申请2")]
        AGV_ApplyPut_2,
        /// <summary>
        /// 【中复立库输送线】AGV申请放空货，等待允许（第3路）
        /// </summary>
        [Description("【中复立库输送线】AGV申请放空货,等待允许-申请3")]
        AGV_ApplyPut_3,
        /// <summary>
        /// 【中复立库输送线】AGV取放空完成,等待反馈1
        /// </summary>
        [Description("【中复立库输送线】AGV放空货完成,等待反馈-1")]
        AGV_PutFinish_1,
        /// <summary>
        /// 【中复立库输送线】AGV放空货完成，等待反馈（第2路）
        /// </summary>
        [Description("【中复立库输送线】AGV放空货完成,等待反馈-2")]
        AGV_PutFinish_2,
        /// <summary>
        /// 【中复立库输送线】AGV放空货完成，等待反馈（第3路）
        /// </summary>
        [Description("【中复立库输送线】AGV放空货完成,等待反馈-3")]
        AGV_PutFinish_3,
        /// <summary>
        /// 【中复立库输送线】 取货PLC信号复位
        /// </summary>
        [Description("【中复立库输送线】 放空货PLC信号复位")]
        AGV_PutReset,

    
        #region 【agv进满托】右边辊道+左边辊道  
        /// <summary>
        /// 写入agv准备进料/出料
        /// </summary>
        [Description("写入agv准备进料/出料")]
        all_109_all=130,
        /// <summary>
        /// 写入agv辊道要进数量
        /// </summary>
        [Description("写入agv辊道要进数量")]
        W_four120,
        //====================================================================
        /// <summary>
        /// 读取agv辊道可以进料 1
        /// </summary>
        [Description("读取agv辊道可以进料1")]
        Right_120,
        /// <summary>
        /// 写入agv辊道对接设备可以出料1
        /// </summary>
        [Description("写入agv辊道对接设备可以出料1")]
        Right_111,
        /// <summary>
        /// 读取agv辊道单卷进料完成1
        /// </summary>
        [Description("读取agv辊道单卷进料完成1")]
        Right_122,
        /// <summary>
        /// 【复位】对接设备可以出料1
        /// </summary>
        [Description("【复位】对接设备可以出料1")]
        Right_111_reset1,
        //====================================================================
        /// <summary>
        /// 写入agv辊道对接设备可以出料2
        /// </summary>
        [Description("写入agv辊道对接设备可以出料2")]
        Right_111_2,
        /// <summary>
        /// 读取agv辊道可以进料2 
        /// </summary>
        [Description("读取agv辊道可以进料2")]
        Right_120_2,
        /// <summary>
        /// 读取agv辊道单卷进料完成2
        /// </summary>
        [Description("读取agv辊道单卷进料完成2")]
        Right_122_2,
        /// <summary>
        /// 【复位】对接设备可以出料2
        /// </summary>
        [Description("【复位】对接设备可以出料2")]
        Right_111_reset2,
        //===================================================================
        /// <summary>
        /// 写入agv辊道对接设备可以出料3
        /// </summary>
        [Description("写入agv辊道对接设备可以出料3")]
        Right_111_3,
        /// <summary>
        /// 读取agv辊道可以进料3
        /// </summary>
        [Description("读取agv辊道可以进料3")]
        Right_120_3,
        /// <summary>
        /// 读取agv辊道单卷进料完成3
        /// </summary>
        [Description("读取agv辊道单卷进料完成3")]
        Right_122_3,
        /// <summary>
        /// 【复位】对接设备可以出料3
        /// </summary>
        [Description("【复位】对接设备可以出料3")]
        Right_111_reset3,
        //==================================================================== 
        /// <summary>
        /// 写入agv，对接设备所有出料完成
        /// </summary>
        [Description("写入agv，对接设备所有出料完成")]
        Right_113,
        /// <summary>
        /// 【复位】写入agv，对接设备所有出料完成
        /// </summary>
        [Description("【复位】写入agv，对接设备所有出料完成")]
        Right_113Zero,
        /// <summary>
        /// 【复位】写入agv准备进料/出料
        /// </summary>
        [Description("【复位】写入agv准备进料/出料")]
        all_109_false,
        /// <summary>
        /// 【复位】辊道要进数量写0
        /// </summary>
        [Description("【复位】辊道要进数量写0")]
        W_four120Zero,
        #endregion

        #region 【背负车立库输送线】申请PLC
        /// <summary>
        /// 【背负车立库输送线】申请PLC取货，等待允许
        /// </summary>
        [Description("【背负车立库输送线】申请PLC取,等待允许")]
        AGV_ApplyGet,
        /// <summary>
        /// 【背负车立库输送线】取货完成，等待PLC反馈
        /// </summary>
        [Description("【背负车立库输送线】取完成,等待PLC反馈")]
        AGV_GetFinish,
        /// <summary>
        /// 【背负车立库输送线】申请PLC放货，等待允许
        /// </summary>
        [Description("【背负车立库输送线】申请PLC放,等待允许")]
        AGV_ApplyPut,
        /// <summary>
        /// 【背负车立库输送线】放货完成，等待PLC反馈
        /// </summary>
        [Description("【背负车立库输送线】放完成,等待PLC反馈")]
        AGV_PutFinish,
        /// <summary>
        /// 【背负车立库输送线】复位已写入的PLC信号
        /// </summary>
        [Description("【背负车立库输送线】复位写入的PLC信号")]
        AGV_PutReset_BeiFu,
        #endregion

        #region 【agv出空托】右边辊道+左边辊道  
        /// <summary>
        /// 读取agv可以出料
        /// </summary>
        [Description("读取agv可以出料")]
        Read_123124_1=160,
        /// <summary>
        /// 写入对接设备可以进料
        /// </summary>
        [Description("写入对接设备可以进料")]
        Write_114115_1,
        /// <summary>
        /// 【复位】写入对接设备可以进料
        /// </summary>
        [Description("【复位】写入对接设备可以进料")]
        Right_Write_114115_1,
        //====================================================================  
        /// <summary>
        /// 读取agv，所有左右料卷出料完毕
        /// </summary>
        [Description("读取agv，所有左右料卷出料完毕")]
        Read_125126_all,
        /// <summary>
        /// 写入 对接设备,左右进料完成
        /// </summary>
        [Description("写入 对接设备,左右进料完成")]
        Write_116117_all,
        /// <summary>
        /// 【复位】写入 对接设备,左右进料完成
        /// </summary>
        [Description("【复位】写入 对接设备,左右进料完成")]
        Reset_Write_116117_all,
        #endregion
        /// <summary>
        /// 室外AGV取货，读取输送线出口光电为0，agv入口光电为0
        /// </summary>
        [Description("室外AGV取货，读取输送线出口光电为0，agv入口光电为0")]
        Read_MTSSX_gd = 166,
        /// <summary>
        /// di4开[true]
        /// </summary>
        [Description("di4开[true]")]
        DI4_Open=167,
        /// <summary>
        /// di4关[false]
        /// </summary>
        [Description("di4关[false]")]
        DI4_Close=168,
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
        /// 是否关闭楼层点位
        /// </summary>
        [Description("是否关闭楼层点位")]
        IsCloseCallFloor,

        /// <summary>
        /// 写入目标楼层
        /// </summary>
        [Description("写入目标楼层")]
        WriteTargetFloor,

        /// <summary>
        /// 关闭电梯门
        /// </summary>
        [Description("关闭电梯门")]
        CloseDoor,

        /// <summary>
        /// 打开电梯门
        /// </summary>
        [Description("打开电梯门")]
        OpenDoor,

        /// <summary>
        /// 写入下一个站点楼层
        /// </summary>
        [Description("写入下一个站点楼层")]
        WriteNextFloor,

        /// <summary>
        /// 切换地图
        /// </summary>
        [Description("切换地图")]
        SwitchMap,

        /// <summary>
        /// 释放关闭电梯门
        /// </summary>
        [Description("释放关闭电梯门")]
        ReleaseCloseDoor,

        /// <summary>
        /// 释放打开电梯门
        /// </summary>
        [Description("释放打开电梯门")]
        ReleaseOpenDoor,

        /// <summary>
        /// 关闭楼层点位
        /// </summary>
        [Description("关闭楼层点位")]
        CloseCallFloor,

        /// <summary>
        /// 无条件打开电梯门
        /// </summary>
        [Description("无条件打开电梯门")]
        OpenDoorOne,

        /// <summary>
        /// 无条件关闭电梯门
        /// </summary>
        [Description("无条件关闭电梯门")]
        CloseDoorOne,

        /// <summary>
        /// 如果进入电梯需要申请最终站点里面的组
        /// </summary>
        [Description("如果进入电梯需要申请最终站点里面的组")]
        ApplyDt,

        /// <summary>
        /// 15-离开充电区
        /// </summary>
        [Description("15-离开充电区")]
        LeaveRest,
        /// <summary>
        /// 16-站点停顿
        /// </summary>
        [Description("16-站点停顿")]
        StationStop,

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

    #endregion 站点动作
}