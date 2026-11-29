namespace AGVDispatchingSystemPrism.Models
{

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

        public ushort ReadWrite111 { get; set; }

        public ushort ReadWrite112 { get; set; }

        public ushort ReadWrite113 { get; set; }
        /// <summary>
        /// 进出料状态【0无状态/1出料或进料中/2进料或出料完成】
        /// </summary>
        public ushort ReadWrite114 { get; set; }
        /// <summary>
        /// 各传感器状态，bit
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
        public ushort ReadWrite115_bit7 { get; set; }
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
        public ushort ReadWrite115_bit12 { get; set; }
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



        public ushort ReadWrite116 { get; set; }
        /// <summary>
        /// 左辊道要进数量
        /// </summary>
        public ushort ReadWrite119 { get; set; }
        /// <summary>
        /// 右辊道要进数量
        /// </summary>
        public ushort ReadWrite120 { get; set; }

        public ushort ReadWrite121 { get; set; }
        /// <summary>
        /// 充电推杆动作 【1伸 2缩】
        /// </summary>
        public ushort ReadWrite122 { get; set; }
        /// <summary>
        /// 开关门及货物进出  0【1.开左门 2开右门 3开中间们  4关左门  5关右门 6关中间门 7关所有门且升阻挡】
        /// </summary>
        public ushort ReadWrite123 { get; set; }

        public ushort ReadWrite124 { get; set; }
    }
}