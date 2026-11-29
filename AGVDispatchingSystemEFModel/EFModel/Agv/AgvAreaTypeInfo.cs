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
        /// 取满放满
        /// </summary>
        public int tasktype1 { get; set; }
        /// <summary>
        /// 取空放空
        /// </summary>
        public int tasktype2 { get; set; }
        /// <summary>
        /// 取满取空
        /// </summary>
        public int tasktype3 { get; set; }
        /// <summary>
        /// 放满放空
        /// </summary>
        public int tasktype4 { get; set; }
        /// <summary>
        /// 取空取满
        /// </summary>
        public int tasktype5 { get; set; }
        /// <summary>
        /// 放空放满
        /// </summary>
        public int tasktype6 { get; set; }
        /// <summary>
        /// 取满放满
        /// </summary>
        public int areatype1 { get; set; }
        /// <summary>
        /// 取空放空
        /// </summary>
        public int areatype2 { get; set; }
        /// <summary>
        /// 取满取空
        /// </summary>
        public int areatype3 { get; set; }
        /// <summary>
        /// 放满放空
        /// </summary>
        public int areatype4 { get; set; }
        /// <summary>
        /// 取空取满
        /// </summary>
        public int areatype5 { get; set; }
        /// <summary>
        /// 放空放满
        /// </summary>
        public int areatype6 { get; set; }
        /// <summary>
        /// 自动刷新类型
        /// </summary>
        public int automatictype { get; set; }
        /// <summary>
        /// 请求来源
        /// </summary>
        public int reqsource { get; set; }
        /// <summary>
        /// 库区
        /// </summary>
        public int warehouse { get; set; }
        /// <summary>
        /// 注释
        /// </summary>
        public string remark { get; set; }


    }
}
