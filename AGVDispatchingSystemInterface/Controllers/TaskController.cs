using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemInterface.EFModel;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Threading.Tasks;
using System.Web.Http;
using System.Web.Http.Results;
using System.ComponentModel;
using System.Text;
using System.Collections;

namespace AGVDispatchingSystemInterface.Controllers
{
    /// <summary>
    /// 任务接口：对外（WMS/上层系统）提供任务下发入口，请求体为 JSON，返回统一体 ResultClass。
    /// 接口按方法名规划路由（见 WebApiConfig），调用地址形如 /api/Task/WirteTask。
    /// </summary>
    public class TaskController : ApiController
    {
        /// <summary>
        ///wms发任务
        /// </summary>
        /// <param name="obj">请求体：JSON 反序列化后按 TaskClass 解析（taskid/devidget/devidgetput/devidput/tasktype/leftnum/rightnum/reqtime）</param>
        /// <returns>JSON 字符串包在 HttpResponseMessage 中：{code:是否成功, msg:失败原因}；HTTP 状态恒为 200，靠 code 判断业务结果</returns>
        [HttpPost]
        public HttpResponseMessage WirteTask([FromBody] object obj)
        {
            // 以字符串作为锁对象做接口级串行化：同名任务并发请求时避免重复建单（注意锁的是字符串字面量的驻留实例）
            string lockname = "WirteTask";
            lock (lockname)
            {
                // 原始请求体先转成字符串，既用于反序列化也用于记录出入参日志
                string value = $"{obj}";
                ResultClass resultClass = new ResultClass();
                resultClass.code = WirteTaskMsg(value, out string result);
                resultClass.msg = result;
                string msg = JsonConvert.SerializeObject(resultClass);
                GlobalValues.GetData().Push($"接口名【{lockname}】请求参数【{value}】;返回参数【{msg}】");
                return new HttpResponseMessage { Content = new StringContent(msg, System.Text.Encoding.UTF8, "application/json") };
            }
        }
        /// <summary>
        /// 建单核心逻辑：按 tasktype 决定生成什么任务，成功写入 TaskInfo 返回 true。
        /// 若同 taskid 在活动任务表或任务日志表中已存在，则判定为重复请求，直接返回失败。
        /// 部分任务类型（201 空托、101 原丝满托、301 退料空托）依赖前序任务仍在执行，需根据前序任务回填执行车。
        /// </summary>
        /// <param name="value">请求体 JSON 字符串</param>
        /// <param name="result">输出参数：失败原因（成功时为 null）</param>
        /// <returns>true 任务已创建；false 创建失败（含重复请求、前序任务缺失、入库异常）</returns>
        private bool WirteTaskMsg(string value, out string result)
        {
            bool b = false;
            result = null;
            try
            {
                TaskClass taskGwms = JsonConvert.DeserializeObject<TaskClass>(value);
                // 双重判重：活动任务里没有、任务日志里也没有，才允许新建
                var taskOld = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.taskid == taskGwms.taskid);
                var tasklogOld = GlobalValues.GetData().FirstOrDefault<TaskLogInfo>(x => x.taskid == taskGwms.taskid);

                if (taskOld == null && tasklogOld == null)
                {
                    TaskInfo taskInfoNew = new TaskInfo() { };
                    //200-室外满托：独立任务，直接建单，不需要前序任务
                    if (taskGwms.tasktype == 200)
                    {
                        taskInfoNew.taskid = taskGwms.taskid;
                        taskInfoNew.devid = taskGwms.devidget;
                        taskInfoNew.devidget = taskGwms.devidget;//起点， 
                        taskInfoNew.devidput = taskGwms.devidput;//终点，
                        taskInfoNew.tasktype = (int)TaskTypeEnum.out_mt;
                        taskInfoNew.actiontype = (int)ActionTypeEnum.Action10;
                        taskInfoNew.leftnum = taskGwms.leftnum;
                        taskInfoNew.rightnum = taskGwms.rightnum;
                        taskInfoNew.createtime = taskGwms.reqtime;
                        b = GlobalValues.GetData().Insert(taskInfoNew);
                    }
                    //201-室外空托：必须存在"同一设备外出、仍在执行、已分配车"的 200 满托任务，把该车号继承给空托任务，保证同一台车往返
                    else if (taskGwms.tasktype == (int)TaskTypeEnum.out_kt)
                    {
                        var task_MT = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.devidput == taskGwms.devidget
                                    && x.taskstate >= (int)TaskStatusEnum.Serving && x.agvdevid != 0 && x.tasktype == (int)TaskTypeEnum.out_mt);
                        if (task_MT != null)
                        {
                            taskInfoNew.agvdevid = task_MT.agvdevid;//20260630

                            taskInfoNew.taskid = taskGwms.taskid;
                            taskInfoNew.devid = taskGwms.devidget;
                            taskInfoNew.devidget = taskGwms.devidget;//起点， 
                            taskInfoNew.devidput = taskGwms.devidput;//终点，
                            taskInfoNew.tasktype = (int)TaskTypeEnum.out_kt;
                            taskInfoNew.actiontype = (int)ActionTypeEnum.Action9;
                            taskInfoNew.leftnum = taskGwms.leftnum;
                            taskInfoNew.rightnum = taskGwms.rightnum;
                            taskInfoNew.createtime = taskGwms.reqtime;
                            b = GlobalValues.GetData().Insert(taskInfoNew);
                        }
                        else
                        {
                            result = $"室外空托任务,创建失败";
                            return b;
                        }
                    }
                    //101-原丝满托：需存在仍在执行的 100（缓存架空托_到_原丝机台）任务，继承其执行车
                    else if (taskGwms.tasktype == (int)TaskTypeEnum.task101)
                    {
                        var task_KT = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.devidput == taskGwms.devidget
                                    && x.taskstate >= (int)TaskStatusEnum.Serving && x.agvdevid != 0 && x.tasktype == (int)TaskTypeEnum.task100);
                        if (task_KT != null)
                        {
                            taskInfoNew.agvdevid = task_KT.agvdevid;//20260630
                            taskInfoNew.taskid = taskGwms.taskid;
                            taskInfoNew.devid = taskGwms.devidget;
                            taskInfoNew.devidget = taskGwms.devidget;//起点， 
                            taskInfoNew.devidput = taskGwms.devidput;//终点，
                            taskInfoNew.tasktype = (int)TaskTypeEnum.task101;
                            taskInfoNew.actiontype = (int)ActionTypeEnum.Action7;
                            taskInfoNew.leftnum = taskGwms.leftnum;
                            taskInfoNew.rightnum = taskGwms.rightnum;
                            taskInfoNew.createtime = taskGwms.reqtime;
                            taskInfoNew.priority = 3;
                            b = GlobalValues.GetData().Insert(taskInfoNew);
                        }
                        else
                        {
                            result = $"原丝满托任务,创建失败";
                            return b;
                        }
                    }
                    //301-退料空托盘入库：需存在仍在执行的 300（不合格满托出库）任务，继承其执行车
                    else if (taskGwms.tasktype == (int)TaskTypeEnum.task301)
                    {
                        var task_KT = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.devidput == taskGwms.devidget
                                    && x.taskstate >= (int)TaskStatusEnum.Serving && x.agvdevid != 0 && x.tasktype == (int)TaskTypeEnum.task300);
                        if (task_KT != null)
                        {
                            taskInfoNew.agvdevid = task_KT.agvdevid;//20260630
                            taskInfoNew.taskid = taskGwms.taskid;
                            taskInfoNew.devid = taskGwms.devidget;
                            taskInfoNew.devidget = taskGwms.devidget;//起点， 
                            taskInfoNew.devidput = taskGwms.devidput;//终点，
                            taskInfoNew.tasktype = (int)TaskTypeEnum.task301;
                            taskInfoNew.actiontype = (int)ActionTypeEnum.Action7;
                            taskInfoNew.leftnum = taskGwms.leftnum;
                            taskInfoNew.rightnum = taskGwms.rightnum;
                            taskInfoNew.createtime = taskGwms.reqtime;
                            taskInfoNew.priority = 3;
                            b = GlobalValues.GetData().Insert(taskInfoNew);
                        }
                        else
                        {
                            result = $"退料空托盘入库任务,创建失败";
                            return b;
                        }
                    }
                    // 其它任务类型：按上层传入的 tasktype 原样建单，动作类型固定取 Action7（满料站点搬运）
                    else
                    {
                        taskInfoNew.taskid = taskGwms.taskid;
                        taskInfoNew.devid = taskGwms.devidget;
                        taskInfoNew.devidget = taskGwms.devidget;//起点， 
                        taskInfoNew.devidput = taskGwms.devidput;//终点，
                        taskInfoNew.tasktype = taskGwms.tasktype;
                        taskInfoNew.actiontype = (int)ActionTypeEnum.Action7;
                        taskInfoNew.leftnum = taskGwms.leftnum;
                        taskInfoNew.rightnum = taskGwms.rightnum;
                        taskInfoNew.createtime = taskGwms.reqtime;
                        b = GlobalValues.GetData().Insert(taskInfoNew);
                    }
                    if (!b)
                    {
                        result = $"任务创建失败";
                        return b ;
                    }
                }
                else
                {
                    result = $"此任务已存在 或 已被执行完成";
                    return b;
                }
            }
            catch (Exception ex)
            {
                result = ex.Message;
            }
            return b;
        }
    }
}