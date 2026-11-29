using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    [Table("agvinfo")]
    public class AgvInfo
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
        /// 端口
        /// </summary>
        public int agvport { get; set; } = 502;
        /// <summary>
        /// 控制API 19205     
        /// </summary>
        public int controlapi { get; set; } = 19205;
        /// <summary>
        /// 导航API 19206
        /// </summary>
        public int navigationapi { get; set; } = 19206;
        /// <summary>
        /// 其他API 19210     20240910
        /// </summary>
        public int otherapi { get; set; } = 19210;
        /// <summary>
        /// AGV类型
        /// </summary>
        public int agvtype { get; set; }
        /// <summary>
        /// 所属地图
        /// </summary>
        public int maptype { get; set; }
        /// <summary>
        /// 所属区域
        /// </summary>
        public int areatype { get; set; }
        /// <summary>
        ///AGV弥补高度
        /// </summary>
        public int height { get; set; }
        /// <summary>
        /// AGV重量
        /// </summary>
        public decimal weight { get; set; }
        /// <summary>
        /// AGV最大偏移值
        /// </summary>
        public int maxdeviation { get; set; }
        /// <summary>
        /// AGV中心纠偏值
        /// </summary>
        public int middeviation { get; set; }
        /// <summary>
        /// 是否使用地图高度
        /// </summary>
        public bool ismapheight { get; set; }
        /// <summary>
        /// 是否启用
        /// </summary>
        public bool isenable { get; set; } = true;
        /// <summary>
        /// 备注
        /// </summary>
        public string remark { get; set; }

    }
}
