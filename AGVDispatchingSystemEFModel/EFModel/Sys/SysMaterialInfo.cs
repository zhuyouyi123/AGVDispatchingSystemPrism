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
    /// 物料类型字典表（表 sysmaterialinfo）：维护物料类型编码与名称。
    /// sysmaterialtype 为字符串编码（被 AgvLocationInfo.sysmaterialtype、TaskMaterialInfo 引用），
    /// materialtype 为对应的整型编码（对应 MaterialTypeEnum），名称用于界面展示。
    /// </summary>
    [Table("sysmaterialinfo")]
    public class SysMaterialInfo
    {

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        /// <summary>
        /// 用户id
        /// </summary>
        public int id { get; set; }
        /// <summary>
        /// 物料类型编码（字符串形式）
        /// </summary>
        public string sysmaterialtype { get; set; }
        /// <summary>
        /// 物料名称
        /// </summary>
        public string sysmaterialname { get; set; }
        /// <summary>
        /// 物料类型int
        /// </summary>
        public int materialtype { get; set; }
        /// <summary>
        /// 备注
        /// </summary>
        public string remark { get; set; }

    }
}
