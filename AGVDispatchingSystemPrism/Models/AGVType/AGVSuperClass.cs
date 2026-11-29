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
        /// 物料检测
        /// </summary>
        /// <param name="isExist"></param>
        /// <returns></returns>
        public virtual bool MaterialDetection(bool isExist) { return false; }

        /// 停顿
        /// </summary>
        public virtual bool Pause() { return Stop(); }

        /// <summary>
        /// 复位
        /// </summary>
        /// <returns></returns>
        public virtual bool Reset() { return false; }
        /// <summary>
        /// 推杆前进
        /// </summary>
        /// <returns></returns>
        public virtual bool Advance() { return false; }
        /// <summary>
        /// 推杆后退
        /// </summary>
        /// <returns></returns>
        public virtual bool Backward() { return false; }
        /// <summary>
        /// 缓慢下降
        /// </summary>
        /// <returns></returns>
        public virtual bool SlowDescent() { return false; }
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
        /// 放好状态
        /// </summary>
        /// <param name="isExist"></param>
        /// <returns></returns>
        public virtual bool PutAway(int isExist) { return false; }
        /// <summary>
        /// 写入设备类型
        /// </summary>
        /// <param name="isExist"></param>
        /// <returns></returns>
        public virtual bool WriteDeviceType(int isExist) { return false; }
        /// <summary>
        /// 辊道AGV写线圈 109~117
        /// </summary>
        public virtual bool W_zero109(bool value) { return false; }
        public virtual bool W_zero110(bool value) { return false; }
        public virtual bool W_zero111(bool value) { return false; }
        public virtual bool W_zero112(bool value) { return false; }
        public virtual bool W_zero113(bool value) { return false; }
        public virtual bool W_zero114(bool value) { return false; }
        public virtual bool W_zero115(bool value) { return false; }
        public virtual bool W_zero116(bool value) { return false; }
        public virtual bool W_zero117(bool value) { return false; }
        /// <summary>
        /// 辊道AGV写寄存器 119/120/123/124
        /// </summary>
        public virtual bool W_four119(int Offset) { return false; }
        public virtual bool W_four120(int Offset) { return false; }
        public virtual bool W_four123(int value) { return false; }
        public virtual bool W_four124(int value) { return false; }
        /// <summary>
        /// 确认按钮信号
        /// </summary>
        public virtual bool personOk() { return false; }
    }
}
