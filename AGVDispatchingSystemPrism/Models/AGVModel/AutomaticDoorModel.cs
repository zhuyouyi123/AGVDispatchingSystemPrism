using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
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
                b = GlobalValues.GetQueueModel().QueryPositionThree( AgvAutomaticDoorInfo.groupid, AgvAutomaticDoorInfo.devid, out int pos); 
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
                                    GlobalValues.GetQueueModel().QueryPositionFive(AgvAutomaticDoorInfo.groupid, AgvAutomaticDoorInfo.devid, false);
                                    Task.Delay(PineMath.MidTime).Wait();
                                    DoorArrayEnum = DoorArrayEnum.BehindCar;
                                    GlobalValues.GetQueueModel().QueryPositionFive(AgvAutomaticDoorInfo.groupid, AgvAutomaticDoorInfo.devid);
                                }
                            }
                            break;
                        case DoorArrayEnum.FrontAndNoBehindCar:
                            DoorArrayEnum = DoorArrayEnum.FrontAndNoBehindCar;
                            break;
                        case DoorArrayEnum.FrontAndBehindCar:
                            GlobalValues.GetQueueModel().QueryPositionFive(AgvAutomaticDoorInfo.groupid, AgvAutomaticDoorInfo.devid, false);
                            Task.Delay(PineMath.MidTime).Wait();
                            DoorArrayEnum = DoorArrayEnum.FrontAndNoBehindCar;
                            GlobalValues.GetQueueModel().QueryPositionFive(AgvAutomaticDoorInfo.groupid, AgvAutomaticDoorInfo.devid);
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
            bool? isopendo = GlobalValues.ProcessPoint(AgvAutomaticDoorInfo.openio, ReadOrWriteType.Read, true, out object value);
            bool? isopendi = GlobalValues.ProcessPoint(AgvAutomaticDoorInfo.opendi, ReadOrWriteType.Read, true, out value);
            if (isopendo == true && isopendi == true)
            {
                logClass.Push($"开门到位！");
                b = true;
            }
            else
            {
                if (isopendo!=true)
                {
                    logClass.Push($"打开_开门点位！");
                    GlobalValues.ProcessPoint(AgvAutomaticDoorInfo.openio, ReadOrWriteType.Write, true, out value);
                }
            }
            return b;
        }
        //关门-通用版
        public bool CloseDoor()
        {
            bool b = false;
            bool? isopendo = GlobalValues.ProcessPoint(AgvAutomaticDoorInfo.openio, ReadOrWriteType.Read, false, out object value);
            if (isopendo == true)
            {
                b = true;
                logClass.Push($"关门");
            }
            else
            {
                GlobalValues.ProcessPoint(AgvAutomaticDoorInfo.openio, ReadOrWriteType.Write, false, out value);
            }
            return b;
        }
    }
}
