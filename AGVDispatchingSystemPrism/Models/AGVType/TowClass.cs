using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    /// <summary>
    /// 牵引AGV
    /// </summary>
    public class TowClass : AGVSuperClass
    {
        public TowClass(AGVModel aGVModel) : base(aGVModel)
        {
        }

        private bool Discharging()
        {
            AGVModel.AGVStateServer.Drag_Uinstall = AGVTriggerEnum.Action;//放料
            startime = DateTime.Now;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                Task.Delay(PineMath.MidTime).Wait();
                if (IsArrived())
                {
                    Task.Delay(PineMath.MidTime).Wait();
                    return true;
                }
            }
            AGVModel.logclass.Push("牵引AGV下降超时！");
            return false;
        }
        private bool Reclaiming()
        {
            AGVModel.AGVStateServer.Drag_Install = AGVTriggerEnum.Action;//取料
            startime = DateTime.Now;
            while (GlobalValues.isClosing && AGVActionTimeOut)
            {
                Task.Delay(PineMath.MidTime).Wait();
                if (IsArrived())
                {
                    Task.Delay(PineMath.MidTime).Wait();
                    return true;
                }
            }
            AGVModel.logclass.Push("牵引AGV上升超时！");
            return false;
        }

        public override bool ForkLift(float height, bool isLift)
        {
            if (isLift == true) return Reclaiming();
            return Discharging();
        }
    }
}
