using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    [Table("sysuserinfo")]
    public class SysUserInfo
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int id { get; set; }
        /// <summary>
        /// 用户名
        /// </summary>
        public string username { get; set; }
        /// <summary>
        /// 密码
        /// </summary>
        public string password { get; set; }
        /// <summary>
        /// 卡号
        /// </summary>
        public string cardcode { get; set; }
        /// <summary>
        /// 权限id
        /// </summary>
        public int sysrollinfoid { get; set; }
        /// <summary>
        /// 用户最近一次登录时间
        /// </summary>
        public string logintime { get; set; }
        /// <summary>
        /// 用户最近一次登出时间
        /// </summary>
        public string signouttime { get; set; } = "";

    }
}
