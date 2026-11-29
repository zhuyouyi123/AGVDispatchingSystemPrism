using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    [Table("sysconfigurationinfo")]
    public class SysConfigurationInfo
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int id { get; set; }
        /// <summary>
        /// 变量名
        /// </summary>
        public string parameterkey { get; set; }
        /// <summary>
        /// 对应值
        /// </summary>
        public string parametervalue1 { get; set; }
        public bool parametervalue2 { get; set; }
        public int parametervalue3 { get; set; }
        public double parametervalue4 { get; set; }
        public float parametervalue5 { get; set; }
    }
}
