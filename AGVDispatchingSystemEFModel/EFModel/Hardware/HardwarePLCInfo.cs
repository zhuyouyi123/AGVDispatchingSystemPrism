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
    /// PLC配置表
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
        /// plc通讯协议类型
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
        /// 西门子的plc类型
        /// </summary>
        public int s7plctype { get; set; }
        /// <summary>
        /// MC协议类型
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
