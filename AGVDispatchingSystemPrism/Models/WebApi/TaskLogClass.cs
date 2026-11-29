using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Properties;
using S7.Net.Types;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    public class TaskLogClass
    {
        /// <summary>
        /// 任务号
        /// </summary>
        public string taskid { get; set; }
        /// <summary>
        /// 任务状态
        /// </summary>
        public int taskstate { get; set; }
    }

    public class RequestInOutClass
    {
        /// <summary>
        /// 任务号
        /// </summary>
        public string taskid { get; set; }
        /// <summary>
        /// 请求来源
        /// </summary>
        public int floor { get; set; }
        /// <summary>
        /// 库区
        /// </summary>
        public int yinyang { get; set; }
        /// <summary>
        /// 出入库
        /// </summary>
        public int inout { get; set; }
        /// <summary>
        /// 物料编码
        /// </summary>
        public string materialtype { get; set; }
        /// <summary>
        /// 物料描述
        /// </summary>
        public string materialname { get; set; }
        /// <summary>
        /// 托盘号
        /// </summary>
        public string traynumber { get; set; }
        /// <summary>
        /// 物料信息集合
        /// </summary>
        public List<MaterialInfo> data { get; set; }=new List<MaterialInfo>();
        public string define1 { get; set; }
        public string define2 { get; set; }
        public string reqtime { get; set; } = StringProcess.NowTime;
    }

    public class MaterialInfo
    {
        public string workorder { get; set; }
        public string workunit { get; set; }
        public string materialLotCode { get; set; }
        public string polarity { get; set; }
        public string materialnum { get; set; }
        public string producttype { get; set; }
        public string workline { get; set; }
        public string quantity { get; set; }
        public string nondefective { get; set; }
        public string NG { get; set; }
        public string starttime { get; set; }
        public string overtime { get; set; }
        public string user { get; set; }
        public string failuredate { get; set; }
        public string back01 { get; set; }
        public string back02 { get; set; }
        public string back03 { get; set; }
        public string back04 { get; set; }
        public string back05 { get; set; }

    }


    public class DeleteTask
    {
        /// <summary>
        /// 任务号
        /// </summary>
        public string taskid { get; set; }
        public string define1 { get; set; }
        public string define2 { get; set; }
        public string reqtime { get; set; } = StringProcess.NowTime;

    }

    public class ApplyEnter
    {
        /// <summary>
        /// 输送线编号
        /// </summary>
        public string devid { get; set; }
        /// <summary>
        /// 任务号
        /// </summary>
        public string taskid { get; set; }
        /// <summary>
        /// 出入库
        /// </summary>
        public int inout { get; set; }
        public string define1 { get; set; }
        public string define2 { get; set; }
        public string reqtime { get; set; } = StringProcess.NowTime;
    }

        /// <summary>
        /// AGV-申请进入
        /// </summary>
        public class ApplyEnterClass
        {
            public string taskid { get; set; }
            public int taskstate { get; set; }
            public string reqtime { get; set; }
        }

        /// <summary>
        /// AGV-取放货完成
        /// </summary>
        public class TaskCompleteClass
        {
            public string taskid { get; set; }
            public int taskstate { get; set; }
            public string reqtime { get; set; }
        }
}
