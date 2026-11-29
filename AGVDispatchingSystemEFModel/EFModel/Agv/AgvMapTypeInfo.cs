using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    [Table("agvmaptypeinfo")]
    public class AgvMapTypeInfo
    {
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
