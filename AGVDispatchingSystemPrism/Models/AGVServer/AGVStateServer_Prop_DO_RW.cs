using System.Net.Sockets;
using System.Web.Compilation;
using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using System.Text;

namespace AGVDispatchingSystemPrism.Models
{
    public partial class AGVStateServer
    {
        private TcpClient client;
        private string currentIp;
 
        public bool HighlevelDo1()
        {
            try
            {
                return ModbusPine.WriteSingleCoil(GlobalValues.GetSetting().Do1Point, true);
            }
            catch(System.Exception ex)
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
        /// agv滚筒运动
        /// </summary>
        public bool di126(ushort[] value)
        {
            try
            {
                return ModbusPine.WriteUshort(GlobalValues.GetSetting().di126, value);
              
            }
            catch (System.Exception)
            {
                return false;
            }
        }
 
 
  
        /// <summary>
        /// 可以进料
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public bool ReadyOnly120()
        {
            try
            {
                var bArr_WR = ModbusPine.master.ReadCoils(slaveID, GlobalValues.GetSetting().ReadyOnly120, 1);
                bool b = bArr_WR[0];
                return b;
            }
            catch (System.Exception)
            {
                return false;
            }
        }
     
        /// <summary>
        /// 进料完成
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public bool ReadyOnly122()
        {
            try
            {
                var bArr_WR = ModbusPine.master.ReadCoils(slaveID, GlobalValues.GetSetting().ReadyOnly122, 1);
                bool b = bArr_WR[0];
                return b;
            }
            catch (System.Exception)
            {
                return false;
            }
        }
     
    
  
    


        /// <summary>
        /// 举升高度-只针对华美 
        /// </summary>
        public float ForkHeight_Set
        {
            //set => ModbusPine.WriteFloat01(12, new float[] { value, });//叉齿高度下发点位

            set => ModbusPine.WriteUshort(52, new ushort[] { (ushort)value });//背负车高度下发点位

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
        /// 下发背负车高度
        /// </summary>
        public float LiftAGVHeight_Set
        {
            set => ModbusPine.WriteUshort(52, new ushort[] { (ushort)value });//背负车高度下发点位

        }
    }
}