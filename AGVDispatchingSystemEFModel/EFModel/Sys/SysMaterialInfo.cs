using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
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
        /// 物料类型
        /// </summary>
        public string sysmaterialtype { get; set; }
        /// <summary>
        /// 物料名称
        /// </summary>
        public string sysmaterialname { get; set; }
        /// <summary>
        /// 系统设定物料类型
        /// </summary>
        public int materialtype { get; set; }
        /// <summary>
        /// 备注
        /// </summary>
        public string remark { get; set; }

    }
}
