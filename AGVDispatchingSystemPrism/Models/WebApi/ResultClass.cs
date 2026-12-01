using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    /// <summary>
    /// 接口统一返回体（最简形式）：只含成功标志与提示信息，对应 WMS/上位系统返回的 {"code":...,"msg":"..."} 结构。
    /// 调用方用 JsonConvert 反序列化后，以 code 判断成败、msg 作为错误原因记录日志或界面提示。
    /// </summary>
    public class ResultClass
    {
        /// <summary>
        /// 业务是否成功：true 成功，false 失败。
        /// </summary>
        public bool code { get; set; }
        /// <summary>
        /// 提示信息：失败时为失败原因，成功时通常为 "成功"。
        /// </summary>
        public string msg { get; set; }
    }

    /// <summary>
    /// 带数据载荷的接口返回体：除提示信息外还携带 data（JSON 字符串），
    /// 用于某些接口在成功时一并返回业务数据，由调用方二次反序列化。
    /// </summary>
    public class Result_kt_Class
    {
        /// <summary>
        /// 提示信息 / 错误原因。
        /// </summary>
        public string msg { get; set; }
        /// <summary>
        /// 业务数据（JSON 字符串），结构由具体接口约定。
        /// </summary>
        public string data { get; set; }

    }

    /// <summary>
    /// AGV 实时状态数据模型：用于把 AGV 的速度、电量、位姿、故障与在线状态等打包传输（界面上报或对外推送）。
    /// </summary>
    public class AGVNewClass
    {
        /// <summary>
        /// 速度
        /// </summary>
        public float AGVSpeed { get; set; }
        /// <summary>
        /// 电量
        /// </summary>
        public ushort BatteryPower { get; set; }
        /// <summary>
        /// X
        /// </summary>
        public float X { get; set; }
        /// <summary>
        /// Y
        /// </summary>
        public float Y { get; set; }
        /// <summary>
        /// Angle
        /// </summary>
        public float Angle { get; set; }
        /// <summary>
        /// 故障
        /// </summary>
        public bool Alarm { get; set; }

        /// <summary>
        /// 是否连接
        /// </summary>
        public bool Connected_Info { get; set; }

    }
}
