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
    /// 任务动作明细表（表 taskactiondetailinfo）：一个任务被拆成若干"到站 + 执行动作"的步骤。
    /// taskid 关联 TaskInfo.taskid，index 为执行顺序（同一任务内递增，调度按序推进），
    /// action 对应 AGVActionEnum，isplace 表示是否必须精确到位，iscomplete 标记该步是否已完成；
    /// height/frontheight 为举升高度与检测高度。任务完成与否最终由本表各步骤的完成情况汇总得出。
    /// </summary>
    [Table("taskactiondetailinfo")]
    public class TaskActionDetailInfo
    {
        /// <summary>
        /// 自增主键
        /// </summary>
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
        /// 动作方法：取值对应 AGVActionEnum（下降/上升/举升/检测/释放队列等）
        /// </summary>
        public int action { get; set; }
        /// <summary>
        /// 举升：该动作是否需要举升机构动作
        /// </summary>
        public bool lift { get; set; }
        /// <summary>
        /// 检测高度：执行动作前用于判断货架/货物实际高度的检测值
        /// </summary>
        public decimal frontheight { get; set; }
        /// <summary>
        /// 举升高度：执行举升动作的目标高度
        /// </summary>
        public decimal height { get; set; }
        /// <summary>
        /// 是否要到位：true 表示车辆到位后才执行本步动作
        /// </summary>
        public bool isplace { get; set; } = true;
        /// <summary>
        /// 是否完成：本步骤是否已执行结束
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
