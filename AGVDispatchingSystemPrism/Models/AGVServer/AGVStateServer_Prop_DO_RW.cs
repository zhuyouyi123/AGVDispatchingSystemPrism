using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;

namespace AGVDispatchingSystemPrism.Models
{
    public partial class AGVStateServer
    {
        /// <summary>
        /// 设置Do1 高电平为true 地牛货叉顶起
        /// </summary>
        public bool HighlevelDo1()
        {
            try
            {
                return ModbusPine.WriteSingleCoil(GlobalValues.GetSetting().Do1Point, true);
            }
            catch (System.Exception ex)
            {
                return false;
            }
        }
        /// <summary>
        /// 设置Do2 高电平为true 地牛货叉下降
        /// </summary>
        public bool HighlevelDo2()
        {
            try
            {
                return ModbusPine.WriteSingleCoil(GlobalValues.GetSetting().Do2Point, true);
            }
            catch (System.Exception ex)
            {
                return false;
            }
        }
        /// <summary>
        /// 确认定位正确
        /// </summary>
        public bool AGVConfirm()
        {
            try
            {
                return ModbusPine.WriteSingleCoil(2, true);
            }
            catch (System.Exception ex)
            {
                return false;
            }
        }
        /// <summary>
        /// 暂停导航
        /// </summary>
        public void AGVStop()
        {
            try
            {
                ModbusPine.WriteSingleCoil(3, true);
            }
            catch (System.Exception ex)
            {

            }
        }
        /// <summary>
        /// 继续导航
        /// </summary>
        public void Continue()
        {
            try
            {
                ModbusPine.WriteSingleCoil(4, true);
            }
            catch (System.Exception ex)
            {

            }
        }
        /// <summary>
        /// 取消导航
        /// </summary>
        public bool Cancel()
        {
            try
            {
                return ModbusPine.WriteSingleCoil(5, true);
            }
            catch (System.Exception ex)
            {
                return false;
            }
        }

        /// <summary>
        /// 举升高度
        /// </summary>
        public float ForkHeight_Set
        {
            set => ModbusPine.WriteFloat01(12, new float[] { value, });
        }

        public float ForkJHeight_Set
        {
            set => ModbusPine.WriteUshort(52, new ushort[] { (ushort)value });
        }
        /// <summary>
        /// 牵引放料
        /// </summary>
        public AGVTriggerEnum Drag_Uinstall
        {
            set => ModbusPine.WriteUshort(54, new ushort[] { (ushort)value });
        }
        /// <summary>
        /// 牵引取料
        /// </summary>
        public AGVTriggerEnum Drag_Install
        {
            set => ModbusPine.WriteUshort(53, new ushort[] { (ushort)value });
        }
        /// <summary>
        /// 举升取料
        /// </summary>
        public AGVTriggerEnum Jacking_RiseCmd
        {
            set => ModbusPine.WriteUshort(49, new ushort[] { (ushort)value });
        }
        /// <summary>
        /// 举升放料
        /// </summary>
        public AGVTriggerEnum Jacking_DownCmd
        {
            set => ModbusPine.WriteUshort(50, new ushort[] { (ushort)value });
        }
        /// <summary>
        /// 关闭Do7
        /// </summary>
        public bool CloseDo7()
        {
            try
            {
                return ModbusPine.WriteSingleCoil(26, true);
            }
            catch (System.Exception ex)
            {
                return false;
            }
        }
        /// <summary>
        /// 打开Do7
        /// </summary>
        public bool OpenDo7()
        {
            try
            {
                return ModbusPine.WriteSingleCoil(66, true);
            }
            catch (System.Exception ex)
            {
                return false;
            }
        }
        /// <summary>
        /// 关闭Do8
        /// </summary>
        public bool CloseDo8()
        {
            try
            {
                return ModbusPine.WriteSingleCoil(27, true);
            }
            catch (System.Exception ex)
            {
                return false;
            }
        }
        /// <summary>
        /// 打开Do8
        /// </summary>
        public bool OpenDo8()
        {
            try
            {
                return ModbusPine.WriteSingleCoil(67, true);
            }
            catch (System.Exception ex)
            {
                return false;
            }
        }
    }
}