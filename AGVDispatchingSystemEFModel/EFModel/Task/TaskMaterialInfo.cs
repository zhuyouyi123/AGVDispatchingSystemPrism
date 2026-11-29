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
        /// 托盘号
        /// </summary>
        public string trayno { get; set; }
        /// <summary>
        ///批次号
        /// </summary>
        public string code { get; set; }
        /// <summary>
        /// 物料类型
        /// </summary>
        public string sysmaterialtype { get; set; }
        public string workorder { get; set; }
        public string workunit { get; set; }
        public string polarity { get; set; }
        public string materialnum { get; set; }
        public string producttype { get; set; }
        public string workline { get; set; }
        public string quantity { get; set; }
        public string nondefective { get; set; }
        public string ng { get; set; }
        public string starttime { get; set; }
        public string overtime { get; set; }
        public string user { get; set; }
        public string failuredate { get; set; }
        public string back01 { get; set; }
        public string back02 { get; set; }
        public string back03 { get; set; }
        public string back04 { get; set; }
        public string back05 { get; set; }
        /// <summary>
        /// 缓存架表id
        /// </summary>
        public int agvlocationinfoid { get; set; }
        /// <summary>
        /// 创建时间
        /// </summary>
        public string createtime { get; set; } = StringProcess.NowTime;

    }
}
