using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    [Table("taskactiondetailinfo")]
    public class TaskActionDetailInfo
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int id { get; set; }
        /// <summary>
        /// 执行顺序
        /// </summary>
        public int index { get; set; }
        /// <summary>
        /// 任务列表的id 唯一标识
        /// </summary>
        public string taskid { get; set; }
        /// <summary>
        /// 设备编号
        /// </summary>
        public string devid { get; set; }
        /// <summary>
        /// 站点
        /// </summary>
        public int station { get; set; }
        /// <summary>
        /// 动作方法
        /// </summary>
        public int action { get; set; }
        /// <summary>
        /// 举升
        /// </summary>
        public bool lift { get; set; }
        /// <summary>
        ///检测高度
        /// </summary>
        public decimal frontheight { get; set; }
        /// <summary>
        /// 举升高度
        /// </summary>
        public decimal height { get; set; }
        /// <summary>
        /// 是否要到位
        /// </summary>
        public bool isplace { get; set; } = true;
        /// <summary>
        /// 是否完成
        /// </summary>
        public bool iscomplete { get; set; }
        /// <summary>
        /// 完成时间
        /// </summary>
        public string completetime { get; set; }
        /// <summary>
        /// 创建时间
        /// </summary>
        public string createtime { get; set; }
    }
}
