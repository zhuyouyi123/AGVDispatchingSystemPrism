using System.Text;

namespace AGVDispatchingSystemPrism.Models
{
    /// <summary>
    /// 只读DI输入属性表，参考AGV属性表中的 只读状态量1X
    /// </summary>
    public partial class AGVStateServer
    {
        public bool BSpeedDown { get; set; }
        public bool BBlock { get; set; }
        public bool BCharging { get; set; }
        public bool BEmergencyStop { get; set; }
        public bool BBreak { get; set; }
        public bool BForkInplace { get; set; }
        public bool ControlMode { get; set; }
        public bool BFatalError { get; set; }
        public bool Berror { get; set; }
        public bool Bwarning { get; set; }
        public bool BStartJacking { get; set; }
        public bool BJackingEmergency { get; set; }
        public bool BJackingDetectSensor { get; set; }
        public bool BRollStart { get; set; }
        public bool BRollEmergency { get; set; }
        public bool BRollDetectSensor { get; set; }
        public bool BReadOnly_DI_0 { get; set; }
        public bool BReadOnly_DI_1 { get; set; }
        public bool BReadOnly_DI_2 { get; set; }
        public bool BReadOnly_DI_3 { get; set; }
        public bool BReadOnly_DI_4 { get; set; }
        /// <summary>
        /// 背负物料检测5
        /// </summary>
        public bool BReadOnly_DI_5 { get; set; }
        /// <summary>
        /// 背负物料检测6
        /// </summary>
        public bool BReadOnly_DI_6 { get; set; }
        public bool BReadOnly_DI_7 { get; set; }
        public bool BReadOnly_DI_8 { get; set; }
        public bool BReadOnly_DI_9 { get; set; }
        public bool BReadOnly_DI_10 { get; set; }
        public bool BReadOnly_DI_11 { get; set; }
        public bool BReadOnly_DI_12 { get; set; }
        public bool BReadOnly_DI_13 { get; set; }
        public bool BReadOnly_DI_14 { get; set; }
        public bool BReadOnly_DI_15 { get; set; }
        public bool BReadOnly_DO_0 { get; set; }
        public bool BReadOnly_DO_1 { get; set; }
        public bool BReadOnly_DO_2 { get; set; }
        public bool BReadOnly_DO_3 { get; set; }
        public bool BReadOnly_DO_4 { get; set; }
        public bool BReadOnly_DO_5 { get; set; }
        public bool BReadOnly_DO_6 { get; set; }
        public bool BReadOnly_DO_7 { get; set; }
        public bool BReadOnly_DO_8 { get; set; }
        public bool BReadOnly_DO_9 { get; set; }
        public bool BReadOnly_DO_10 { get; set; }
        public bool BReadOnly_DO_11 { get; set; }
        public bool BReadOnly_DO_12 { get; set; }
        public bool BReadOnly_DO_13 { get; set; }
        public bool BReadOnly_DO_14 { get; set; }
        public bool BReadOnly_DO_15 { get; set; }

        /// <summary>
        /// 20251019-正力物料检测di18
        /// </summary>
        public bool BReadOnly_DI_18 { get; set; }
        /// <summary>
        /// 20251019-正力物料检测di19
        /// </summary>
        public bool BReadOnly_DI_19 { get; set; }
        private bool Decode_ReadOnlyState(bool[] barr)
        {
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
        public class DIAdd
        {
            public static readonly int BSpeedDown = 0;
            public static readonly int BBlock = 1;
            public static readonly int BCharging = 2;
            public static readonly int BEmergencyStop = 3;
            public static readonly int BBreak = 4;
            public static readonly int BForkInplace = 5;
            public static readonly int ControlMode = 6;
            public static readonly int BFatalError = 7;
            public static readonly int Berror = 8;
            public static readonly int Bwarning = 9;
            public static readonly int BStartJacking = 10;
            public static readonly int BJackingEmergency = 11;
            public static readonly int BJackingDetectSensor = 12;
            public static readonly int BRollStart = 13;
            public static readonly int BRollEmergency = 14;
            public static readonly int BRollDetectSensor = 15;
            public static readonly int BReadOnly_DI_0 = 19;
            public static readonly int BReadOnly_DI_1 = 20;
            public static readonly int BReadOnly_DI_2 = 21;
            public static readonly int BReadOnly_DI_3 = 22;
            public static readonly int BReadOnly_DI_4 = 23;
            public static readonly int BReadOnly_DI_5 = 24;
            public static readonly int BReadOnly_DI_6 = 25;
            public static readonly int BReadOnly_DI_7 = 26;
            public static readonly int BReadOnly_DI_8 = 27;
            public static readonly int BReadOnly_DI_9 = 28;
            public static readonly int BReadOnly_DI_10 = 29;
            public static readonly int BReadOnly_DI_11 = 30;
            public static readonly int BReadOnly_DI_12 = 31;
            public static readonly int BReadOnly_DI_13 = 32;
            public static readonly int BReadOnly_DI_14 = 33;
            public static readonly int BReadOnly_DI_15 = 34;
            public static readonly int BReadOnly_DO_0 = 35;
            public static readonly int BReadOnly_DO_1 = 60;
            public static readonly int BReadOnly_DO_2 = 61;
            public static readonly int BReadOnly_DO_3 = 62;
            public static readonly int BReadOnly_DO_4 = 63;
            public static readonly int BReadOnly_DO_5 = 64;
            public static readonly int BReadOnly_DO_6 = 65;
            public static readonly int BReadOnly_DO_7 = 66;
            public static readonly int BReadOnly_DO_8 = 67;
            public static readonly int BReadOnly_DO_9 = 68;
            public static readonly int BReadOnly_DO_10 = 69;
            public static readonly int BReadOnly_DO_11 = 70;
            public static readonly int BReadOnly_DO_12 = 71;
            public static readonly int BReadOnly_DO_13 = 72;
            public static readonly int BReadOnly_DO_14 = 73;
            public static readonly int BReadOnly_DO_15 = 74;
           
        }
    }


}