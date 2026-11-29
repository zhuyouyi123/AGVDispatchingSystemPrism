using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    [Table("agvrestinfo")]
    public class AgvRestInfo
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int id { get; set; }
        /// <summary>
        /// 设备编号
        /// </summary>
        public string devid { get; set; }
        /// <summary>
        /// 站点
        /// </summary>
        public int station { get; set; }
        /// <summary>
        /// AGV编号
        /// </summary>
        public int agvdevid { get; set; }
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
