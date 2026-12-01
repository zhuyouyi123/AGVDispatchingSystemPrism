using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    [Table("tasktypeinfo")]
    public class TaskTypeInfo
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int id { get; set; }
        /// <summary>
        /// 任务类型
        /// </summary>
        public int tasktype { get; set; }
        /// <summary>
        /// agv类型
        /// </summary>
        public int agvtype { get; set; }
        /// <summary>
        /// 取料点前置站点执行动作
        /// </summary>
        public string getforntaction { get; set; }
        /// <summary>
        /// 是否要到位
        /// </summary>
        public bool isplace1 { get; set; } = true;
        /// <summary>
        /// 取料站点执行动作
        /// </summary>
        public string gettargetaction { get; set; }
        /// <summary>
        /// 是否要到位
        /// </summary>
        public bool isplace2 { get; set; } = true;
        /// <summary>
        /// 取料点后置站点动作
        /// </summary>
        public string getrearaction { get; set; }
        /// <summary>
        /// 是否要到位
        /// </summary>
        public bool isplace3 { get; set; } = true;



        /// <summary>
        /// 室外agv满托中转站点执行动作
        /// </summary>
        public string putforntforntaction { get; set; }


        /// <summary>
        /// 放料点前置站点执行动作
        /// </summary>
        public string putforntaction { get; set; }
        /// <summary>
        /// 是否要到位
        /// </summary>
        public bool isplace4 { get; set; } = true;
        /// <summary>
        /// 放料站点执行动作
        /// </summary>
        public string puttargetaction { get; set; }
        /// <summary>
        /// 是否要到位
        /// </summary>
        public bool isplace5 { get; set; } = true;
        /// <summary>
        /// 放料点后置站点动作
        /// </summary>
        public string putrearaction { get; set; }
        /// <summary>
        /// 是否要到位
        /// </summary>
        public bool isplace6 { get; set; } = true;
        /// <summary>
        /// 说明
        /// </summary>
        public string remark { get; set; }

    }
}
