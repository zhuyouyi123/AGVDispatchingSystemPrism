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
    /// 充电站配置表（表 agvchargeinfo）：登记地图上的充电站点，
    /// 电量低时调度按 maptype/areatype 就近把车派往 isenable=true 的充电站。
    /// </summary>
    [Table("agvchargeinfo")]
    public class AgvChargeInfo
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
        /// 地图类型
        /// </summary>
        public int maptype { get; set; }
        /// <summary>
        /// 区域类型
        /// </summary>
        public int areatype { get; set; }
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
