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
        public string devid_bind { get; set; }

     
        /// <summary>
        /// 动作站点-满料
        /// </summary>
        public int station { get; set; }

        /// <summary>
        /// 动作站点-炭化车间-人工下料点1
        /// </summary>
        public int station1 { get; set; }

        /// <summary>
        /// 动作站点-炭化车间-人工下料点2
        /// </summary>
        public int station2 { get; set; }

        /// <summary>
        /// 动作站点-炭化车间-人工下料点3
        /// </summary>
        public int station3 { get; set; }

        /// <summary>
        /// 动作站点-炭化车间-人工下料点4
        /// </summary>
        public int station4 { get; set; }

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
        /// 点位汇总
        /// </summary>
        public string points { get; set; }

        /// <summary>
        /// 点位数量
        /// </summary>
        public int pointscount { get; set; }

        /// <summary>
        /// 是否启用
        /// </summary>
        public bool isenable { get; set; } = true;

        /// <summary>
        /// 时间
        /// </summary>
        public string time { get; set; }

        /// <summary>
        /// 说明
        /// </summary>
        public string remark { get; set; }

        /// <summary>
        /// 提示
        /// </summary>
        public string msg { get; set; }
    }
}