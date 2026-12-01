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
    /// AGV 车辆配置表（表 agvinfo）：调度系统里每台车一条记录。
    /// devid 为车号（调度内部唯一编号），agvip/端口等构成与车体通讯的三套 API 地址（控制、导航、其他），
    /// agvtype 决定用哪种 AGV 车型逻辑（对应 AGVTypeEnum），maptype/areatype 表示车所属地图与作业区域。
    /// </summary>
    [Table("agvinfo")]
    public class AgvInfo
    {
        /// <summary>
        /// 自增主键
        /// </summary>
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
        /// AGV类型：取值对应 AGVTypeEnum（辊筒/举升/牵引/地牛/堆垛…）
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
        /// 是否启用
        /// </summary>
        public bool isenable { get; set; } = true;
        /// <summary>
        /// 备注
        /// </summary>
        public string remark { get; set; }

    }
}
