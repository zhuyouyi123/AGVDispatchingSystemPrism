using System.Text;

namespace AGVDispatchingSystemPrism.Models
{
    /// <summary>
    /// 只读DI输入属性表，参考AGV属性表中的 只读状态量1X。
    /// 数据来源是 Modbus 离散输入区（1x）：ReadFun 里 ReadInputs(slaveID, 0, 100) 一次读回 100 个 bool，
    /// 再由本文件的 Decode_ReadOnlyState 按 DIAdd 中的下标表逐位映射到这里的属性。
    /// 每个属性都是“车体→调度系统”的单向反馈信号，调度只读不写；要下发命令请用 _Prop_DO_RW.cs。
    /// </summary>
    public partial class AGVStateServer
    {
        /// <summary>车体是否处于减速状态（避障触发降速）</summary>
        public bool BSpeedDown { get; set; }
        /// <summary>车体是否被阻挡（前方有障碍物或安全区域被占用）</summary>
        public bool BBlock { get; set; }
        /// <summary>是否正在充电（充电桩对接中或充电中）</summary>
        public bool BCharging { get; set; }
        /// <summary>急停按钮是否被按下（拍下急停时车体停止运动）</summary>
        public bool BEmergencyStop { get; set; }
        /// <summary>是否处于抱闸（刹车）状态</summary>
        public bool BBreak { get; set; }
        /// <summary>货叉是否到位（叉齿升降到位信号）</summary>
        public bool BForkInplace { get; set; }
        /// <summary>叉车控制模式（手动/自动等控制模式反馈）</summary>
        public bool ControlMode { get; set; }
        /// <summary>车体是否存在 Fatal 级故障</summary>
        public bool BFatalError { get; set; }
        /// <summary>车体是否存在 Error 级故障</summary>
        public bool Berror { get; set; }
        /// <summary>车体是否存在 Warning 级警告</summary>
        public bool Bwarning { get; set; }
        /// <summary>顶升机构是否已启动（顶升动作使能）</summary>
        public bool BStartJacking { get; set; }
        /// <summary>顶升机构是否触发急停</summary>
        public bool BJackingEmergency { get; set; }
        /// <summary>顶升机构是否有料（物料检测传感器）</summary>
        public bool BJackingDetectSensor { get; set; }
        /// <summary>辊道（皮带）是否启动</summary>
        public bool BRollStart { get; set; }
        /// <summary>辊道（皮带）是否触发急停</summary>
        public bool BRollEmergency { get; set; }
        /// <summary>辊道（皮带）上是否有料（物料检测传感器）</summary>
        public bool BRollDetectSensor { get; set; }
        /// <summary>通用只读 DI 点位 0（离散输入数组下标 19），具体物理信号随车型配置</summary>
        public bool BReadOnly_DI_0 { get; set; }
        /// <summary>通用只读 DI 点位 1（下标 20），具体物理信号随车型配置</summary>
        public bool BReadOnly_DI_1 { get; set; }
        /// <summary>通用只读 DI 点位 2（下标 21），具体物理信号随车型配置</summary>
        public bool BReadOnly_DI_2 { get; set; }
        /// <summary>通用只读 DI 点位 3（下标 22），具体物理信号随车型配置</summary>
        public bool BReadOnly_DI_3 { get; set; }
        /// <summary>通用只读 DI 点位 4（下标 23），具体物理信号随车型配置</summary>
        public bool BReadOnly_DI_4 { get; set; }
        /// <summary>
        /// 背负物料检测5
        /// </summary>
        public bool BReadOnly_DI_5 { get; set; }
        /// <summary>
        /// 背负物料检测6
        /// </summary>
        public bool BReadOnly_DI_6 { get; set; }
        /// <summary>通用只读 DI 点位 7（下标 26），具体物理信号随车型配置</summary>
        public bool BReadOnly_DI_7 { get; set; }
        /// <summary>通用只读 DI 点位 8（下标 27），具体物理信号随车型配置</summary>
        public bool BReadOnly_DI_8 { get; set; }
        /// <summary>通用只读 DI 点位 9（下标 28），具体物理信号随车型配置</summary>
        public bool BReadOnly_DI_9 { get; set; }
        /// <summary>通用只读 DI 点位 10（下标 29），具体物理信号随车型配置</summary>
        public bool BReadOnly_DI_10 { get; set; }
        /// <summary>通用只读 DI 点位 11（下标 30），具体物理信号随车型配置</summary>
        public bool BReadOnly_DI_11 { get; set; }
        /// <summary>通用只读 DI 点位 12（下标 31），具体物理信号随车型配置</summary>
        public bool BReadOnly_DI_12 { get; set; }
        /// <summary>通用只读 DI 点位 13（下标 32），具体物理信号随车型配置</summary>
        public bool BReadOnly_DI_13 { get; set; }
        /// <summary>通用只读 DI 点位 14（下标 33），具体物理信号随车型配置</summary>
        public bool BReadOnly_DI_14 { get; set; }
        /// <summary>通用只读 DI 点位 15（下标 34），具体物理信号随车型配置</summary>
        public bool BReadOnly_DI_15 { get; set; }
        /// <summary>DO 输出点位 0 的回读状态（下标 35），用于确认调度下发的输出是否真正生效</summary>
        public bool BReadOnly_DO_0 { get; set; }
        /// <summary>DO 输出点位 1 的回读状态（下标 60）</summary>
        public bool BReadOnly_DO_1 { get; set; }
        /// <summary>DO 输出点位 2 的回读状态（下标 61）</summary>
        public bool BReadOnly_DO_2 { get; set; }
        /// <summary>DO 输出点位 3 的回读状态（下标 62）</summary>
        public bool BReadOnly_DO_3 { get; set; }
        /// <summary>DO 输出点位 4 的回读状态（下标 63）</summary>
        public bool BReadOnly_DO_4 { get; set; }
        /// <summary>DO 输出点位 5 的回读状态（下标 64）</summary>
        public bool BReadOnly_DO_5 { get; set; }
        /// <summary>DO 输出点位 6 的回读状态（下标 65）</summary>
        public bool BReadOnly_DO_6 { get; set; }
        /// <summary>DO 输出点位 7 的回读状态（下标 66）</summary>
        public bool BReadOnly_DO_7 { get; set; }
        /// <summary>DO 输出点位 8 的回读状态（下标 67）</summary>
        public bool BReadOnly_DO_8 { get; set; }
        /// <summary>DO 输出点位 9 的回读状态（下标 68）</summary>
        public bool BReadOnly_DO_9 { get; set; }
        /// <summary>DO 输出点位 10 的回读状态（下标 69）</summary>
        public bool BReadOnly_DO_10 { get; set; }
        /// <summary>DO 输出点位 11 的回读状态（下标 70）</summary>
        public bool BReadOnly_DO_11 { get; set; }
        /// <summary>DO 输出点位 12 的回读状态（下标 71）</summary>
        public bool BReadOnly_DO_12 { get; set; }
        /// <summary>DO 输出点位 13 的回读状态（下标 72）</summary>
        public bool BReadOnly_DO_13 { get; set; }
        /// <summary>DO 输出点位 14 的回读状态（下标 73）</summary>
        public bool BReadOnly_DO_14 { get; set; }
        /// <summary>DO 输出点位 15 的回读状态（下标 74）</summary>
        public bool BReadOnly_DO_15 { get; set; }

        /// <summary>
        /// 20251019-正力物料检测di18
        /// </summary>
        public bool BReadOnly_DI_18 { get; set; }
        /// <summary>
        /// 20251019-正力物料检测di19
        /// </summary>
        public bool BReadOnly_DI_19 { get; set; }
        /// <summary>
        /// 把离散输入区（1x，从 0 号地址读到的 bool 数组）逐位映射到 DI/DO 只读属性。
        /// 只做赋值不做换算（数字量本身只有 0/1）；数组为空或长度不足 DIAdd.BReadOnly_DO_15 时返回 false，视为数据无效。
        /// 注意映射用的是 DIAdd 里的硬编码下标，而不是 0,1,2… 连续下标。
        /// </summary>
        /// <param name="barr">ReadInputs 读出的原始 bool 数组</param>
        /// <returns>映射成功返回 true，数据无效返回 false</returns>
        private bool Decode_ReadOnlyState(bool[] barr)
        {
            // 长度校验：至少能取到最后一个点位 BReadOnly_DO_15 的下标（74）才算数据完整
            if (barr == null || barr.Length < DIAdd.BReadOnly_DO_15) { return false; }
            BSpeedDown = barr[DIAdd.BSpeedDown];
            BBlock = barr[DIAdd.BBlock];
            BCharging = barr[DIAdd.BCharging];
            BEmergencyStop = barr[DIAdd.BEmergencyStop];
            BBreak = barr[DIAdd.BBreak];
            BForkInplace = barr[DIAdd.BForkInplace];
            ControlMode = barr[DIAdd.ControlMode];
            BFatalError = barr[DIAdd.BFatalError];
            Berror = barr[DIAdd.Berror];
            Bwarning = barr[DIAdd.Bwarning];
            BStartJacking = barr[DIAdd.BStartJacking];
            BJackingEmergency = barr[DIAdd.BJackingEmergency];
            BJackingDetectSensor = barr[DIAdd.BJackingDetectSensor];
            BRollStart = barr[DIAdd.BRollStart];
            BRollEmergency = barr[DIAdd.BRollEmergency];
            BRollDetectSensor = barr[DIAdd.BRollDetectSensor];
            BReadOnly_DI_0 = barr[DIAdd.BReadOnly_DI_0];
            BReadOnly_DI_1 = barr[DIAdd.BReadOnly_DI_1];
            BReadOnly_DI_2 = barr[DIAdd.BReadOnly_DI_2];
            BReadOnly_DI_3 = barr[DIAdd.BReadOnly_DI_3];
            BReadOnly_DI_4 = barr[DIAdd.BReadOnly_DI_4];
            BReadOnly_DI_5 = barr[DIAdd.BReadOnly_DI_5];
            BReadOnly_DI_6 = barr[DIAdd.BReadOnly_DI_6];
            BReadOnly_DI_7 = barr[DIAdd.BReadOnly_DI_7];
            BReadOnly_DI_8 = barr[DIAdd.BReadOnly_DI_8];
            BReadOnly_DI_9 = barr[DIAdd.BReadOnly_DI_9];
            BReadOnly_DI_10 = barr[DIAdd.BReadOnly_DI_10];
            BReadOnly_DI_11 = barr[DIAdd.BReadOnly_DI_11];
            BReadOnly_DI_12 = barr[DIAdd.BReadOnly_DI_12];
            BReadOnly_DI_13 = barr[DIAdd.BReadOnly_DI_13];
            BReadOnly_DI_14 = barr[DIAdd.BReadOnly_DI_14];
            BReadOnly_DI_15 = barr[DIAdd.BReadOnly_DI_15];
            BReadOnly_DO_0 = barr[DIAdd.BReadOnly_DO_0];
            BReadOnly_DO_1 = barr[DIAdd.BReadOnly_DO_1];
            BReadOnly_DO_2 = barr[DIAdd.BReadOnly_DO_2];
            BReadOnly_DO_3 = barr[DIAdd.BReadOnly_DO_3];
            BReadOnly_DO_4 = barr[DIAdd.BReadOnly_DO_4];
            BReadOnly_DO_5 = barr[DIAdd.BReadOnly_DO_5];
            BReadOnly_DO_6 = barr[DIAdd.BReadOnly_DO_6];
            BReadOnly_DO_7 = barr[DIAdd.BReadOnly_DO_7];
            BReadOnly_DO_8 = barr[DIAdd.BReadOnly_DO_8];
            BReadOnly_DO_9 = barr[DIAdd.BReadOnly_DO_9];
            BReadOnly_DO_10 = barr[DIAdd.BReadOnly_DO_10];
            BReadOnly_DO_11 = barr[DIAdd.BReadOnly_DO_11];
            BReadOnly_DO_12 = barr[DIAdd.BReadOnly_DO_12];
            BReadOnly_DO_13 = barr[DIAdd.BReadOnly_DO_13];
            BReadOnly_DO_14 = barr[DIAdd.BReadOnly_DO_14];
            BReadOnly_DO_15 = barr[DIAdd.BReadOnly_DO_15];
            return true;
        }

        /// <summary>
        /// 把当前 DI/DO 只读信号拼成带中文标签的多行文本，供界面状态面板与日志展示。
        /// 顺序固定为：16 个具名信号 → DI0~15 → DO0~15，与属性声明顺序一致，便于肉眼比对。
        /// </summary>
        /// <returns>按“信号名: 值”逐行排列的中文状态文本</returns>
        public string ToString_ReadOnlyState_WithCN()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"是否减速: { BSpeedDown}");
            sb.AppendLine($"是否被阻挡: { BBlock}");
            sb.AppendLine($"是否在充电: { BCharging}");
            sb.AppendLine($"是否急停: { BEmergencyStop}");
            sb.AppendLine($"是否抱闸: { BBreak} ");
            sb.AppendLine($"货叉是否到位: { BForkInplace}");
            sb.AppendLine($"叉车的控制模式: { ControlMode}");
            sb.AppendLine($"是否有 Fatal : { BFatalError}");
            sb.AppendLine($"是否有 Error : { Berror}");
            sb.AppendLine($"是否有 Warning : { Bwarning}");
            sb.AppendLine($"顶升机构是否启用: { BStartJacking}");
            sb.AppendLine($"顶升机构是否急停: { BJackingEmergency}");
            sb.AppendLine($"顶升机构是否有料: { BJackingDetectSensor}");
            sb.AppendLine($"辊筒(皮带)是否启用: {BRollStart}");
            sb.AppendLine($"辊筒(皮带)是否急停: {BRollEmergency}");
            sb.AppendLine($"辊筒(皮带)是否有料: {BRollDetectSensor}");
            sb.AppendLine($"DI 0 : { BReadOnly_DI_0}");
            sb.AppendLine($"DI 1 : { BReadOnly_DI_1}");
            sb.AppendLine($"DI 2 : { BReadOnly_DI_2}");
            sb.AppendLine($"DI 3 : { BReadOnly_DI_3}");
            sb.AppendLine($"DI 4 : { BReadOnly_DI_4}");
            sb.AppendLine($"DI 5 : { BReadOnly_DI_5}");
            sb.AppendLine($"DI 6 : { BReadOnly_DI_6}");
            sb.AppendLine($"DI 7 : { BReadOnly_DI_7}");
            sb.AppendLine($"DI 8 : { BReadOnly_DI_8}");
            sb.AppendLine($"DI 9 : { BReadOnly_DI_9}");
            sb.AppendLine($"DI 10 : { BReadOnly_DI_10}");
            sb.AppendLine($"DI 11 : { BReadOnly_DI_11}");
            sb.AppendLine($"DI 12 : { BReadOnly_DI_12}");
            sb.AppendLine($"DI 13 : { BReadOnly_DI_13}");
            sb.AppendLine($"DI 14 : { BReadOnly_DI_14}");
            sb.AppendLine($"DI 15 : { BReadOnly_DI_15}");
            sb.AppendLine($"DO 0 : { BReadOnly_DO_0}");
            sb.AppendLine($"DO 1 : { BReadOnly_DO_1}");
            sb.AppendLine($"DO 2 : { BReadOnly_DO_2}");
            sb.AppendLine($"DO 3 : { BReadOnly_DO_3}");
            sb.AppendLine($"DO 4 : { BReadOnly_DO_4}");
            sb.AppendLine($"DO 5 : { BReadOnly_DO_5}");
            sb.AppendLine($"DO 6 : { BReadOnly_DO_6}");
            sb.AppendLine($"DO 7 : { BReadOnly_DO_7}");
            sb.AppendLine($"DO 8 : { BReadOnly_DO_8}");
            sb.AppendLine($"DO 9 : { BReadOnly_DO_9}");
            sb.AppendLine($"DO 10 : { BReadOnly_DO_10}");
            sb.AppendLine($"DO 11 : { BReadOnly_DO_11}");
            sb.AppendLine($"DO 12 : { BReadOnly_DO_12}");
            sb.AppendLine($"DO 13 : { BReadOnly_DO_13}");
            sb.AppendLine($"DO 14 : { BReadOnly_DO_14}");
            sb.AppendLine($"DO 15 : { BReadOnly_DO_15}");
            return sb.ToString();

        }
        /// <summary>
        /// 把当前 DI/DO 只读信号按声明顺序逐行输出纯布尔值（无标签），
        /// 一般用于需要紧凑格式的日志或与外部系统做行对齐的场合。
        /// </summary>
        /// <returns>每行一个 true/false 的文本</returns>
        public string ToString_ReadOnlyState()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"{BSpeedDown}");
            sb.AppendLine($"{BBlock}");
            sb.AppendLine($"{BCharging}");
            sb.AppendLine($"{BEmergencyStop}");
            sb.AppendLine($"{BBreak}");
            sb.AppendLine($"{BForkInplace}");
            sb.AppendLine($"{ControlMode}");
            sb.AppendLine($"{BFatalError}");
            sb.AppendLine($"{Berror}");
            sb.AppendLine($"{Bwarning}");
            sb.AppendLine($"{BStartJacking}");
            sb.AppendLine($"{BJackingEmergency}");
            sb.AppendLine($"{BJackingDetectSensor}");
            sb.AppendLine($"{BRollStart}");
            sb.AppendLine($"{BRollEmergency}");
            sb.AppendLine($"{BRollDetectSensor}");
            sb.AppendLine($"{BReadOnly_DI_0}");
            sb.AppendLine($"{BReadOnly_DI_1}");
            sb.AppendLine($"{BReadOnly_DI_2}");
            sb.AppendLine($"{BReadOnly_DI_3}");
            sb.AppendLine($"{BReadOnly_DI_4}");
            sb.AppendLine($"{BReadOnly_DI_5}");
            sb.AppendLine($"{BReadOnly_DI_6}");
            sb.AppendLine($"{BReadOnly_DI_7}");
            sb.AppendLine($"{BReadOnly_DI_8}");
            sb.AppendLine($"{BReadOnly_DI_9}");
            sb.AppendLine($"{BReadOnly_DI_10}");
            sb.AppendLine($"{BReadOnly_DI_11}");
            sb.AppendLine($"{BReadOnly_DI_12}");
            sb.AppendLine($"{BReadOnly_DI_13}");
            sb.AppendLine($"{BReadOnly_DI_14}");
            sb.AppendLine($"{BReadOnly_DI_15}");
            sb.AppendLine($"{BReadOnly_DO_0}");
            sb.AppendLine($"{BReadOnly_DO_1}");
            sb.AppendLine($"{BReadOnly_DO_2}");
            sb.AppendLine($"{BReadOnly_DO_3}");
            sb.AppendLine($"{BReadOnly_DO_4}");
            sb.AppendLine($"{BReadOnly_DO_5}");
            sb.AppendLine($"{BReadOnly_DO_6}");
            sb.AppendLine($"{BReadOnly_DO_7}");
            sb.AppendLine($"{BReadOnly_DO_8}");
            sb.AppendLine($"{BReadOnly_DO_9}");
            sb.AppendLine($"{BReadOnly_DO_10}");
            sb.AppendLine($"{BReadOnly_DO_11}");
            sb.AppendLine($"{BReadOnly_DO_12}");
            sb.AppendLine($"{BReadOnly_DO_13}");
            sb.AppendLine($"{BReadOnly_DO_14}");
            sb.AppendLine($"{BReadOnly_DO_15}");

            return sb.ToString();
        }
        /// <summary>
        /// 离散输入区（1x）的地址表：常量值就是该信号在 ReadInputs 读回的 bool 数组中的下标。
        /// 前 16 个（0~15）是车体固定语义的具名信号，其后是通用 DI 点位（19~34）、
        /// DO 回读点位（0 号在 35，1~15 号在 60~74）。16~18、36~59 为车体协议保留/未使用区间，故意跳号。
        /// </summary>
        public class DIAdd
        {
            /// <summary>减速（下标 0）</summary>
            public static readonly int BSpeedDown = 0;
            /// <summary>被阻挡（下标 1）</summary>
            public static readonly int BBlock = 1;
            /// <summary>充电中（下标 2）</summary>
            public static readonly int BCharging = 2;
            /// <summary>急停按下（下标 3）</summary>
            public static readonly int BEmergencyStop = 3;
            /// <summary>抱闸（下标 4）</summary>
            public static readonly int BBreak = 4;
            /// <summary>货叉到位（下标 5）</summary>
            public static readonly int BForkInplace = 5;
            /// <summary>控制模式（下标 6）</summary>
            public static readonly int ControlMode = 6;
            /// <summary>Fatal 故障（下标 7）</summary>
            public static readonly int BFatalError = 7;
            /// <summary>Error 故障（下标 8）</summary>
            public static readonly int Berror = 8;
            /// <summary>Warning 警告（下标 9）</summary>
            public static readonly int Bwarning = 9;
            /// <summary>顶升机构启动（下标 10）</summary>
            public static readonly int BStartJacking = 10;
            /// <summary>顶升机构急停（下标 11）</summary>
            public static readonly int BJackingEmergency = 11;
            /// <summary>顶升机构有料检测（下标 12）</summary>
            public static readonly int BJackingDetectSensor = 12;
            /// <summary>辊道启动（下标 13）</summary>
            public static readonly int BRollStart = 13;
            /// <summary>辊道急停（下标 14）</summary>
            public static readonly int BRollEmergency = 14;
            /// <summary>辊道有料检测（下标 15）</summary>
            public static readonly int BRollDetectSensor = 15;
            /// <summary>通用 DI0（下标 19，注意跳过了 16~18）</summary>
            public static readonly int BReadOnly_DI_0 = 19;
            /// <summary>通用 DI1（下标 20）</summary>
            public static readonly int BReadOnly_DI_1 = 20;
            /// <summary>通用 DI2（下标 21）</summary>
            public static readonly int BReadOnly_DI_2 = 21;
            /// <summary>通用 DI3（下标 22）</summary>
            public static readonly int BReadOnly_DI_3 = 22;
            /// <summary>通用 DI4（下标 23）</summary>
            public static readonly int BReadOnly_DI_4 = 23;
            /// <summary>通用 DI5（下标 24，背负物料检测）</summary>
            public static readonly int BReadOnly_DI_5 = 24;
            /// <summary>通用 DI6（下标 25，背负物料检测）</summary>
            public static readonly int BReadOnly_DI_6 = 25;
            /// <summary>通用 DI7（下标 26）</summary>
            public static readonly int BReadOnly_DI_7 = 26;
            /// <summary>通用 DI8（下标 27）</summary>
            public static readonly int BReadOnly_DI_8 = 27;
            /// <summary>通用 DI9（下标 28）</summary>
            public static readonly int BReadOnly_DI_9 = 28;
            /// <summary>通用 DI10（下标 29）</summary>
            public static readonly int BReadOnly_DI_10 = 29;
            /// <summary>通用 DI11（下标 30）</summary>
            public static readonly int BReadOnly_DI_11 = 30;
            /// <summary>通用 DI12（下标 31）</summary>
            public static readonly int BReadOnly_DI_12 = 31;
            /// <summary>通用 DI13（下标 32）</summary>
            public static readonly int BReadOnly_DI_13 = 32;
            /// <summary>通用 DI14（下标 33）</summary>
            public static readonly int BReadOnly_DI_14 = 33;
            /// <summary>通用 DI15（下标 34）</summary>
            public static readonly int BReadOnly_DI_15 = 34;
            /// <summary>DO0 回读（下标 35）</summary>
            public static readonly int BReadOnly_DO_0 = 35;
            /// <summary>DO1 回读（下标 60，此后 DO 点位统一在 60~74 段）</summary>
            public static readonly int BReadOnly_DO_1 = 60;
            /// <summary>DO2 回读（下标 61）</summary>
            public static readonly int BReadOnly_DO_2 = 61;
            /// <summary>DO3 回读（下标 62）</summary>
            public static readonly int BReadOnly_DO_3 = 62;
            /// <summary>DO4 回读（下标 63）</summary>
            public static readonly int BReadOnly_DO_4 = 63;
            /// <summary>DO5 回读（下标 64）</summary>
            public static readonly int BReadOnly_DO_5 = 64;
            /// <summary>DO6 回读（下标 65）</summary>
            public static readonly int BReadOnly_DO_6 = 65;
            /// <summary>DO7 回读（下标 66）</summary>
            public static readonly int BReadOnly_DO_7 = 66;
            /// <summary>DO8 回读（下标 67）</summary>
            public static readonly int BReadOnly_DO_8 = 67;
            /// <summary>DO9 回读（下标 68）</summary>
            public static readonly int BReadOnly_DO_9 = 68;
            /// <summary>DO10 回读（下标 69）</summary>
            public static readonly int BReadOnly_DO_10 = 69;
            /// <summary>DO11 回读（下标 70）</summary>
            public static readonly int BReadOnly_DO_11 = 70;
            /// <summary>DO12 回读（下标 71）</summary>
            public static readonly int BReadOnly_DO_12 = 71;
            /// <summary>DO13 回读（下标 72）</summary>
            public static readonly int BReadOnly_DO_13 = 72;
            /// <summary>DO14 回读（下标 73）</summary>
            public static readonly int BReadOnly_DO_14 = 73;
            /// <summary>DO15 回读（下标 74，也是长度校验所用的最大下标）</summary>
            public static readonly int BReadOnly_DO_15 = 74;
           
        }
    }


}