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
    /// 地图类型表（表 agvmaptypeinfo）：地图编号与说明的字典表。
    /// AgvInfo.maptype、AgvStationInfo 所属地图、TaskInfo.maptype 均引用此表的 maptype 值，
    /// 多楼层/多车间场景下靠它区分不同地图。
    /// </summary>
    [Table("agvmaptypeinfo")]
    public class AgvMapTypeInfo
    {
        /// <summary>
        /// 自增主键
        /// </summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int id { get; set; }
        /// <summary>
        /// 地图类型
        /// </summary>
        public int maptype { get; set; }
        /// <summary>
        /// 说明
        /// </summary>
        public string remark { get; set; }

    }
}
