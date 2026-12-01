using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Model;
using AGVDispatchingSystemPrism.ViewModels;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    /// <summary>
    /// 自动门运行时模型：根据自动门所在组内的排队情况，决定开关门并维护门前后是否有车。
    /// 静态集合 AutomaticDoorModels 汇总所有门；DoorArrayEnum 表示门状态
    /// （NoBehindCar/BehindCar/FrontAndNoBehindCar/FrontAndBehindCar/NoExist），用于门控放行。
    /// 每 new 一个实例会自动注册到 AutomaticDoorModels。
    /// </summary>
    public class AutomaticDoorModel
    {
        // 所有自动门模型
        public static List<AutomaticDoorModel> AutomaticDoorModels = new List<AutomaticDoorModel>();
        // 门的配置（编号、组号、开关门 IO、开门到位 IO）
        public AgvAutomaticDoorInfo AgvAutomaticDoorInfo { get; set; }
        // 对应界面视图模型
        public AutomaticDoorViewModel AutomaticDoorViewModel { get; set; }
        // 日志
        public LogClass logClass { get; set; }
        // 最近一次开门时间
        public DateTime OpenTime { get; set; }
        // 关门相关时间参数
        public int CloseTime { get; set; }
        // 当前门状态
        public DoorArrayEnum DoorArrayEnum { get; set; } = DoorArrayEnum.NoExist;
        /// <summary>
        /// 构造函数：创建门模型并自动注册到静态集合 AutomaticDoorModels。
        /// </summary>
        public AutomaticDoorModel()
        {
            AutomaticDoorModels.Add(this);
        }

        /// <summary>
        /// 刷新单个自动门状态（由界面/定时器周期调用）：
        /// 先查询门所在组的排队状态（QueryPosition_Normal 返回 DoorArrayEnum），再据此开关门：
        ///   - 门后无车：若当前不是"门后无车"则执行关门并置状态；
        ///   - 门后有车：若当前不是"门后有车"则开门，短暂延时后把本车临时入队再出队（占位放行），置状态；
        ///   - 门前有车或前后都有车：保持开门，并在"前后都有车"时做一次占位放行；
        ///   - NoExist：门状态不存在，保持原样。
        /// 最后更新界面上的连接/断开状态。
        /// </summary>
        public void InitObj()
        {
            try
            {
                bool b = false;
                int pos = 0;
                // 查询门所在组的门状态（结果为 DoorArrayEnum 的整数值）
                b = GlobalValues.GetQueueModel().QueryPosition_Normal(AgvAutomaticDoorInfo.devid, AgvAutomaticDoorInfo.groupid, ref pos);
                if (b)
                {
                    switch ((DoorArrayEnum)pos)
                    {
                        case DoorArrayEnum.NoBehindCar:
                            // 门后无车：需要关门，避免无关车辆进入
                            if (DoorArrayEnum != DoorArrayEnum.NoBehindCar)
                            {
                                if (CloseDoor()) DoorArrayEnum = DoorArrayEnum.NoBehindCar;
                            }
                            break;
                        case DoorArrayEnum.BehindCar:
                            // 门后有车：需要开门放行
                            if (DoorArrayEnum != DoorArrayEnum.BehindCar)
                            {
                                if (OpenDoor())
                                {
                                    // 开门后把门临时入队再出队，模拟"门占位"一次，保证时序
                                    GlobalValues.GetQueueModel().Enqueue(AgvAutomaticDoorInfo.devid, AgvAutomaticDoorInfo.groupid);
                                    Task.Delay(PineMath.MidTime).Wait();
                                    DoorArrayEnum = DoorArrayEnum.BehindCar;
                                    GlobalValues.GetQueueModel().Dequeue(AgvAutomaticDoorInfo.devid, AgvAutomaticDoorInfo.groupid);
                                }
                            }
                            break;
                        case DoorArrayEnum.FrontAndNoBehindCar:
                            // 门前有车、门后无车：保持开门（车辆正在通过门前区域）
                            DoorArrayEnum = DoorArrayEnum.FrontAndNoBehindCar;
                            break;
                        case DoorArrayEnum.FrontAndBehindCar:
                            //if (DoorArrayEnum != DoorArrayEnum.FrontAndNoBehindCar)
                            //{
                            // 前后都有车：做一次占位放行
                            GlobalValues.GetQueueModel().Enqueue(AgvAutomaticDoorInfo.devid, AgvAutomaticDoorInfo.groupid);
                            Task.Delay(PineMath.MidTime).Wait();
                            DoorArrayEnum = DoorArrayEnum.FrontAndNoBehindCar;
                            GlobalValues.GetQueueModel().Dequeue(AgvAutomaticDoorInfo.devid, AgvAutomaticDoorInfo.groupid);
                            //}
                            break;
                        case DoorArrayEnum.NoExist:
                            // 门状态不存在，不动作
                            DoorArrayEnum = DoorArrayEnum.NoExist;
                            break;
                        default:
                            break;
                    }
                }
                // 刷新界面连接状态：以开门 IO 点是否连通作为在线判据
                bool iscon = GlobalValues.IsConnected(AgvAutomaticDoorInfo.openio);
                AutomaticDoorViewModel.Connected = iscon;
                AutomaticDoorViewModel.Disconnected = !iscon;
            }
            catch (Exception ex)
            {
                logClass.Push($"设备编号：{AgvAutomaticDoorInfo.devid}-{ex.Message}");
            }
        }

        //开门-通用版
        /// <summary>
        /// 开门（通用版）：先复位关门点，再读取开门输出/开门到位反馈；
        /// 两者都到位则认为已开门（返回 true），否则（未到位）写出开门信号。
        /// 返回 false 表示本次尚未确认开门到位，需下次再检查。
        /// </summary>
        /// <returns>true=开门已到位；false=尚未到位（已发出开门指令或仍等待）</returns>
        public bool OpenDoor()
        {
            bool b = false;
            //20260818 先清关门输出，避免开关门信号冲突
            GlobalValues.ProcessPoint(AgvAutomaticDoorInfo.closeio, ReadOrWriteType.WriteOrRead, false, out object CloseValue);//20260818
            Task.Delay(PineMath.MaxTime).Wait();

            bool? isopendo = GlobalValues.ProcessPoint(AgvAutomaticDoorInfo.openio, ReadOrWriteType.Read, true, out object value);
            bool? isopendi = GlobalValues.ProcessPoint(AgvAutomaticDoorInfo.opendi, ReadOrWriteType.Read, true, out value);
            if (isopendo == true && isopendi == true)
            {
                logClass.Push($"开门已到位");
                b = true;
            }
            else
            {
                if (isopendo!=true)
                {
                    logClass.Push($"准备打开_开门点位！");
                    GlobalValues.ProcessPoint(AgvAutomaticDoorInfo.openio, ReadOrWriteType.Write, true, out value);
                }
            }
            Task.Delay(PineMath.MaxMaxTime).Wait();
            return b;
        }
        //关门-通用版
        /// <summary>
        /// 关门（通用版）：读取开门输出点，若当前处于开门状态则先清开门输出再置关门输出；
        /// 否则（已是关状态）直接写关门输出。
        /// 返回 true 表示本次检测到门原处于开状态并执行了关门动作。
        /// </summary>
        /// <returns>true=执行了关门；false=门本就是关的/未执行</returns>
        public bool CloseDoor()
        {
            bool b = false;
            bool? isopendo = GlobalValues.ProcessPoint(AgvAutomaticDoorInfo.openio, ReadOrWriteType.Read, false, out object value);
            if (isopendo == true )
            {
                b = true;
                logClass.Push($"关门");

                GlobalValues.ProcessPoint(AgvAutomaticDoorInfo.closeio, ReadOrWriteType.Write, false, out value);//20260818
            }
            else
            {
                GlobalValues.ProcessPoint(AgvAutomaticDoorInfo.openio, ReadOrWriteType.Write, false, out value);

                Task.Delay(PineMath.MidTime).Wait();//20260818
                GlobalValues.ProcessPoint(AgvAutomaticDoorInfo.closeio, ReadOrWriteType.Write, true, out value);
            }
            return b;
        }
    }
}
