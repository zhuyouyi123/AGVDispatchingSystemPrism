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
    public class AutomaticDoorModel
    {
        public static List<AutomaticDoorModel> AutomaticDoorModels = new List<AutomaticDoorModel>();
        public AgvAutomaticDoorInfo AgvAutomaticDoorInfo { get; set; }
        public AutomaticDoorViewModel AutomaticDoorViewModel { get; set; }
        public LogClass logClass { get; set; }
        public DateTime OpenTime { get; set; }
        public int CloseTime { get; set; }
        public DoorArrayEnum DoorArrayEnum { get; set; } = DoorArrayEnum.NoExist;
        public AutomaticDoorModel()
        {
            AutomaticDoorModels.Add(this);
        }

        public void InitObj()
        {
            try
            {
                bool b = false;
                int pos = 0;
                b = GlobalValues.GetQueueModel().QueryPosition_Normal(AgvAutomaticDoorInfo.devid, AgvAutomaticDoorInfo.groupid, ref pos);
                if (b)
                {
                    switch ((DoorArrayEnum)pos)
                    {
                        case DoorArrayEnum.NoBehindCar:
                            if (DoorArrayEnum != DoorArrayEnum.NoBehindCar)
                            {
                                if (CloseDoor()) DoorArrayEnum = DoorArrayEnum.NoBehindCar;
                            }
                            break;
                        case DoorArrayEnum.BehindCar:
                            if (DoorArrayEnum != DoorArrayEnum.BehindCar)
                            {
                                if (OpenDoor())
                                {
                                    GlobalValues.GetQueueModel().Enqueue(AgvAutomaticDoorInfo.devid, AgvAutomaticDoorInfo.groupid);
                                    Task.Delay(PineMath.MidTime).Wait();
                                    DoorArrayEnum = DoorArrayEnum.BehindCar;
                                    GlobalValues.GetQueueModel().Dequeue(AgvAutomaticDoorInfo.devid, AgvAutomaticDoorInfo.groupid);
                                }
                            }
                            break;
                        case DoorArrayEnum.FrontAndNoBehindCar:
                            DoorArrayEnum = DoorArrayEnum.FrontAndNoBehindCar;
                            break;
                        case DoorArrayEnum.FrontAndBehindCar:
                            //if (DoorArrayEnum != DoorArrayEnum.FrontAndNoBehindCar)
                            //{
                            GlobalValues.GetQueueModel().Enqueue(AgvAutomaticDoorInfo.devid, AgvAutomaticDoorInfo.groupid);
                            Task.Delay(PineMath.MidTime).Wait();
                            DoorArrayEnum = DoorArrayEnum.FrontAndNoBehindCar;
                            GlobalValues.GetQueueModel().Dequeue(AgvAutomaticDoorInfo.devid, AgvAutomaticDoorInfo.groupid);
                            //}
                            break;
                        case DoorArrayEnum.NoExist:
                            DoorArrayEnum = DoorArrayEnum.NoExist;
                            break;
                        default:
                            break;
                    }
                }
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
        public bool OpenDoor()
        {
            bool b = false;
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
