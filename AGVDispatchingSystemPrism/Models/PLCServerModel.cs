using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    public class PLCServerModel
    {
        public static List<PLCParentServer> pLCParentServers { get; set; } = new List<PLCParentServer>();
        public PLCServerModel()
        {
            LoadHardwarePLCInfo();
        }

        private void LoadHardwarePLCInfo()
        {
            try
            {
                //加载PLC连接通讯
                var hardwarePLCInfos = GlobalValues.GetData().Query<HardwarePLCInfo>(x => x.isenable);
                foreach (var hardwarePLCInfo in hardwarePLCInfos)
                {
                    PLCParentServer pLCParentServer = pLCParentServers.FirstOrDefault(x => x.hardwarePLCInfo.id == hardwarePLCInfo.id);
                    if (pLCParentServer == null)
                    {
                        switch (hardwarePLCInfo.communicationtype)
                        {
                            case (int)CommunicationType.One: //S7
                                pLCParentServer = new PLCS7Server(hardwarePLCInfo);
                                break;
                            case (int)CommunicationType.Two://ModbusTcp
                                pLCParentServer = new PLCModbusServer(hardwarePLCInfo);
                                break;
                            case (int)CommunicationType.Three://三菱-MC
                                pLCParentServer = new PLCSMCServer(hardwarePLCInfo);
                                break;
                            case (int)CommunicationType.Four://基恩士-MC
                                pLCParentServer = new PLCJMCServer(hardwarePLCInfo);
                                break;
                            case (int)CommunicationType.Five://欧姆龙
                                pLCParentServer = new PLCFINSServer(hardwarePLCInfo);
                                break;
                            default:
                                break;
                        }
                        if (pLCParentServer != null) pLCParentServers.Add(pLCParentServer);
                    }
                }
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"PLC连接加载出现问题:{ex.Message}!");
            }
        }
    }
}
