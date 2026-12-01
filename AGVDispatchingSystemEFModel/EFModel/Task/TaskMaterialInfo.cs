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
    /// 物料信息表
    /// </summary>
    [Table("taskmaterialinfo")]
    public class TaskMaterialInfo
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int id { get; set; }
        /// <summary>
        /// 基膜卷物料批次
        /// </summary>
        public string code { get; set; }
        /// <summary>
        /// 物料类型
        /// </summary>
        public string sysmaterialtype { get; set; }
        /// <summary>
        /// 系统物料类型
        /// </summary>
        public int materialtype { get; set; }   
        /// <summary>
        /// 缓存架表id：关联 AgvLocationInfo.id，表示该物料当前放在哪个库位/缓存架
        /// </summary>
        public int agvlocationinfoid { get; set; }
        /// <summary>
        /// 创建时间，默认取当前系统时间（格式 yyyyMMddHHmmssfff）
        /// </summary>
        public string createtime { get; set; } = StringProcess.NowTime;
        /// <summary>
        /// 是否报警-true
        /// </summary>
        public bool isRob { get; set; }
        /// <summary>
        /// 产线
        /// </summary>
        public string productionLine { get; set; }
        /// <summary>
        /// 产品型号
        /// </summary>
        public string productModel { get; set; }
        /// <summary>
        /// 产品规格
        /// </summary>
        public string productStandard { get; set; }
        /// <summary>
        /// 订单数量
        /// </summary>
        public int orderQuantity { get; set; }
        /// <summary>
        /// 已完成数量
        /// </summary>
        public int finishQuantity { get; set; }
        /// <summary>
        /// 剩余数量
        /// </summary>
        public int residueQuantity { get; set; }
        /// <summary>
        /// 任务状态
        /// </summary>
        public int taskStatus { get; set; }
        /// <summary>
        /// 是否置顶
        /// </summary>
        public bool isTop { get; set; }
        /// <summary>
        /// 置顶时间
        /// </summary>
        public string isTopTime { get; set; }
    }
}
