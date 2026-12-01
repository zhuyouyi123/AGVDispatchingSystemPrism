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
    /// 任务接口
    /// </summary>
    public class TaskController : ApiController
    {
        /// <summary>
        ///wms发任务
        /// </summary>
        /// <param name="obj"></param>
        /// <returns></returns>
        [HttpPost]
        public HttpResponseMessage WirteTask([FromBody] object obj)
        {
            string lockname = "WirteTask";
            lock (lockname)
            {
                string value = $"{obj}";
                ResultClass resultClass = new ResultClass();
                resultClass.code = WirteTaskMsg(value, out string result);
                resultClass.msg = result;
                string msg = JsonConvert.SerializeObject(resultClass);
                GlobalValues.GetData().Push($"接口名【{lockname}】请求参数【{value}】;返回参数【{msg}】");
                return new HttpResponseMessage { Content = new StringContent(msg, System.Text.Encoding.UTF8, "application/json") };
            }
        }
        private bool WirteTaskMsg(string value, out string result)
        {
            bool b = false;
            result = null;
            try
            {
                TaskClass taskGwms = JsonConvert.DeserializeObject<TaskClass>(value);
                var taskOld = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.taskid == taskGwms.taskid);
                var tasklogOld = GlobalValues.GetData().FirstOrDefault<TaskLogInfo>(x => x.taskid == taskGwms.taskid);

                if (taskOld == null && tasklogOld == null)
                {
                    TaskInfo taskInfoNew = new TaskInfo() { };
                    //200-室外满托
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
                    //201-室外空托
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
                    //101-原丝满托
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
                    //301-退料空托盘入库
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