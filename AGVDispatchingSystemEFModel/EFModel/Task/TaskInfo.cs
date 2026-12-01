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
    /// 任务主表（表 taskinfo）：调度系统当前的"活动任务"，任务完成归档后会转存到 TaskHisInfo。
    /// 一条任务 = 从 stationget（取料点）经 stationgetput（中转/取放点，可为 0）到 stationput（放料点）；
    /// bindtaskid 指向与之绑定的后续任务；taskstate 对应 TaskStateEnum，isissued 表示是否已下发到车，
    /// agvdevid 为执行该任务的车号，priority 为优先级（值越大越优先）。
    /// </summary>
    [Table("taskinfo")]
    public class TaskInfo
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
        /// 绑定后续的任务号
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
        /// 取放料点站点(中途点) - ★新增点位★
        /// </summary>
        public int stationgetput { get; set; }

        /// <summary>
        /// 物料数量
        /// </summary>
        public int materialcount { get; set; }
        /// <summary>
        /// 左辊道托盘数量
        /// </summary>
        public int leftnum { get; set; }
        /// <summary>
        /// 右辊道托盘数量
        /// </summary>
        public int rightnum { get; set; }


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
        /// 任务状态：取值对应 TaskStateEnum（0 等待中 / 1 执行中 / 2 取料完成 / 3 任务完成 / 99 放弃）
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
        /// 取料完成时间
        /// </summary>
        public string completetime { get; set; }

        /// <summary>
        /// 结束时间
        /// </summary>
        public string finishtime { get; set; }

        /// <summary>
        /// 是否可以下发（true 已下发 / false 待下发）
        /// </summary>
        public bool isissued { get; set; }

        /// <summary>
        /// 说明
        /// </summary>
        public string remark { get; set; }

        /// <summary>
        /// 浅拷贝任务：只复制任务"定义"相关字段（任务号/类型/起终点/设备/创建时间/备注），
        /// 不复制状态、执行车、各时间点等运行期字段——用于把一条任务模板另存为新任务，
        /// 新任务的 taskstate 默认为 0（等待中）、agvdevid 默认为 0（未分配车）。
        /// </summary>
        /// <returns>新建的任务对象（未写入数据库，需调用方 Insert）</returns>
        public TaskInfo Clone()
        {
            TaskInfo taskInfo = new TaskInfo()
            {
                taskid = this.taskid,
                actiontype = this.actiontype,
                tasktype = this.tasktype,
                tasktype1 = this.tasktype1,
                maptype = this.maptype,
                areatype = this.areatype,
                stationget = this.stationget,
                stationgetput = this.stationgetput,//新增点位
                stationput = this.stationput,
                devidget = this.devidget,
                devidgetput = this.devidgetput,
                devidput = this.devidput,
                devid = this.devid,
                createtime = this.createtime,
                remark = this.remark,
            };
            return taskInfo;
        }

        /// <summary>
        /// 转换为历史任务对象：把当前任务的全部字段（含状态、执行车、各时间点）搬到 TaskHisInfo，
        /// 任务完成后调用，随后通常与"从 TaskInfo 删除该行"一起放入同一个事务，实现"归档 + 清理"。
        /// 注意 isplug（插拔轴）在历史表中未被赋值。
        /// </summary>
        /// <returns>对应的历史任务对象（未写入数据库，需调用方 Insert）</returns>
        public TaskHisInfo GetHisTaskInfo()
        {
            TaskHisInfo hisTaskInfo = new TaskHisInfo()
            {
                taskid = this.taskid,
                bindtaskid = this.bindtaskid,
                automatictype = this.automatictype,
                actiontype = this.actiontype,
                tasktype = this.tasktype,
                tasktype1 = this.tasktype1,
                maptype = this.maptype,
                areatype = this.areatype,
                stationget = this.stationget,
                stationgetput = this.stationgetput,//新增点位
                stationput = this.stationput,
                devidget = this.devidget,
                devidgetput = this.devidgetput,
                devidput = this.devidput,
                taskstate = this.taskstate,
                agvdevid = this.agvdevid,
                devid = this.devid,
                code = this.code,
                //isplug=this.isplug,
                priority = this.priority,
                createtime = this.createtime,
                implementtime = this.implementtime,
                completetime = this.completetime,
                finishtime = this.finishtime,
                isissued = this.isissued,
                remark = this.remark,
            };
            return hisTaskInfo;
        }
    }
}