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
    /// AGV 报警记录表（表 agvalarmrecordinfo）：车体或调度系统每次产生/恢复报警时追加一条记录，
    /// 与 AgvAlarmInfo（故障码字典）通过 alarmcode 关联，systemtype 区分车体报错与系统报错。
    /// </summary>
    [Table("agvalarmrecordinfo")]
    public class AgvAlarmRecordInfo
    {
        /// <summary>
        /// 自增主键
        /// </summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int id { get; set; }
        /// <summary>
        /// AGV编号
        /// </summary>
        public int devid { get; set; }
        /// <summary>
        /// AGV IP地址
        /// </summary>
        public string agvip { get; set; }
        /// <summary>
        /// 系统类型：取值对应 SystemType 枚举（1-车体报错，2-系统报错）
        /// </summary>
        public int systemtype { get; set; }
        /// <summary>
        /// 是否正常：true 表示该条记录是报警恢复正常，false 表示产生报警
        /// </summary>
        public bool isnormal { get; set; }
        /// <summary>
        /// 报警信息
        /// </summary>
        public string msg { get; set; }
        /// <summary>
        /// 创建时间
        /// </summary>
        public string createtime { get; set; }

    }
}
