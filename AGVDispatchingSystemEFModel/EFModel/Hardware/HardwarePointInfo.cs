using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    /// <summary>
    /// plc点位表
    /// </summary>
    [Table("hardwarepointinfo")]
    public class HardwarePointInfo
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        /// <summary>
        /// 用户id
        /// </summary>
        public int id { get; set; }
        /// <summary>
        /// 点位名称
        /// </summary>
        public string devid { get; set; }
        /// <summary>
        /// PLC表id
        /// </summary>
        public int hardwareplcinfoid{ get; set; }
        /// <summary>
        /// 块区域
        /// </summary>
        public int dbdatatype { get; set; } = 132;
        /// <summary>
        /// DB块或者modbus区
        /// </summary>
        public int dborarea { get; set; }
        /// <summary>
        /// modbusarea
        /// </summary>
        public int modbusarea { get; set; } = 502;
        /// <summary>
        /// mc区域
        /// </summary>
        public int mcarea { get; set; }
        /// <summary>
        /// 偏移量或者点位
        /// </summary>
        public int point { get; set; }
        /// <summary>
        /// 点位名称
        /// </summary>
        public string spoint { get; set; }
        /// <summary>
        /// bit点位
        /// </summary>
        public int bitpoint { get; set; }
        /// <summary>
        ///数据长度
        /// </summary>
        public int length { get; set; } = 1;
        /// <summary>
        ///数据类型
        /// </summary>
        public int datatype { get; set; }
        /// <summary>
        /// 心跳
        /// </summary>
        public bool isheartbeat { get; set; }
        /// <summary>
        /// 心跳值1
        /// </summary>
        public string hearvalue1 { get; set; }
        /// <summary>
        /// 心跳值2
        /// </summary>
        public string hearvalue2 { get; set; }
        /// <summary>
        /// 提示信息
        /// </summary>
        public string msg { get; set; }
        /// <summary>
        /// 启用
        /// </summary>
        public bool isenable { get; set; } = true;
    }
}
