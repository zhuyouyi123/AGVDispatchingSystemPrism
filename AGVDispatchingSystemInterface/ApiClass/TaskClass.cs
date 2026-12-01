using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

namespace AGVDispatchingSystemInterface.EFModel
{
    /// <summary>
    /// 任务下发请求 DTO（TaskController.WirteTask 的入参映射）：
    /// 描述一条从 devidget（取货点）经 devidgetput（取放点，可为空）到 devidput（放货点）的搬运任务。
    /// </summary>
    public class TaskClass
    {
        /// <summary>
        /// 任务号，唯一
        /// </summary>
        public string taskid { get; set; }
        /// <summary>
        /// 任务优先级
        /// </summary>
        public int taskpriority { get; set; }
        /// <summary>
        /// 取货点
        /// </summary>
        public string devidget { get; set; }
        /// <summary>
        /// 取放点
        /// </summary>
        public string devidgetput { get; set; }
        /// <summary>
        /// 放货点
        /// </summary>
        public string devidput { get; set; }
        /// <summary>
        /// 任务类型
        /// </summary>
        public int tasktype { get; set; }
        /// <summary>
        /// 物料数量 / 托盘数量
        /// </summary>
        public int materialcount { get; set; }
        /// <summary>
        /// 请求时间
        /// </summary>
        public string reqtime { get; set; }
        /// <summary>
        /// 左数量
        /// </summary>
        public int leftnum { get; set; }
        /// <summary>
        /// 右数量
        /// </summary>
        public int rightnum { get; set; }


    }

    /// <summary>
    /// 【AGV任务生成】实体类：带 DataAnnotations 校验的新版任务下单 DTO，
    /// 可配合 InterfaceUseClass.Validate 在入库前统一做非空/长度/范围校验（室外车一次最多 6 托）。
    /// </summary>
    public class WirteTaskClass
    {
        /// <summary>
        /// 任务号（唯一）
        /// </summary>
        [Required(ErrorMessage = "任务号不能为空")]
        [MaxLength(50, ErrorMessage = "任务号长度不能超过50个字符")]
        public string taskid { get; set; } = string.Empty;

        /// <summary>
        /// 任务优先级
        /// </summary>
        [Range(0, int.MaxValue, ErrorMessage = "任务优先级必须为非负整数")]
        public int? taskpriority { get; set; }

        /// <summary>
        /// 取料点
        /// </summary>
        [Required(ErrorMessage = "取料点不能为空")]
        [MaxLength(50, ErrorMessage = "取料点长度不能超过50个字符")]
        public string devidget { get; set; } = string.Empty;

        /// <summary>
        /// 取放点
        /// </summary>
        [MaxLength(50, ErrorMessage = "取放点长度不能超过50个字符")]
        public string devidgetput { get; set; }

        /// <summary>
        /// 放料点
        /// </summary>
        [Required(ErrorMessage = "放料点不能为空")]
        [MaxLength(50, ErrorMessage = "放料点长度不能超过50个字符")]
        public string devidput { get; set; } = string.Empty;

        /// <summary>
        /// 任务类型
        /// </summary>
        [Required(ErrorMessage = "任务类型不能为空")]
        [Range(0, int.MaxValue, ErrorMessage = "任务类型必须为非负整数")]
        public int tasktype { get; set; }

        /// <summary>
        /// 物料数量 / 托盘数量（室外车最多 6 托）
        /// </summary>
        [Required(ErrorMessage = "物料数量不能为空")]
        [Range(1, 6, ErrorMessage = "物料数量/托盘数量必须为1-6的整数（室外车最多6托）")]
        public int materialcount { get; set; }

        /// <summary>
        /// 请求时间
        /// </summary>
        [Required(ErrorMessage = "请求时间不能为空")]
        [MaxLength(50, ErrorMessage = "请求时间长度不能超过50个字符")]
        public string reqtime { get; set; } = string.Empty;

    }

}