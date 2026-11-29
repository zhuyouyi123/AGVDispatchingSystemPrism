using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    [Table("agvlocationinfo")]
    public class AgvLocationInfo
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
        /// 动作站点-满料
        /// </summary>
        public int fullstation { get; set; }
        /// <summary>
        /// 动作站点-空卷筒
        /// </summary>
        public int emptystation { get; set; }
        /// <summary>
        /// 所属区域
        /// </summary>
        public int areatype { get; set; }
        /// <summary>
        /// 物料类型
        /// </summary>
        public string sysmaterialtype { get; set; }
        /// <summary>
        /// 取料高度
        /// </summary>
        public decimal minheight { get; set; }
        /// <summary>
        /// 取完之后的高度
        /// </summary>
        public decimal maxheight { get; set; }
        /// <summary>
        /// 结束高度
        /// </summary>
        public decimal endheight { get; set; }
        /// <summary>
        /// 偏移
        /// </summary>
        public int deviation { get; set; }
        /// <summary>
        /// 宽度
        /// </summary>
        public int width { get; set; }
        /// <summary>
        /// 点位汇总
        /// </summary>
        public string points { get; set; }
        /// <summary>
        /// 点位数量
        /// </summary>
        public int pointscount { get; set; }
        /// <summary>
        /// 排序
        /// </summary>
        public int sort { get; set; }
        /// <summary>
        /// 是否启用
        /// </summary>
        public bool isenable { get; set; } = true;
        /// <summary>
        /// 是否开启三色灯
        /// </summary>
        public bool islight { get; set; } = true;
        /// <summary>
        /// 时间
        /// </summary>
        public string time { get; set; }
        /// <summary>
        /// 说明
        /// </summary>
        public string remark { get; set; }
    }
}
