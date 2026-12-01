using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    /// <summary>
    /// AGV 车型抽象基类：用一个 AGVModel（含 AGVStateServer 的 PLC IO、AGVWebAPI）成员，
    /// 把不同车型的差异化动作统一抽象为 virtual 方法，子类按车型（AGVTypeEnum）override。
    /// 所有以 W_/R_ 开头的方法中，方法名里的数字就是 PLC 点位号（如 W_zero109 写 109 号点位），
    /// 基类默认返回 false 表示"该车型不支持此动作"。
    /// </summary>
    public class AGVSuperClass
    {
        /// <summary>
        /// 该车型实例绑定的 AGV 运行模型（状态、IO 点位、日志等）
        /// </summary>
        public AGVModel AGVModel { get; set; }

        /// <summary>
        /// 记录时间的起始时间
        /// </summary>
        public DateTime startime { get; set; }

        //public ModbusPine ModbusPine { get; set; }

        /// <summary>
        /// 动作超时判断：以 startime 为起点，与配置项 AgvTimeOut（秒）比较。
        /// 注意实际语义与命名相反——未超时返回 true，已超时返回 false，
        /// 因此循环条件写成 while (... &amp;&amp; AGVActionTimeOut) 才是"动作仍在超时窗口内，继续等待"。
        /// </summary>
        public bool AGVActionTimeOut
        {
            get
            {
                TimeSpan timeSpan = DateTime.Now - startime;
                // 只折算分、秒（未累加小时），动作持续超过 1 小时会被截断成很小的秒数
                int times = timeSpan.Minutes * 60 + timeSpan.Seconds;
                // 达到配置的超时秒数 → 返回 false，表示"已超时"
                if (times >= GlobalValues.GetSetting().AgvTimeOut) return false;
                return true;
            }
        }

        /// <summary>
        /// 停顿等待（Pause 的基类实现）：在 AvoidTime 时长内按 PineMath.MaxTime 间隔空转，
        /// 供会车/避让时暂停动作；到时返回 true。
        /// </summary>
        private bool Stop()
        {
            DateTime dateTime = DateTime.Now;
            // 仅在系统运行中（isClosing=true）才停顿
            while (GlobalValues.isClosing)
            {
                TimeSpan timeSpan = DateTime.Now - dateTime;
                int times = timeSpan.Minutes * 60 + timeSpan.Seconds;
                // 停顿达到避让时长 AvoidTime 即结束
                if (times >= GlobalValues.GetSetting().AvoidTime) return true;
                Task.Delay(PineMath.MaxTime).Wait();
            }
            return true;
        }

        /// <summary>
        /// 构造函数：绑定该车型要操作的 AGV 模型
        /// </summary>
        /// <param name="aGVModel">AGV 运行模型实例</param>
        public AGVSuperClass(AGVModel aGVModel)
        {
            AGVModel = aGVModel;
        }
        /// <summary>
        /// AGV举升方法：把货叉/举升机构驱动到指定高度（或切换举升/下降状态）。
        /// 基类空实现，由各车型子类 override 成具体的 PLC 点位写入 + 到位回读逻辑。
        /// </summary>
        /// <param name="height">目标高度（mm），各车型的基准/限幅不同</param>
        /// <param name="isLift">true=举升取货，false=下降放货（部分车型忽略此参数）</param>
        /// <returns>true=已到目标高度/状态；false=超时或该车型不支持</returns>
        public virtual bool ForkLift(float height, bool isLift) { return false; }
        /// <summary>
        /// 用于检测当前高度或者举升状态是否满足记录状态
        /// </summary>
        /// <param name="height">要校验的高度（mm）</param>
        /// <param name="isLift">要校验的举升状态</param>
        /// <returns>true=当前高度/状态与期望一致；false=不一致或该车型不支持</returns>
        public virtual bool IsForkLift(float height, bool isLift) { return false; }
        /// <summary>
        /// 偏移量
        /// </summary>
        /// <param name="Offset">左右偏移量</param>
        /// <returns>true=偏移动作完成；false=超时或该车型不支持</returns>
        public virtual bool Deviation(int Offset) { return false; }
        /// <summary>
        /// 调整宽度
        /// </summary>
        /// <param name="Offset">目标宽度值</param>
        /// <returns>true=调宽完成；false=超时或该车型不支持</returns>
        public virtual bool AdjustWidth(int Offset) { return false; }
        /// <summary>
        /// 满料轴取放料
        /// </summary>
        /// <param name="Offset">取/放料的轴号或料位标识</param>
        /// <returns>true=取放动作完成；false=超时或该车型不支持</returns>
        public virtual bool IsTake(int Offset) { return false; }
        /// <summary>
        /// 先验证高度再举升
        /// </summary>
        /// <param name="frontheight">动作前应具备的当前高度（前置校验值）</param>
        /// <param name="height">举升目标高度</param>
        /// <param name="isLift">true=举升，false=下降</param>
        /// <returns>true=前置高度校验通过且举升到位；false=前置高度不符或举升超时</returns>
        public virtual bool IsHeightForkLift(float frontheight, float height, bool isLift) { return false; }
        /// <summary>
        /// 到位信号：直接取 AGVStateServer 的导航状态是否为 Arrived
        /// </summary>
        /// <returns>true=已到位；false=未到位</returns>
        public virtual bool IsArrived() { return AGVModel.AGVStateServer.AGVNavigatingState == AGVNavigateStateEnum.Arrived; }
        /// <summary>
        /// agv背板物料检测
        /// </summary>
        /// <param name="isExist">期望的有货(true)/无货(false)状态</param>
        /// <returns>true=检测结果与期望一致；false=不一致或检测超时</returns>
        public virtual bool MaterialDetection(bool isExist) { return false; }
        /// <summary>
        /// 缓存架有货检测
        /// </summary>
        /// <param name="isExist">期望的有货(true)/无货(false)状态</param>
        /// <returns>true=检测结果与期望一致；false=不一致或检测超时</returns>
        public virtual bool MaterialDetection02(bool isExist) { return false; }//20250901
        /// <summary>
        /// di4开[true]关[false]
        /// </summary>
        /// <param name="isOpen">true=闭合 DI4，false=断开 DI4</param>
        /// <returns>true=写入成功；false=写入失败或该车型不支持</returns>
        public virtual bool DI4_OpenClose(bool isOpen) { return false; }//20260629



        
        /// <summary>
        /// 停顿：调用 Stop() 按配置的避让时长 AvoidTime 暂停，供会车/避让时使用
        /// </summary>
        /// <returns>true=停顿时长结束</returns>
        public virtual bool Pause() { return Stop(); }

        /// <summary>
        /// 复位开关门：把门控点位恢复到初始（0）状态
        /// </summary>
        /// <returns>true=复位成功；false=复位超时或该车型不支持</returns>
        public virtual bool Reset() { return false; }
 
 
        /// <summary>
        /// 打开或关闭前雷达
        /// </summary>
        /// <param name="value">true=打开，false=关闭</param>
        /// <returns>true=回读状态已生效；false=超时或该车型不支持</returns>
        public virtual bool OpenOrCloseFront(bool value) { return false; }
        /// <summary>
        /// 打开或关闭后雷达
        /// </summary>
        /// <param name="value">true=打开，false=关闭</param>
        /// <returns>true=回读状态已生效；false=超时或该车型不支持</returns>
        public virtual bool OpenOrCloseBck(bool value) { return false; }
        /// <summary>
        /// 打开或关闭左右侧雷达1
        /// </summary>
        /// <param name="value">true=打开，false=关闭</param>
        /// <returns>true=回读状态已生效；false=超时或该车型不支持</returns>
        public virtual bool OpenOrCloseLeftRight01(bool value) { return false; }
        /// <summary>
        /// 打开或关闭左右侧雷达2
        /// </summary>
        /// <param name="value">true=打开，false=关闭</param>
        /// <returns>true=回读状态已生效；false=超时或该车型不支持</returns>
        public virtual bool OpenOrCloseLeftRight02(bool value) { return false; }
        /// <summary>
        /// 打开前雷达侧相机自动定位
        /// </summary>
        /// <returns>true=定位动作执行完成；false=超时或该车型不支持</returns>
        public virtual bool OpenFrontCamera() { return false; }
        /// <summary>
        /// 打开后雷达侧相机自动定位
        /// </summary>
        /// <returns>true=定位动作执行完成；false=超时或该车型不支持</returns>
        public virtual bool OpenBackCamera() { return false; }
        /// <summary>
        /// 物料检测信号1
        /// </summary>
        /// <param name="isExist">期望的有货(true)/无货(false)状态</param>
        /// <returns>true=信号1与期望一致；false=不一致或该车型不支持</returns>
        public virtual bool MaterialDetection1(bool isExist) { return false; }
        /// <summary>
        /// 物料检测信号2
        /// </summary>
        /// <param name="isExist">期望的有货(true)/无货(false)状态</param>
        /// <returns>true=信号2与期望一致；false=不一致或该车型不支持</returns>
        public virtual bool MaterialDetection2(bool isExist) { return false; }
    
        /// <summary>
        /// 写入设备类型
        /// </summary>
        /// <param name="isExist">要写入 PLC 的设备类型编码</param>
        /// <returns>true=回读与写入值一致；false=超时或该车型不支持</returns>
        public virtual bool WriteDeviceType(int isExist) { return false; }
        /// <summary>
        /// 人工确认di0
        /// </summary>
        /// <returns>true=DI0 人工确认按钮已触发；false=未触发</returns>
        public virtual bool personOk() { return true; }
 
        /// <summary>
        /// agv有货检测
        /// </summary>
        /// <returns>true=检测到有货；false=无货或该车型不支持</returns>
        public virtual bool agvAvailable() { return false; }
        /// <summary>
        /// agv无货检测
        /// </summary>
        /// <returns>true=检测到无货；false=有货或该车型不支持</returns>
        public virtual bool agvOutOfStock() { return false; }








        /// <summary>
        /// 中转输送线信号，，做任务之前都需要写入true  
        /// </summary>
        /// <param name="value">要写入 109 号点位的电平</param>
        /// <returns>true=回读与写入一致；false=超时/不在自动/车型不支持</returns>
        public virtual bool W_zero109(bool value) { return false; }
        /// <summary>
        /// 左辊道对接设备可以出料
        /// </summary>
        /// <param name="value">要写入 110 号点位的电平</param>
        /// <returns>true=回读与写入一致；false=超时/不在自动/车型不支持</returns>
        public virtual bool W_zero110(bool value) { return false; }
        /// <summary>
        /// 右辊道对接设备可以出料
        /// </summary>
        /// <param name="value">要写入 111 号点位的电平</param>
        /// <returns>true=回读与写入一致；false=超时/不在自动/车型不支持</returns>
        public virtual bool W_zero111(bool value) { return false; }
        /// <summary>
        /// 左辊道对接设备出料完成
        /// </summary>
        /// <param name="value">要写入 112 号点位的电平</param>
        /// <returns>true=回读与写入一致；false=超时/不在自动/车型不支持</returns>
        public virtual bool W_zero112(bool value) { return false; }
        /// <summary>
        /// 右辊道对接设备出料完成
        /// </summary>
        /// <param name="value">要写入 113 号点位的电平</param>
        /// <returns>true=回读与写入一致；false=超时/不在自动/车型不支持</returns>
        public virtual bool W_zero113(bool value) { return false; }
        /// <summary>
        /// 左辊道对接设备可以进料
        /// </summary>
        /// <param name="value">要写入 114 号点位的电平</param>
        /// <returns>true=回读与写入一致；false=超时/不在自动/车型不支持</returns>
        public virtual bool W_zero114(bool value) { return false; }
        /// <summary>
        /// 右辊道对接设备可以进料
        /// </summary>
        /// <param name="value">要写入 115 号点位的电平</param>
        /// <returns>true=回读与写入一致；false=超时/不在自动/车型不支持</returns>
        public virtual bool W_zero115(bool value) { return false; }
        /// <summary>
        /// 左辊道对接设备进料完成
        /// </summary>
        /// <param name="value">要写入 116 号点位的电平</param>
        /// <returns>true=回读与写入一致；false=超时/不在自动/车型不支持</returns>
        public virtual bool W_zero116(bool value) { return false; }
        /// <summary>
        /// 右辊道对接设备进料完成
        /// </summary>
        /// <param name="value">要写入 117 号点位的电平</param>
        /// <returns>true=回读与写入一致；false=超时/不在自动/车型不支持</returns>
        public virtual bool W_zero117(bool value) { return false; }


        /// <summary>
        /// 左辊道可以进料（读 119 号只读点）
        /// </summary>
        /// <returns>true=PLC 回读 119 为高电平</returns>
        public virtual bool R_zero119() { return AGVModel.AGVStateServer.BReadOnly119 == true; }
        /// <summary>
        /// 右辊道可以进料（读 120 号只读点）
        /// </summary>
        /// <returns>true=PLC 回读 120 为高电平</returns>
        public virtual bool R_zero120() { return AGVModel.AGVStateServer.BReadOnly120 == true; }
        /// <summary>
        /// 左辊道单个进料完成（读 121 号只读点）
        /// </summary>
        /// <returns>true=PLC 回读 121 为高电平</returns>
        public virtual bool R_zero121() { return AGVModel.AGVStateServer.BReadOnly121 == true; }
        /// <summary>
        /// 右辊道单个进料完成（读 122 号只读点）
        /// </summary>
        /// <returns>true=PLC 回读 122 为高电平</returns>
        public virtual bool R_zero122() { return AGVModel.AGVStateServer.BReadOnly122 == true; }
        /// <summary>
        /// 左辊道可以出料（读 123 号只读点）
        /// </summary>
        /// <returns>true=PLC 回读 123 为高电平</returns>
        public virtual bool R_zero123() { return AGVModel.AGVStateServer.BReadOnly123 == true; }
        /// <summary>
        /// 右辊道可以出料（读 124 号只读点）
        /// </summary>
        /// <returns>true=PLC 回读 124 为高电平</returns>
        public virtual bool R_zero124() { return AGVModel.AGVStateServer.BReadOnly124 == true; }
        /// <summary>
        /// 左辊道出料完成（读 125 号只读点）
        /// </summary>
        /// <returns>true=PLC 回读 125 为高电平</returns>
        public virtual bool R_zero125() { return AGVModel.AGVStateServer.BReadOnly125 == true; }
        /// <summary>
        /// 右辊道出料完成（读 126 号只读点）
        /// </summary>
        /// <returns>true=PLC 回读 126 为高电平</returns>
        public virtual bool R_zero126() { return AGVModel.AGVStateServer.BReadOnly126 == true; }
  


        /// <summary>
        /// 左辊道要进数量-写入（写 119 号数值寄存器）
        /// </summary>
        /// <param name="num">要进的货物数量</param>
        /// <returns>true=回读值与写入值一致；false=超时/不在自动/车型不支持</returns>
        public virtual bool W_four119(int num) { return false; }
        /// <summary>
        /// 右辊道要进数量-写入（写 120 号数值寄存器）
        /// </summary>
        /// <param name="num">要进的货物数量</param>
        /// <returns>true=回读值与写入值一致；false=超时/不在自动/车型不支持</returns>
        public virtual bool W_four120(int num) { return false; }


        /// <summary>
        /// 充电推杆动作且到位【 0复位/1伸/2缩】（写 123 号数值寄存器）
        /// </summary>
        /// <param name="num">0=复位，1=伸出，2=缩回</param>
        /// <returns>true=指令回读一致且限位到位信号满足；false=超时/不在自动/车型不支持</returns>
        public virtual bool W_four123(int num) { return false; }


        /// <summary>
        /// 开关门及货物进出【1开左门/2开右门/3开中间/4关左门/5关右门/6关中间/7关所有门且升阻挡】（写 124 号数值寄存器）
        /// </summary>
        /// <param name="num">门控动作码，取值 1~7</param>
        /// <returns>true=回读与写入一致；false=超时/不在自动/车型不支持</returns>
        public virtual bool W_four124(int num) { return false; }
 
    }
}
