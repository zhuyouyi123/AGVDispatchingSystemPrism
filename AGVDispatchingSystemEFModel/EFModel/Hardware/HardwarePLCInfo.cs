using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    /// <summary>
    /// PLC 连接配置表（表 hardwareplcinfo）：调度通过本表建立与现场 PLC 的通讯链路。
    /// communicationtype 决定用哪个协议驱动（对应 CommunicationType：S7 / ModbusTcp / 三菱MC / 基恩士MC / 欧姆龙FINS），
    /// s7plctype、mctype、rack、slot、mdslave 分别对应不同协议的寻址参数，只有与本协议相关的字段才有意义。
    /// HardwarePointInfo 通过 hardwareplcinfoid 挂到某台 PLC 下。
    /// </summary>
    [Table("hardwareplcinfo")]
    public class HardwarePLCInfo
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        /// <summary>
        /// 用户id
        /// </summary>
        public int id { get; set; }
        /// <summary>
        /// 设备编号
        /// </summary>
        public string devid { get; set; }
        /// <summary>
        /// plc通讯协议类型：取值对应 CommunicationType 枚举
        /// </summary>
        public int communicationtype { get; set; }
        /// <summary>
        /// PLCIP地址
        /// </summary>
        public string plcip { get; set; }
        /// <summary>
        /// 端口号
        /// </summary>
        public int plcport { get; set; } = 502;
        /// <summary>
        /// 西门子的plc类型：取值对应 PLCCpuType 枚举（S7200/S7300/S71200/S71500 等）
        /// </summary>
        public int s7plctype { get; set; }
        /// <summary>
        /// MC协议类型：取值对应 McType 枚举（MC1E/MC3E/MC4E），仅三菱/基恩士协议使用
        /// </summary>
        public int mctype { get; set; }
        /// <summary>
        /// 机架号
        /// </summary>
        public int rack { get; set; } = 0;
        /// <summary>
        /// CPU S71200 为0
        /// </summary>
        public int slot { get; set; } = 1;
        /// <summary>
        /// modbustcp 的slave
        /// </summary>
        public int mdslave { get; set; } = 1;
        /// <summary>
        /// 异常信息记录
        /// </summary>
        public string msg { get; set; }
        /// <summary>
        /// 是否启用
        /// </summary>
        public bool isenable { get; set; } = true;
    }
}
