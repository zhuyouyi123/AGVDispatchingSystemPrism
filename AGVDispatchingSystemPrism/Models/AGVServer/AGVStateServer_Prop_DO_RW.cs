using System.Net.Sockets;
using System.Web.Compilation;
using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using System.Text;

namespace AGVDispatchingSystemPrism.Models
{
    /// <summary>
    /// DO（数字量输出）读写与命令下发（分部类），所有方法都是把调度系统的意图写给车体：
    /// 线圈（0x）写单个点位用于开关量命令（启动、门、推杆、取放料触发等），
    /// 保持寄存器（4x）写数值用于高度、动作编号等模拟量参数。
    /// 与 AGVStateServer.cs 的关系：读方向的对答由 ReadFun 负责，本文件只负责“写”，
    /// 写完不等待车体应答，靠下一轮读取的只读回馈确认是否生效。
    /// 所有方法内部都吞掉异常并返回 false，避免通讯失败把业务线程打挂。
    /// </summary>
    public partial class AGVStateServer
    {
        /// <summary>预留的 TCP 客户端字段（当前逻辑未使用，实际通讯走 ModbusPine）</summary>
        private TcpClient client;
        /// <summary>预留的当前 IP 记录字段（当前逻辑未使用）</summary>
        private string currentIp;
 
        /// <summary>
        /// 写 DO1 线圈为高电平（点位号取自配置项 Do1Point，默认 60）。
        /// </summary>
        /// <returns>写成功返回 true；发生异常返回 false</returns>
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
        /// <returns>写成功返回 true；发生异常返回 false</returns>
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
        /// <returns>写成功返回 true；发生异常返回 false</returns>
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
        /// 向 3 号线圈写 true 通知车体暂停当前导航，异常被吞掉（暂停失败不阻塞业务）。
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
        /// 向 4 号线圈写 true 恢复被暂停的导航，异常被吞掉。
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
        /// 向 5 号线圈写 true 让车体放弃当前导航任务。
        /// </summary>
        /// <returns>写成功返回 true；发生异常返回 false</returns>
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
        /// 往配置项 di126（默认 126 号）起始的保持寄存器批量写入指令值，用于驱动车体辊道/皮带动作。
        /// </summary>
        /// <param name="value">要写入的寄存器值数组，第 1 个写到 di126 起始地址，后续依次顺延</param>
        /// <returns>写成功返回 true；发生异常返回 false</returns>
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
        /// 单点读配置项 ReadyOnly120（默认 120 号）线圈，返回车体“辊道可进料”信号。
        /// 与 ReadFun 的批量读取互不依赖，用于需要即时确认的场合。
        /// </summary>
        /// <returns>该线圈为 true 返回 true；读失败或异常返回 false</returns>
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
        /// 单点读配置项 ReadyOnly122（默认 122 号）线圈，返回车体“辊道进料完成”信号。
        /// </summary>
        /// <returns>该线圈为 true 返回 true；读失败或异常返回 false</returns>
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
        /// 只写不读的属性：赋值即把高度（取整为 ushort）写到 52 号保持寄存器（背负车高度下发点位）。
        /// 注意注释掉的 WriteFloat01(12, ...) 是旧的叉齿高度点位方案，已改用 52 号整数点位。
        /// </summary>
        public float ForkHeight_Set
        {
            //set => ModbusPine.WriteFloat01(12, new float[] { value, });//叉齿高度下发点位

            set => ModbusPine.WriteUshort(52, new ushort[] { (ushort)value });//背负车高度下发点位

        }
        /// <summary>
        /// 牵引放料
        /// 只写属性：把动作枚举值（0 无动作 / 1 执行）写到 54 号保持寄存器，触发车体放料动作。
        /// </summary>
        public AGVTriggerEnum Drag_Uinstall
        {
            set => ModbusPine.WriteUshort(54, new ushort[] { (ushort)value });
        }
        /// <summary>
        /// 牵引取料
        /// 只写属性：把动作枚举值（0 无动作 / 1 执行）写到 53 号保持寄存器，触发车体取料动作。
        /// </summary>
        public AGVTriggerEnum Drag_Install
        {
            set => ModbusPine.WriteUshort(53, new ushort[] { (ushort)value });
        }

        /// <summary>
        /// 下发背负车高度
        /// 只写属性：把高度（取整为 ushort）写到 52 号保持寄存器，与 ForkHeight_Set 共用同一物理点位。
        /// </summary>
        public float LiftAGVHeight_Set
        {
            set => ModbusPine.WriteUshort(52, new ushort[] { (ushort)value });//背负车高度下发点位

        }
    }
}