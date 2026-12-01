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
    /// 任务类型模板表（表 tasktypeinfo）：定义每种任务类型（tasktype）在取料、放料各站点上要执行哪些动作。
    /// 结构上把一次任务拆成六段：取料点前置站 / 取料站 / 取料点后置站 / 放料点前置站（含室外满托中转站）/ 放料站 / 放料点后置站，
    /// 每段对应一个动作串（值取自 AGVActionEnum）和一个是否需精确到位的开关（isplace1~isplace6）。
    /// 生成任务时把本表与具体站点合并，展开成 TaskActionDetailInfo 的逐步动作。
    /// agvtype 限制该任务类型允许由哪种车型执行（对应 AGVTypeEnum）。
    /// </summary>
    [Table("tasktypeinfo")]
    public class TaskTypeInfo
    {
        /// <summary>
        /// 自增主键
        /// </summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int id { get; set; }
        /// <summary>
        /// 任务类型：取值对应 TaskTypeEnum
        /// </summary>
        public int tasktype { get; set; }
        /// <summary>
        /// agv类型：允许执行该任务类型的车型，取值对应 AGVTypeEnum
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
