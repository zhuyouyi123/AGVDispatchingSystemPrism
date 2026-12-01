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
    /// 接口地址表（表 sysaddressinfo）：登记与外部系统（WMS/MES/PDA 等）通讯的接口 URL。
    /// addresstype 对应 InterfaceEnum（日志上传、申请进入、取放货完成、请求 WMS 入库口等），
    /// 程序按类型取出 isenable=true 的地址发起 HTTP 调用。
    /// </summary>
    [Table("sysaddressinfo")]
    public class SysAddressInfo
    {
        /// <summary>
        /// 自增主键
        /// </summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int id { get; set; }
        /// <summary>
        /// 接口类型：取值对应 InterfaceEnum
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
