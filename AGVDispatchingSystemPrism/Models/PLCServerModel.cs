using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Model
{
    /// <summary>
    /// PLC 连接管理模型：系统启动时按 HardwarePLCInfo 配置表，为每台启用的 PLC 创建对应协议的
    /// <see cref="PLCParentServer"/> 子类实例，并集中保存在静态集合中，供业务层按点位号间接寻址。
    /// <para>
    /// 调用链：业务流程调用 GlobalValues.ProcessPoint(pointid, Read/Write/WriteOrRead, value, out retvalue)
    /// → 查 HardwarePointInfo 得到 hardwareplcinfoid → 在本类的 pLCParentServers 中找到该 PLC 的连接实例
    /// → 调用 ReadValue / WriteValue 完成实际通讯。
    /// </para>
    /// <para>
    /// 本类只负责“建实例”，不负责建连；TCP 连接由各协议子类在首次读写时惰性建立。
    /// </para>
    /// </summary>
    public class PLCServerModel
    {
        /// <summary>
        /// 运行中的 PLC 连接实例集合（按 PLC 配置的 id 与 HardwarePointInfo.hardwareplcinfoid 对应）。
        /// 静态集合，全进程共享；GlobalValues.IsConnected / ProcessPoint 都直接从这里按设备查找实例。
        /// </summary>
        public static List<PLCParentServer> pLCParentServers { get; set; } = new List<PLCParentServer>();
        /// <summary>
        /// 构造函数：创建即加载配置并建立 PLC 连接实例（由 MainModel 在系统启动时调用）。
        /// </summary>
        public PLCServerModel()
        {
            LoadHardwarePLCInfo();
        }

        /// <summary>
        /// 从 HardwarePLCInfo 表加载所有启用的 PLC 配置，按 communicationtype 创建对应的协议实例：
        /// 1=S7、2=ModbusTcp、其余为 MC 与欧姆龙 FINS。
        /// <para>
        /// 注意装配关系：Three 分支装配 PLCSMCServer（直接使用 point 作为软元件号），Four 分支装配 PLCJMCServer
        /// （会把 point 按“/100*16”换算），两类 MC 实现不能混用，现场配置需与 PLC 实际软元件编号方式一致。
        /// </para>
        /// <para>
        /// 幂等处理：已存在于集合中的 PLC（按配置 id 比对）不会重复创建，因此重复调用本方法只会补建新增设备。
        /// 未知协议类型直接跳过。异常仅弹窗提示，不中断系统启动。
        /// </para>
        /// </summary>
        private void LoadHardwarePLCInfo()
        {
            try
            {
                //加载PLC连接通讯
                var hardwarePLCInfos = GlobalValues.GetData().Query<HardwarePLCInfo>(x => x.isenable);
                foreach (var hardwarePLCInfo in hardwarePLCInfos)
                {
                    // 已建过实例的 PLC 直接跳过，避免重复连接同一台设备
                    PLCParentServer pLCParentServer = pLCParentServers.FirstOrDefault(x => x.hardwarePLCInfo.id == hardwarePLCInfo.id);
                    if (pLCParentServer == null)
                    {
                        // 按协议类型选择具体实现类，各实现类内部负责该协议的地址解析与报文收发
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
                        // 协议未知时 pLCParentServer 仍为 null，不加入集合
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
