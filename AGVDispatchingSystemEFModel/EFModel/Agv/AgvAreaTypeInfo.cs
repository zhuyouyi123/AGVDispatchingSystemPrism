using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    [Table("agvareatypeinfo")]
    public class AgvAreaTypeInfo
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int id { get; set; }
        /// <summary>
        /// 区域编号
        /// </summary>
        public int areatype { get; set; }
        /// <summary>
        /// 所属地图
        /// </summary>
        public int maptype { get; set; }
        /// <summary>
        /// 任务类型-上料、满料
        /// </summary>
        public int tasktype1 { get; set; }
        /// <summary>
        /// 任务类型2-下料、空轴
        /// </summary>
        public int tasktype2 { get; set; }
        /// <summary>
        /// 任务类型3-空满交替
        /// </summary>
        public int tasktype3 { get; set; }
        /// <summary>
        /// 任务类型4
        /// </summary>
        public int tasktype4 { get; set; }
        /// <summary>
        /// 任务类型5
        /// </summary>
        public int tasktype5 { get; set; }
        /// <summary>
        /// 任务类型6
        /// </summary>
        public int tasktype6 { get; set; }
        /// <summary>
        /// 任务类型6-MES主机下料口等待换空轴
        /// </summary>
        public int tasktype7 { get; set; }
        /// <summary>
        /// 区域1
        /// </summary>
        public int areatype1 { get; set; }
        /// <summary>
        /// 区域2
        /// </summary>
        public int areatype2 { get; set; }
        /// <summary>
        /// 区域3
        /// </summary>
        public int areatype3 { get; set; }
        /// <summary>
        /// 区域4
        /// </summary>
        public int areatype4 { get; set; }
        /// <summary>
        /// 区域5
        /// </summary>
        public int areatype5 { get; set; }
        /// <summary>
        /// 区域6
        /// </summary>
        public int areatype6 { get; set; }
        /// <summary>
        /// 预留类型字段
        /// </summary>
        public int reservetype01 { get; set; }
        /// <summary>
        /// 预留类型字段
        /// </summary>
        public int reservetype02 { get; set; }
        /// <summary>
        /// 自动刷新类型
        /// </summary>
        public int automatictype { get; set; }
        /// <summary>
        /// 自动刷新类型2
        /// </summary>
     
        public string remark { get; set; }


    }
}
