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
    /// 站点排队组配置表（表 agvqueueinfo）：一个 groupid 代表一条排队通道，
    /// 组内站点按序号排布，No01~No16 为队首到队尾的站点号（可空），stations 为组内站点串。
    /// AgvStationInfo 通过 grps（由 groups 解析出的组号集合）引用本表，实现"同一通道内先到先得、按序进车"。
    /// </summary>
    [Table("agvqueueinfo")]
    public class AgvQueueInfo
    {
        /// <summary>
        /// 自增主键
        /// </summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int id { get; set; }
        /// <summary>
        /// 排队组号
        /// </summary>
        public int groupid { get; set; }
        /// <summary>
        /// 组内站点串：站点号以 ";" 分隔
        /// </summary>
        public string stations { get; set; }
        /// <summary>
        /// 组内第 1 个站点（队首）
        /// </summary>
        public int? No01 { get; set; }
        /// <summary>
        /// 组内第 2 个站点
        /// </summary>
        public int? No02 { get; set; }
        /// <summary>
        /// 组内第 3 个站点
        /// </summary>
        public int? No03 { get; set; }
        /// <summary>
        /// 组内第 4 个站点
        /// </summary>
        public int? No04 { get; set; }
        /// <summary>
        /// 组内第 5 个站点
        /// </summary>
        public int? No05 { get; set; }
        /// <summary>
        /// 组内第 6 个站点
        /// </summary>
        public int? No06 { get; set; }
        /// <summary>
        /// 组内第 7 个站点
        /// </summary>
        public int? No07 { get; set; }
        /// <summary>
        /// 组内第 8 个站点
        /// </summary>
        public int? No08 { get; set; }
        /// <summary>
        /// 组内第 9 个站点
        /// </summary>
        public int? No09 { get; set; }
        /// <summary>
        /// 组内第 10 个站点
        /// </summary>
        public int? No10 { get; set; }
        /// <summary>
        /// 组内第 11 个站点
        /// </summary>
        public int? No11 { get; set; }
        /// <summary>
        /// 组内第 12 个站点
        /// </summary>
        public int? No12 { get; set; }
        /// <summary>
        /// 组内第 13 个站点
        /// </summary>
        public int? No13 { get; set; }
        /// <summary>
        /// 组内第 14 个站点
        /// </summary>
        public int? No14 { get; set; }
        /// <summary>
        /// 组内第 15 个站点
        /// </summary>
        public int? No15 { get; set; }
        /// <summary>
        /// 组内第 16 个站点（队尾）
        /// </summary>
        public int? No16 { get; set; }
    }
}
