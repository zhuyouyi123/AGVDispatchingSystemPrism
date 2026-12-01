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
    /// AGV 休息点配置表（表 agvrestinfo）：无任务时车辆空闲停放的站点。
    /// devid 为休息点设备编号，agvdevid 表示指定给某台车专用（0 表示公用），
    /// 调度在车辆空闲时按 isenable 挑选休息点生成"休息"任务。
    /// </summary>
    [Table("agvrestinfo")]
    public class AgvRestInfo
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
