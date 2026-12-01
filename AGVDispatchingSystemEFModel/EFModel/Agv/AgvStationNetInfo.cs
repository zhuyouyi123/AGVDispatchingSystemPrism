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
    /// 站间路线表（表 agvstationnetinfo）：描述站点之间的连通关系，是调度寻路的边。
    /// station0 为起点站、station1 为终点站，method 表示该段路线的通行方式（0 为普通路，其它值对应特定行走方式）。
    /// 有向图：A→B 与 B→A 是两条独立记录，路径规划按此表做最短路径搜索。
    /// </summary>
    [Table("agvstationnetinfo")]
    public class AgvStationNetInfo
    {
        /// <summary>
        /// 自增主键
        /// </summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int id { get; set; }
        /// <summary>
        /// 起点站点号
        /// </summary>
        public int station0 { get; set; }
        /// <summary>
        /// 终点站点号
        /// </summary>
        public int station1 { get; set; }
        /// <summary>
        /// 通行方式（0 为普通路线，其它值表示特殊通行方式，如钻货架/举升通过等）
        /// </summary>
        public int method { get; set; }
    }
}
