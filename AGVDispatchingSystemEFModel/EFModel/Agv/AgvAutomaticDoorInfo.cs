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
    /// 自动门配置表（表 agvautomaticdoorinfo）：一辆车/一套门的开关门 IO 点位映射。
    /// openio/closeio 为写线圈（输出），opendi/closedi 为到位信号（输入），
    /// 调度通过 PLC 读写这些点位完成"开门—等到位—通过—关门"的通行控制。
    /// </summary>
    [Table("agvautomaticdoorinfo")]
    public class AgvAutomaticDoorInfo
    {
        /// <summary>
        /// 自增主键
        /// </summary>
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
