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
    /// 历史任务表（表 taskhisinfo）：TaskInfo 中的任务完成/放弃后整体归档到此表，字段与 TaskInfo 一一对应。
    /// 保留完整的任务链路与各时间点（创建/开始/取料完成/结束），供历史任务查询与追溯；表中的数据不再参与调度。
    /// </summary>
    [Table("taskhisinfo")]
    public class TaskHisInfo
    {
        /// <summary>
        /// 自增主键
        /// </summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int id { get; set; }

        /// <summary>
        /// 任务号
        /// </summary>
        public string taskid { get; set; }

        /// <summary>
        /// 绑定任务号
        /// </summary>
        public string bindtaskid { get; set; }

        /// <summary>
        /// 自动刷新类型
        /// </summary>
        public int automatictype { get; set; }

        /// <summary>
        /// 动作类型
        /// </summary>
        public int actiontype { get; set; }

        /// <summary>
        /// 任务类型
        /// </summary>
        public int tasktype { get; set; }

        /// <summary>
        /// 任务类型
        /// </summary>
        public int tasktype1 { get; set; }

        /// <summary>
        /// 地图类型
        /// </summary>
        public int maptype { get; set; }

        /// <summary>
        /// 区域类型
        /// </summary>
        public int areatype { get; set; }

        /// <summary>
        /// 取料点站点
        /// </summary>
        public int stationget { get; set; }

        /// <summary>
        /// 人工放料点(机台等待位) - ★新增点位★
        /// </summary>
        public int stationgetput { get; set; }

        /// <summary>
        /// 放料点站点
        /// </summary>
        public int stationput { get; set; }

        /// <summary>
        /// 取料设备
        /// </summary>
        public string devidget { get; set; }

        /// <summary>
        /// 取放点
        /// </summary>
        public string devidgetput { get; set; }

        /// <summary>
        /// 放料设备
        /// </summary>
        public string devidput { get; set; }

        /// <summary>
        /// 任务状态
        /// </summary>
        public int taskstate { get; set; }

        /// <summary>
        /// 执行agv编号
        /// </summary>
        public int agvdevid { get; set; }

        /// <summary>
        /// 设备编号
        /// </summary>
        public string devid { get; set; }

        /// <summary>
        /// 条码
        /// </summary>
        public string code { get; set; }

        /// <summary>
        /// 插拔轴
        /// </summary>
        public bool isplug { get; set; }

        /// <summary>
        /// 优先级
        /// </summary>
        public int priority { get; set; }

        /// <summary>
        /// 创建时间
        /// </summary>
        public string createtime { get; set; }

        /// <summary>
        /// 执行时间
        /// </summary>
        public string implementtime { get; set; }

        /// <summary>
        /// 完成时间
        /// </summary>
        public string completetime { get; set; }

        /// <summary>
        /// 结束时间
        /// </summary>
        public string finishtime { get; set; }

        /// <summary>
        /// 下发
        /// </summary>
        public bool isissued { get; set; }

        /// <summary>
        /// 说明
        /// </summary>
        public string remark { get; set; }
    }
}