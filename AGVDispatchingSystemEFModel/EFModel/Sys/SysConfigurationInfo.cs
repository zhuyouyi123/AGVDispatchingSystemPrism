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
    /// 系统参数配置表（表 sysconfigurationinfo）：以"键—值"方式保存运行参数（如超时时间、开关项等）。
    /// parameterkey 为参数名，值按类型分列存放在 parametervalue1~5（字符串/布尔/整型/双精度/单精度），
    /// 读取时按参数类型取对应列，避免频繁改代码发版。
    /// </summary>
    [Table("sysconfigurationinfo")]
    public class SysConfigurationInfo
    {
        /// <summary>
        /// 自增主键
        /// </summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int id { get; set; }
        /// <summary>
        /// 变量名
        /// </summary>
        public string parameterkey { get; set; }
        /// <summary>
        /// 对应值（字符串）
        /// </summary>
        public string parametervalue1 { get; set; }
        /// <summary>
        /// 对应值（布尔）
        /// </summary>
        public bool parametervalue2 { get; set; }
        /// <summary>
        /// 对应值（整型）
        /// </summary>
        public int parametervalue3 { get; set; }
        /// <summary>
        /// 对应值（双精度浮点）
        /// </summary>
        public double parametervalue4 { get; set; }
        /// <summary>
        /// 对应值（单精度浮点）
        /// </summary>
        public float parametervalue5 { get; set; }
    }
}
