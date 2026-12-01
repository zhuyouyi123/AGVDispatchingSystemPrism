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
    /// AGV 故障码字典表（表 agvalarminfo）：维护车体上报故障码与中文说明的对应关系，
    /// 用于把 AgvAlarmRecordInfo 中记录的数字故障码翻译成可读文本。
    /// </summary>
    [Table("agvalarminfo")]
    public class AgvAlarmInfo
    {
        /// <summary>
        /// 自增主键
        /// </summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int id { get; set; }
        /// <summary>
        /// 故障码
        /// </summary>
        public int alarmcode { get; set; }
        /// <summary>
        /// 说明
        /// </summary>
        public string remark { get; set; }
    }
}
