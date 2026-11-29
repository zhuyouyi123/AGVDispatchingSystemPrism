using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    [Table("agvautomaticdoorinfo")]
    public class AgvAutomaticDoorInfo
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int id { get; set; }
        /// <summary>
        /// 设备编号
        /// </summary>
        public int devid { get; set; }
        /// <summary>
        /// 所在组
        /// </summary>
        public int groupid { get; set; }
        /// <summary>
        /// 开门点位
        /// </summary>
        public int openio { get; set; }
        /// <summary>
        /// 关门点位
        /// </summary>
        public int closeio { get; set; }
        /// <summary>
        /// 开门到位信号点位
        /// </summary>
        public int opendi { get; set; }
        /// <summary>
        /// 关门到位信号点位
        /// </summary>
        public int closedi { get; set; }
        /// <summary>
        /// 是否启用
        /// </summary>
        public bool isenable { get; set; } = true;
        /// <summary>
        /// 说明
        /// </summary>
        public string remark { get; set; }

    }
}
