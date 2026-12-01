using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    public class AGVSuperClass
    {
        public AGVModel AGVModel { get; set; }

        /// <summary>
        /// 记录时间的起始时间
        /// </summary>
        public DateTime startime { get; set; }

        //public ModbusPine ModbusPine { get; set; }

        public bool AGVActionTimeOut
        {
            get
            {
                TimeSpan timeSpan = DateTime.Now - startime;
                int times = timeSpan.Minutes * 60 + timeSpan.Seconds;
                if (times >= GlobalValues.GetSetting().AgvTimeOut) return false;
                return true;
            }
        }

        private bool Stop()
        {
            DateTime dateTime = DateTime.Now;
            while (GlobalValues.isClosing)
            {
                TimeSpan timeSpan = DateTime.Now - dateTime;
                int times = timeSpan.Minutes * 60 + timeSpan.Seconds;
                if (times >= GlobalValues.GetSetting().AvoidTime) return true;
                Task.Delay(PineMath.MaxTime).Wait();
            }
            return true;
        }

        public AGVSuperClass(AGVModel aGVModel)
        {
            AGVModel = aGVModel;
        }
        /// <summary>
        /// AGV举升方法
        /// </summary>
        /// <param name="height"></param>
        /// <param name="isLift"></param>
        /// <returns></returns>
        public virtual bool ForkLift(float height, bool isLift) { return false; }
        /// <summary>
        /// 用于检测当前高度或者举升状态是否满足记录状态
        /// </summary>
        /// <param name="height"></param>
        /// <param name="isLift"></param>
        /// <returns></returns>
        public virtual bool IsForkLift(float height, bool isLift) { return false; }
        /// <summary>
        /// 偏移量
        /// </summary>
        /// <param name="Offset"></param>
        /// <returns></returns>
        public virtual bool Deviation(int Offset) { return false; }
        /// <summary>
        /// 调整宽度
        /// </summary>
        /// <param name="Offset"></param>
        /// <returns></returns>
        public virtual bool AdjustWidth(int Offset) { return false; }
        /// <summary>
        /// 满料轴取放料
        /// </summary>
        /// <param name="Offset"></param>
        /// <returns></returns>
        public virtual bool IsTake(int Offset) { return false; }
        /// <summary>
        /// 先验证高度再举升
        /// </summary>
        /// <param name="frontheight"></param>
        /// <param name="height"></param>
        /// <param name="isLift"></param>
        /// <returns></returns>
        public virtual bool IsHeightForkLift(float frontheight, float height, bool isLift) { return false; }
        /// <summary>
        /// 到位信号
        /// </summary>
        /// <returns></returns>
        public virtual bool IsArrived() { return AGVModel.AGVStateServer.AGVNavigatingState == AGVNavigateStateEnum.Arrived; }
        /// <summary>
        /// agv背板物料检测
        /// </summary>
        /// <param name="isExist"></param>
        /// <returns></returns>
        public virtual bool MaterialDetection(bool isExist) { return false; }
        /// <summary>
        /// 缓存架有货检测
        /// </summary>
        /// <param name="isExist"></param>
        /// <returns></returns>
        public virtual bool MaterialDetection02(bool isExist) { return false; }//20250901
        /// <summary>
        /// di4开[true]关[false]
        /// </summary>
        /// <param name="isOpen"></param>
        /// <returns></returns>
        public virtual bool DI4_OpenClose(bool isOpen) { return false; }//20260629



        
        /// 停顿
        /// </summary>
        public virtual bool Pause() { return Stop(); }

        /// <summary>
        /// 复位开关门
        /// </summary>
        /// <returns></returns>
        public virtual bool Reset() { return false; }
 
 
        /// <summary>
        /// 打开或关闭前雷达
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public virtual bool OpenOrCloseFront(bool value) { return false; }
        /// <summary>
        /// 打开或关闭后雷达
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public virtual bool OpenOrCloseBck(bool value) { return false; }
        /// <summary>
        /// 打开或关闭左右侧雷达1
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public virtual bool OpenOrCloseLeftRight01(bool value) { return false; }
        /// <summary>
        /// 打开或关闭左右侧雷达2
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public virtual bool OpenOrCloseLeftRight02(bool value) { return false; }
        /// <summary>
        /// 打开前雷达侧相机自动定位
        /// </summary>
        /// <returns></returns>
        public virtual bool OpenFrontCamera() { return false; }
        /// <summary>
        /// 打开后雷达侧相机自动定位
        /// </summary>
        /// <returns></returns>
        public virtual bool OpenBackCamera() { return false; }
        /// <summary>
        /// 物料检测信号1
        /// </summary>
        /// <param name="isExist"></param>
        /// <returns></returns>
        public virtual bool MaterialDetection1(bool isExist) { return false; }
        /// <summary>
        /// 物料检测信号2
        /// </summary>
        /// <param name="isExist"></param>
        /// <returns></returns>
        public virtual bool MaterialDetection2(bool isExist) { return false; }
    
        /// <summary>
        /// 写入设备类型
        /// </summary>
        /// <param name="isExist"></param>
        /// <returns></returns>
        public virtual bool WriteDeviceType(int isExist) { return false; }
        /// <summary>
        /// 人工确认di0
        /// </summary>
        /// <returns></returns>
        public virtual bool personOk() { return true; }
 
        /// <summary>
        /// agv有货检测
        /// </summary>
        /// <returns></returns>
        public virtual bool agvAvailable() { return false; }
        /// <summary>
        /// agv无货检测
        /// </summary>
        /// <returns></returns>
        public virtual bool agvOutOfStock() { return false; }








        /// <summary>
        /// 中转输送线信号，，做任务之前都需要写入true  
        /// </summary>
        /// <returns></returns>
        public virtual bool W_zero109(bool value) { return false; }
        /// <summary>
        /// 左辊道对接设备可以出料
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public virtual bool W_zero110(bool value) { return false; }
        /// <summary>
        /// 右辊道对接设备可以出料
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public virtual bool W_zero111(bool value) { return false; }
        /// <summary>
        /// 左辊道对接设备出料完成
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public virtual bool W_zero112(bool value) { return false; }
        /// <summary>
        /// 右辊道对接设备出料完成
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public virtual bool W_zero113(bool value) { return false; }
        /// <summary>
        /// 左辊道对接设备可以进料
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public virtual bool W_zero114(bool value) { return false; }
        /// <summary>
        /// 右辊道对接设备可以进料
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public virtual bool W_zero115(bool value) { return false; }
        /// <summary>
        /// 左辊道对接设备进料完成
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        /// <returns></returns>
        public virtual bool W_zero116(bool value) { return false; }
        /// <summary>
        /// 右辊道对接设备进料完成
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public virtual bool W_zero117(bool value) { return false; }


        /// <summary>
        /// 左辊道可以进料
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public virtual bool R_zero119() { return AGVModel.AGVStateServer.BReadOnly119 == true; }
        /// <summary>
        /// 右辊道可以进料
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public virtual bool R_zero120() { return AGVModel.AGVStateServer.BReadOnly120 == true; }
        /// <summary>
        /// 左辊道单个进料完成
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public virtual bool R_zero121() { return AGVModel.AGVStateServer.BReadOnly121 == true; }
        /// <summary>
        /// 右辊道单个进料完成
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public virtual bool R_zero122() { return AGVModel.AGVStateServer.BReadOnly122 == true; }
        /// <summary>
        /// 左辊道可以出料
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public virtual bool R_zero123() { return AGVModel.AGVStateServer.BReadOnly123 == true; }
        /// <summary>
        /// 右辊道可以出料
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public virtual bool R_zero124() { return AGVModel.AGVStateServer.BReadOnly124 == true; }
        /// <summary>
        /// 左辊道出料完成
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public virtual bool R_zero125() { return AGVModel.AGVStateServer.BReadOnly125 == true; }
        /// <summary>
        /// 右辊道出料完成
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public virtual bool R_zero126() { return AGVModel.AGVStateServer.BReadOnly126 == true; }
  


        /// <summary>
        /// 左辊道要进数量-写入
        /// </summary>
        /// <param name="num"></param>
        /// <returns></returns>
        public virtual bool W_four119(int num) { return false; }
        /// <summary>
        /// 右辊道要进数量-写入
        /// </summary>
        /// <param name="num"></param>
        /// <returns></returns>
        public virtual bool W_four120(int num) { return false; }


        /// <summary>
        /// 充电推杆动作且到位【 0复位/1伸/2缩】
        /// </summary>
        /// <param name="num"></param>
        /// <returns></returns>
        public virtual bool W_four123(int num) { return false; }


        /// <summary>
        /// 开关门及货物进出【1开左门/2开右门/3开中间/4关左门/5关右门/6关中间/7关所有门且升阻挡】
        /// </summary>
        /// <param name="num"></param>
        /// <returns></returns>
        public virtual bool W_four124(int num) { return false; }
 
    }
}
