using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    [Table("agvalarmrecordinfo")]
    public class AgvAlarmRecordInfo
    {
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
        /// 系统类型
        /// </summary>
        public int systemtype { get; set; }
        /// <summary>
        /// 是否正常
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
