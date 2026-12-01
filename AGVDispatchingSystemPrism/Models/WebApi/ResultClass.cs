using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    public class ResultClass
    {
        public bool code { get; set; }
        public string msg { get; set; }
    }

    public class Result_kt_Class
    {
        public string msg { get; set; }
        public string data { get; set; }

    }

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
