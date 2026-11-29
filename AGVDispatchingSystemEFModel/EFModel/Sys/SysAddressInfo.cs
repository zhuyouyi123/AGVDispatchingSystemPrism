using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    [Table("sysaddressinfo")]
    public class SysAddressInfo
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int id { get; set; }
        /// <summary>
        /// 接口类型
        /// </summary>
        public int addresstype { get; set; }
        /// <summary>
        /// 接口地址
        /// </summary>
        public string address { get; set; }
        /// <summary>
        /// 是否启用
        /// </summary>
        public bool isenable { get; set; } = true;
        /// <summary>
        /// 备注
        /// </summary>
        public string remark { get; set; }
    }
}
