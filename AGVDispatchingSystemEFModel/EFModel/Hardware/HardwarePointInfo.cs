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
    /// PLC 点位配置表（表 hardwarepointinfo）：每个读写点位一条记录，挂在 HardwarePLCInfo 之下。
    /// hardwareplcinfoid 指明所属 PLC；dborarea/point 组成地址（DB 块号 + 偏移量，或 Modbus 区 + 寄存器地址）；
    /// datatype 对应 PLCDataType，决定按 string/int/bit/bool/uint 哪种方式读写；
    /// length 为数据长度，bitpoint 用于位寻址，isheartbeat/hearvalue 用于心跳检测。
    /// 行内的 dbdatatype、modbusarea、mcarea 为不同协议各自的区域参数。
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
        /// 所属 PLC 表的 id：关联 HardwarePLCInfo.id
        /// </summary>
        public int hardwareplcinfoid{ get; set; }
        /// <summary>
        /// 块区域：S7 的 DB 块类型标识，默认 132
        /// </summary>
        public int dbdatatype { get; set; } = 132;
        /// <summary>
        /// DB块或者modbus区
        /// </summary>
        public int dborarea { get; set; }
        /// <summary>
        /// modbus 区域：对应 ModbusAreaType（0x/1x/3x/4x 区）
        /// </summary>
        public int modbusarea { get; set; } = 502;
        /// <summary>
        /// mc 区域：对应 MCDeviceType（M/L/D 区），仅 MC 协议使用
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
        /// 数据类型：取值对应 PLCDataType（S7-string/string/int/bit/bool/uint）
        /// </summary>
        public int datatype { get; set; }
        /// <summary>
        /// 心跳
        /// </summary>
        public bool isheartbeat { get; set; }
        /// <summary>
        /// 心跳值
        /// </summary>
        public string hearvalue { get; set; }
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
