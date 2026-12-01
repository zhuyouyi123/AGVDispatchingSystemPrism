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
    /// 任务日志表（表 taskloginfo）：记录任务各关键节点的"是否已发生 + 发生时间 + 是否已上报上层"。
    /// 取料完成、放料完成、删除三类节点各占一组字段，isxxx 表示业务动作已发生，isxxxup 表示该节点信息已上传给上层系统，
    /// 以此保证断网重连后可以补报，不会重复上报。
    /// </summary>
    [Table("taskloginfo")]
    public class TaskLogInfo
    {
        /// <summary>
        /// 自增主键
        /// </summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int id { get; set; }
        /// <summary>
        /// 任务列表的id 唯一标识
        /// </summary>
        public string taskid { get; set; }
        /// <summary>
        /// 动作类型
        /// </summary>
        public int actiontype { get; set; }
        /// <summary>
        /// 取料点
        /// </summary>
        public string devidget { get; set; }
        /// <summary>
        /// 放料点
        /// </summary>
        public string devidput { get; set; }
        /// <summary>
        /// 设备编号
        /// </summary>
        public string devid { get; set; }
        /// <summary>
        /// AGV编号
        /// </summary>
        public int agvdevid { get; set; }
        /// <summary>
        /// 是否取料完成
        /// </summary>
        public bool ispickcomplete { get; set; }
        /// <summary>
        /// 取料完成时间
        /// </summary>
        public string ispickcompletetime { get; set; }
        /// <summary>
        /// 取料完成上传信息
        /// </summary>
        public bool ispickup { get; set; }
        /// <summary>
        /// 取料完成上传信息时间
        /// </summary>
        public string ispickuptime { get; set; }
        /// <summary>
        /// 是否放料完成
        /// </summary>
        public bool isputcomplete { get; set; }
        /// <summary>
        /// 放料完成时间
        /// </summary>
        public string isputcompletetime { get; set; }
        /// <summary>
        /// 放料完成上传信息
        /// </summary>
        public bool isputup { get; set; }
        /// <summary>
        /// 放料完成上传信息时间
        /// </summary>
        public string isputuptime { get; set; }
        /// <summary>
        /// 是否删除
        /// </summary>
        public bool isdelete { get; set; }
        /// <summary>
        /// 删除时间
        /// </summary>
        public string isdeletetime { get; set; }
        /// <summary>
        /// 删除信息上传
        /// </summary>
        public bool isdeleteup { get; set; }
        /// <summary>
        /// 删除信息上传时间
        /// </summary>
        public string isdeleteuptime { get; set; }
    }
}
