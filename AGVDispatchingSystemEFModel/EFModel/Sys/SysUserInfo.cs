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
    /// 用户表（表 sysuserinfo）：WPF 客户端与 PDA 的登录账号。
    /// password 保存的是 StringProcess.GetMD5String(用户名@密码) 的 MD5 小写串，不存明文；
    /// sysrollinfoid 关联 SysRollInfo 决定权限，cardcode 为 PDA 扫码登录用的卡号。
    /// </summary>
    [Table("sysuserinfo")]
    public class SysUserInfo
    {
        /// <summary>
        /// 自增主键
        /// </summary>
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
        /// 权限id：关联 SysRollInfo.id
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
