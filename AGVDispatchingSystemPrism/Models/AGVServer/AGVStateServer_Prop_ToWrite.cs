namespace AGVDispatchingSystemPrism.Models
{

    /// <summary>
    /// 0x 线圈区与 4x 保持寄存器区（地址 109 起）的读写镜像属性（分部类）。
    /// 这些属性是“动作握手”的载体：业务层（AGVType 下的 RollerClass、DualLiftClass 等）先把命令写到车体对应地址，
    /// ReadFun 每轮再整块回读（线圈 109 起 20 个、保持寄存器 109 起 15 个）刷新这里，
    /// 业务层通过比较“我写的值”和“回读的值”判断动作是否被 PLC 接受并完成。
    /// 所以这里的属性既可能是调度下发的命令镜像，也可能是车体反馈的实际状态，取决于具体点位。
    /// </summary>
    public partial class AGVStateServer
    {

//0xRead------------------------------------------------------------------------------------------------------
        /// <summary>
        /// 中转输送线信号，写入agv准备进料/出料
        /// </summary>
        public bool BReadOnly109 { get; set; }
        /// <summary>
        /// 中转输送线信号，写入左辊道对接设备可以出料
        /// </summary>
        public bool BReadOnly110 { get; set; }
        /// <summary>
        /// 中转输送线信号，写入右辊道对接设备可以出料
        /// </summary>
        public bool BReadOnly111 { get; set; }
        /// <summary>
        /// 中转输送线信号写入左辊道对接设备_所有_出料完成
        /// </summary>
        public bool BReadOnly112 { get; set; }
        /// <summary>
        /// 中转输送线信号，写入右辊道对接设备_所有_出料完成
        /// </summary>
        public bool BReadOnly113 { get; set; }
        /// <summary>
        ///中转输送线信号，写入左辊道对接设备可以进料
        /// </summary>
        public bool BReadOnly114 { get; set; }
        /// <summary>
        /// 中转输送线信号，写入右辊道对接设备可以进料
        /// </summary>
        public bool BReadOnly115 { get; set; }
        /// <summary>
        /// 中转输送线信号，写入左辊道对接设备进料完成
        /// </summary>
        public bool BReadOnly116 { get; set; }
        /// <summary>
        /// 中转输送线信号，写入右辊道对接设备进料完成
        /// </summary>
        public bool BReadOnly117 { get; set; }
        /// <summary>
        /// 心跳
        /// </summary>
        public bool BReadOnly118 { get; set; }
        /// <summary>
        /// 左辊道可以进料
        /// </summary>
        public bool BReadOnly119 { get; set; }
        /// <summary>
        /// 右辊道可以进料
        /// </summary>
        public bool BReadOnly120 { get; set; }
        /// <summary>
        ///  左辊道进料完成,单个左料卷进料完成
        /// </summary>
        public bool BReadOnly121 { get; set; }
        /// <summary>
        /// 右辊道进料完成,单个左料卷进料完成
        /// </summary>
        public bool BReadOnly122 { get; set; }
        /// <summary>
        ///左辊道可以出料
        /// </summary>
        public bool BReadOnly123 { get; set; }
        /// <summary>
        /// 右辊道可以出料
        /// </summary>
        public bool BReadOnly124 { get; set; }
        /// <summary>
        /// 左辊道 所有卷出料完毕
        /// </summary>
        public bool BReadOnly125 { get; set; }
        /// <summary>
        /// 右辊道 所有左料卷出料完毕
        /// </summary>
        public bool BReadOnly126 { get; set; }


//4xRead-------------------------------------------------------------------- 
        /// <summary>
        /// 定位完成-反馈1
        /// </summary>
        public ushort ReadWrite109 { get; set; }
        /// <summary>
        /// PLC当前状态-1手动2故障3自动
        /// </summary>
        public ushort ReadWrite110 { get; set; }
  
        /// <summary>
        /// 4x 区 111 号保持寄存器的回读值；含义随车型 PLC 程序而定，由 AGVType 子类按自身约定解释
        /// </summary>
        public ushort ReadWrite111 { get; set; }
 
        /// <summary>
        /// 4x 区 112 号保持寄存器的回读值；含义随车型 PLC 程序而定
        /// </summary>
        public ushort ReadWrite112 { get; set; }
   
        /// <summary>
        /// 举升高度类动作的参数回读；双举升车型在收到动作完成标志（109=1）时用它和下发高度比对
        /// </summary>
        public ushort ReadWrite113 { get; set; }
        /// <summary>
        /// 进出料状态【0无状态/1出料或进料中/2进料或出料完成】
        /// </summary>
        public ushort ReadWrite114 { get; set; }
        /// <summary>
        /// 各传感器状态，bit
        /// 原始 16 位字，ReadFun 里由 BinarySystem 逐位拆到下面的 ReadWrite115_bit1~bit16
        /// （bit1 对应最低位 bit0，bit16 对应最高位 bit15）
        /// </summary>
        public ushort ReadWrite115 { get; set; }
        /// <summary>
        /// 左电动门开门到位
        /// </summary>
        public ushort ReadWrite115_bit1 { get; set; }
        /// <summary>
        /// 左电动门关到位
        /// </summary>
        public ushort ReadWrite115_bit2 { get; set; }
        /// <summary>
        /// 右电动门开门到位
        /// </summary>
        public ushort ReadWrite115_bit3 { get; set; }
        /// <summary>
        /// 右电动门关到位
        /// </summary>
        public ushort ReadWrite115_bit4 { get; set; }
        /// <summary>
        /// 前电动门开门到位
        /// </summary>
        public ushort ReadWrite115_bit5 { get; set; }
        /// <summary>
        /// 前电动门关到位
        /// </summary>
        public ushort ReadWrite115_bit6 { get; set; }
        /// <summary>
        /// 充电推杆伸出到位
        /// </summary>
        public ushort ReadWrite115_bit7{ get; set; }
        /// <summary>
        /// 充电推杆缩回到位
        /// </summary>
        public ushort ReadWrite115_bit8 { get; set; }
        /// <summary>
        /// 右侧光电感应1
        /// </summary>
        public ushort ReadWrite115_bit9 { get; set; }
        /// <summary>
        /// 右侧光电感应2
        /// </summary>
        public ushort ReadWrite115_bit10 { get; set; }
        /// <summary>
        /// 右侧光电感应3
        /// </summary>
        public ushort ReadWrite115_bit11 { get; set; }
        /// <summary>
        /// 右侧光电感应4
        /// </summary>
        public ushort ReadWrite115_bit12{ get; set; }
        /// <summary>
        /// 左侧光电感应1
        /// </summary>
        public ushort ReadWrite115_bit13 { get; set; }
        /// <summary>
        /// 左侧光电感应2
        /// </summary>
        public ushort ReadWrite115_bit14 { get; set; }
        /// <summary>
        /// 左侧光电感应3
        /// </summary>
        public ushort ReadWrite115_bit15 { get; set; }
        /// <summary>
        /// 左侧光电感应4
        /// </summary>
        public ushort ReadWrite115_bit16 { get; set; }



        /// <summary>
        /// 4x 区 116 号保持寄存器的回读值；双举升车型在下降类动作时用它和下发的目标值比对，确认动作到位
        /// </summary>
        public ushort ReadWrite116 { get; set; }
        /// <summary>
        /// 左辊道要进数量
        /// </summary>
        public ushort ReadWrite119 { get; set; }
        /// <summary>
        /// 右辊道要进数量
        /// </summary>
        public ushort ReadWrite120 { get; set; }
       
        /// <summary>
        /// 4x 区 121 号保持寄存器的回读值；双举升车型在动作握手时用它确认参数已被 PLC 清零/接受
        /// </summary>
        public ushort ReadWrite121 { get; set; }
        /// <summary>
        /// 充电推杆动作 【1伸 2缩】
        /// </summary>
        public ushort ReadWrite122 { get; set; }
        /// <summary>
        /// 开关门及货物进出  0【1.开左门 2开右门 3开中间们  4关左门  5关右门 6关中间门 7关所有门且升阻挡】
        /// </summary>
        public ushort ReadWrite123 { get; set; }
 
        /// <summary>
        /// 4x 区 124 号保持寄存器；当前 ReadFun 未读取（对应赋值语句已注释），保留供扩展点位使用
        /// </summary>
        public ushort ReadWrite124 { get; set; }
    }
}