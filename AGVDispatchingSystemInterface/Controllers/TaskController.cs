using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemInterface.EFModel;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Http;

namespace AGVDispatchingSystemInterface.Controllers
{
    /// <summary>
    /// 任务接口
    /// </summary>
    public class TaskController : ApiController
    {
        /// <summary>
        ///出入库反馈
        /// </summary>
        /// <returns></returns>
        [HttpPost]
        public HttpResponseMessage OutTaskComplete([FromBody]object obj)
        {
            string lockname = "OutTaskComplete";
            lock (lockname)
            {
                string value = $"{obj}";
                ResultClass resultClass = new ResultClass();
                resultClass.code = OutTaskCompleteMsg(value, out string result);
                resultClass.msg = result;
                string msg = JsonConvert.SerializeObject(resultClass);
                GlobalValues.GetData().Push($"接口名：{lockname}；时间：{StringProcess.NowTime};请求参数：{value};返回参数：{msg}");
                return new HttpResponseMessage { Content = new StringContent(msg, System.Text.Encoding.UTF8, "application/json") };
            }
        }
        private bool OutTaskCompleteMsg(string value, out string result)
        {
            bool b = false;
            result = null;
            try
            {
                TaskClass taskClass = JsonConvert.DeserializeObject<TaskClass>(value);
                var taskinfo = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.taskid == taskClass.taskid);
                if (taskinfo == null)
                {
                    b = true;
                    result = $"未找到任务号：{taskClass.taskid}相关信息";
                    return b;
                }
                var areatypeinfo = GlobalValues.GetData().FirstOrDefault<AgvAreaTypeInfo>(x => x.areatype == taskinfo.areatype);
                if (areatypeinfo == null)
                {
                    b = false;
                    result = $"未找到任务号：{taskClass.taskid}所在区域相关信息";
                    return b;
                }
                taskinfo.devidget = taskClass.devid;
                taskinfo.devidput = taskinfo.devid;
                taskinfo.tasktype = areatypeinfo.tasktype2;
                b = GlobalValues.GetData().Update<TaskInfo>(taskinfo);
                if (!b)
                {
                    result = $"数据库更新失败！";
                }

            }
            catch (Exception ex)
            {
                result = ex.Message;
            }
            return b;
        }
        /// <summary>
        ///切叠叫料
        /// </summary>
        /// <returns></returns>
        [HttpPost]
        public HttpResponseMessage CallMaterial([FromBody] object obj)
        {
            string lockname = "CallMaterial";
            lock (lockname)
            {
                string value = $"{obj}";
                ResultClass resultClass = new ResultClass();
                resultClass.code = CallMaterialMsg(value, out string result);
                resultClass.msg = result;
                string msg = JsonConvert.SerializeObject(resultClass);
                GlobalValues.GetData().Push($"接口名：{lockname}；时间：{StringProcess.NowTime};请求参数：{value};返回参数：{msg}");
                return new HttpResponseMessage { Content = new StringContent(msg, System.Text.Encoding.UTF8, "application/json") };
            }
        }
        private bool CallMaterialMsg(string value, out string result)
        {
            bool b = false;
            result = null;
            return b;
        }
        /// <summary>
        ///获取备料任务
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public HttpResponseMessage ObtainTask()
        {
            string lockname = "ObtainTask";
            lock (lockname)
            {
                ResultClass resultClass = new ResultClass();
                resultClass.code = ObtainTaskMsg(out string result);
                resultClass.msg = result;
                string msg = JsonConvert.SerializeObject(resultClass);
                GlobalValues.GetData().Push($"接口名：{lockname}；时间：{StringProcess.NowTime};返回参数：{msg}");
                return new HttpResponseMessage { Content = new StringContent(msg, System.Text.Encoding.UTF8, "application/json") };
            }
        }
        private bool ObtainTaskMsg(out string result)
        {
            bool b = false;
            result = null;
            try
            {
                int automatictype = (int)AutomaticTypeEnum.Two;
                List<TaskMaterialClass> taskMaterialClasses = new List<TaskMaterialClass>();
                var taskinfos=GlobalValues.GetData().Query<TaskInfo>(x=>x.automatictype== automatictype && string.IsNullOrEmpty(x.code)&&x.tasktype==0);
                foreach (var taskinfo in taskinfos)
                {
                    var devid=GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x=>x.devid==taskinfo.devid);
                    if (devid == null||string.IsNullOrEmpty(devid.sysmaterialtype)) continue;
                    TaskMaterialClass taskMaterialClass = new TaskMaterialClass()
                    {
                        taskid=taskinfo.taskid,
                        sysmaterialtype=devid.sysmaterialtype,
                    };
                    taskMaterialClasses.Add(taskMaterialClass);
                }
                result=JsonConvert.SerializeObject(taskMaterialClasses);
                b = true;
            }
            catch (Exception ex)
            {
                result = ex.Message;
            }
            return b;
        }
        /// <summary>
        ///获取物料类型
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public HttpResponseMessage ObtainMaterialType()
        {
            string lockname = "ObtainMaterialType";
            lock (lockname)
            {
                ResultClass resultClass = new ResultClass();
                resultClass.code = ObtainMaterialTypeMsg(out string result);
                resultClass.msg = result;
                string msg = JsonConvert.SerializeObject(resultClass);
                GlobalValues.GetData().Push($"接口名：{lockname}；时间：{StringProcess.NowTime};请求参数：;返回参数：{msg}");
                return new HttpResponseMessage { Content = new StringContent(msg, System.Text.Encoding.UTF8, "application/json") };
            }
        }
        private bool ObtainMaterialTypeMsg(out string result)
        {
            bool b = false;
            result = null;
            try
            {
                var lists = GlobalValues.GetData().Query<SysMaterialInfo>();
                result = JsonConvert.SerializeObject(lists);
                b = true;
            }
            catch (Exception ex)
            {
                result = ex.Message;
            }
            return b;
        }
        /// <summary>
        ///AGV和人工提交任务绑定
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public HttpResponseMessage TaskBindMaterial(string taskid,string code, bool isapply, string sysmaterialtype)
        {
            string lockname = "TaskBindMaterial";
            lock (lockname)
            {
                ResultClass resultClass = new ResultClass();
                resultClass.code = TaskBindMaterialMsg(taskid, code, sysmaterialtype, isapply,out string result);
                resultClass.msg = result;
                string msg = JsonConvert.SerializeObject(resultClass);
                GlobalValues.GetData().Push($"接口名：{lockname}；时间：{StringProcess.NowTime};请求参数：{taskid}-{code}-{sysmaterialtype};返回参数：{msg}");
                return new HttpResponseMessage { Content = new StringContent(msg, System.Text.Encoding.UTF8, "application/json") };
            }
        }
        private bool TaskBindMaterialMsg(string taskid, string code,string sysmaterialtype,bool isapply, out string result)
        {
            bool b = false;
            result = null;
            try
            {
                var taskinfo = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.taskid==taskid);
                TaskMaterialInfo taskMaterialInfo =GlobalValues.GetData().FirstOrDefault<TaskMaterialInfo>(x=>x.code==code&&x.sysmaterialtype==sysmaterialtype);
                TaskMaterialInfo taskMaterialInfo1 = new TaskMaterialInfo()
                {
                    code = code,
                    sysmaterialtype = sysmaterialtype,
                    createtime = StringProcess.NowTime,
                };
                if (taskinfo==null)
                {
                    result = "任务不存请重新刷新！";
                }
                else
                {
                    taskinfo.code = code;
                    taskinfo.isapply = isapply;
                    if (taskMaterialInfo == null)
                    {
                        b = GlobalValues.GetData().UpdateAdd<TaskInfo, TaskMaterialInfo>(taskinfo, taskMaterialInfo1);
                    }
                    else
                    {
                        b = GlobalValues.GetData().Update<TaskInfo>(taskinfo);
                    }
                }
                if(!b)
                {
                    result = "更新数据失败！";
                }
            }
            catch (Exception ex)
            {
                result = ex.Message;
            }
            return b;
        }
        /// <summary>
        ///缓存架绑定信息
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public HttpResponseMessage TaskBindMaterialOne(string devid, string code)
        {
            string lockname = "TaskBindMaterialOne";
            lock (lockname)
            {
                ResultClass resultClass = new ResultClass();
                resultClass.code = TaskBindMaterialOneMsg(devid, code, out string result);
                resultClass.msg = result;
                string msg = JsonConvert.SerializeObject(resultClass);
                GlobalValues.GetData().Push($"接口名：{lockname}；时间：{StringProcess.NowTime};请求参数：{devid}-{code};返回参数：{msg}");
                return new HttpResponseMessage { Content = new StringContent(msg, System.Text.Encoding.UTF8, "application/json") };
            }
        }
        private bool TaskBindMaterialOneMsg(string devid, string code, out string result)
        {
            bool b = false;
            result = null;
            try
            {
                var agvlocationinfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == devid);
                if (agvlocationinfo == null)
                {
                    result = $"未找到缓存架编号：{devid}的信息！";
                    return b;
                }
                var tms = GlobalValues.GetData().Query<TaskMaterialInfo>(x => x.agvlocationinfoid == agvlocationinfo.id);
                b= GlobalValues.GetData().Delete<TaskMaterialInfo>(tms);
                if (b)
                {
                    string time = StringProcess.NowTime;
                    TaskMaterialInfo taskMaterialInfo = GlobalValues.GetData().FirstOrDefault<TaskMaterialInfo>(x => x.code == code);
                    if (taskMaterialInfo == null)
                    {
                        taskMaterialInfo = new TaskMaterialInfo()
                        {
                            code = code,
                            sysmaterialtype = agvlocationinfo.sysmaterialtype,
                            agvlocationinfoid = agvlocationinfo.id,
                            createtime = time,
                        };
                        b = GlobalValues.GetData().Insert<TaskMaterialInfo>(taskMaterialInfo);
                    }
                    else
                    {
                        taskMaterialInfo.sysmaterialtype = agvlocationinfo.sysmaterialtype;
                        taskMaterialInfo.agvlocationinfoid = agvlocationinfo.id;
                        b = GlobalValues.GetData().Update<TaskMaterialInfo>(taskMaterialInfo);
                    }
                }
                if(!b)
                {
                    result = $"更新数据信息失败！";
                    return b;
                }
            }
            catch (Exception ex)
            {
                result = ex.Message;
            }
            return b;
        }
        /// <summary>
        ///缓存架绑定空卷筒信息
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public HttpResponseMessage TaskBindMaterialTwo(string devid)
        {
            string lockname = "TaskBindMaterialTwo";
            lock (lockname)
            {
                ResultClass resultClass = new ResultClass();
                resultClass.code = TaskBindMaterialTwoMsg(devid, out string result);
                resultClass.msg = result;
                string msg = JsonConvert.SerializeObject(resultClass);
                GlobalValues.GetData().Push($"接口名：{lockname}；时间：{StringProcess.NowTime};请求参数：{devid};返回参数：{msg}");
                return new HttpResponseMessage { Content = new StringContent(msg, System.Text.Encoding.UTF8, "application/json") };
            }
        }
        private bool TaskBindMaterialTwoMsg(string devid, out string result)
        {
            bool b = false;
            result = null;
            try
            {
                var agvlocationinfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == devid);
                if (agvlocationinfo == null)
                {
                    result = $"未找到缓存架编号：{devid}的信息！";
                    return b;
                }
                var tms = GlobalValues.GetData().Query<TaskMaterialInfo>(x => x.agvlocationinfoid == agvlocationinfo.id);
                b = GlobalValues.GetData().Delete<TaskMaterialInfo>(tms);
                if (b)
                {
                    string time = StringProcess.NowTime;
                    var sysm = GlobalValues.GetData().FirstOrDefault<SysMaterialInfo>(x => x.materialtype == (int)MaterialTypeEnum.One);
                    if (sysm == null)
                    {
                        result = $"系统物料类型未配置：{(int)MaterialTypeEnum.One}信息！";
                        return b;
                    }
                    var taskMaterialInfo = new TaskMaterialInfo()
                    {
                        code = time,
                        sysmaterialtype = sysm.sysmaterialtype,
                        agvlocationinfoid = agvlocationinfo.id,
                        createtime = time,
                    };
                    b = GlobalValues.GetData().Insert<TaskMaterialInfo>(taskMaterialInfo);
                }
                if (!b)
                {
                    result = $"更新数据信息失败！";
                    return b;
                }
            }
            catch (Exception ex)
            {
                result = ex.Message;
            }
            return b;
        }
        /// <summary>
        ///缓存架解绑信息
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public HttpResponseMessage TaskUnBindMaterialOne(string devid)
        {
            string lockname = "TaskUnBindMaterialOne";
            lock (lockname)
            {
                ResultClass resultClass = new ResultClass();
                resultClass.code = TaskUnBindMaterialOneMsg(devid, out string result);
                resultClass.msg = result;
                string msg = JsonConvert.SerializeObject(resultClass);
                GlobalValues.GetData().Push($"接口名：{lockname}；时间：{StringProcess.NowTime};请求参数：{devid};返回参数：{msg}");
                return new HttpResponseMessage { Content = new StringContent(msg, System.Text.Encoding.UTF8, "application/json") };
            }
        }
        private bool TaskUnBindMaterialOneMsg(string devid,out string result)
        {
            bool b = false;
            result = null;
            try
            {
                var agvlocationinfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == devid);
                if (agvlocationinfo == null)
                {
                    result = $"未找到缓存架编号：{devid}的信息！";
                    return b;
                }
                var tms = GlobalValues.GetData().Query<TaskMaterialInfo>(x => x.agvlocationinfoid == agvlocationinfo.id);
                b = GlobalValues.GetData().Delete<TaskMaterialInfo>(tms);
                if (!b)
                {
                    result = $"更新数据信息失败！";
                    return b;
                }
            }
            catch (Exception ex)
            {
                result = ex.Message;
            }
            return b;
        }
        /// <summary>
        /// 辊分下料人工使用PDA进行绑定-不走MES
        /// </summary>
        [HttpGet]
        public HttpResponseMessage DevidBindMaterialOne(string devid,string trayno = null, string code1=null, string code2 = null, string code3 = null, string code4 = null)
        {
            string lockname = "DevidBindMaterialOne";
            lock (lockname)
            {
                ResultClass resultClass = new ResultClass();
                resultClass.code = DevidBindMaterialOneMsg(devid, trayno, code1, code2, code3, code4, out string result);
                resultClass.msg = result;
                string msg = JsonConvert.SerializeObject(resultClass);
                GlobalValues.GetData().Push($"接口名：{lockname}；时间：{StringProcess.NowTime};请求参数：{devid}-{trayno}-{code1}-{code2}-{code3}-{code4};返回参数：{msg}");
                return new HttpResponseMessage { Content = new StringContent(msg, System.Text.Encoding.UTF8, "application/json") };
            }
        }
        private bool DevidBindMaterialOneMsg(string devid, string trayno, string code1, string code2, string code3, string code4, out string result)
        {
            bool b = false;
            result = null;
            try
            {
                var agvlocationinfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x=>x.devid== devid);
                if(agvlocationinfo==null)
                {
                    result = $"未找到缓存架编号：{devid}的信息！";
                    return b;

                }
                var taskinfo= GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.devid == devid);
                if(taskinfo!=null)
                {
                    result = $"缓存架编号：{devid} 已存在任务号：{taskinfo.taskid}！";
                    return b;
                }
                var tms = GlobalValues.GetData().Query<TaskMaterialInfo>(x => x.agvlocationinfoid == agvlocationinfo.id);
                b = GlobalValues.GetData().Delete<TaskMaterialInfo>(tms);
                if (b)
                {
                    List<string> codes = new List<string>();
                    if (!string.IsNullOrEmpty(code1)) codes.Add(code1);
                    if (!string.IsNullOrEmpty(code2)) codes.Add(code2);
                    if (!string.IsNullOrEmpty(code3)) codes.Add(code3);
                    if (!string.IsNullOrEmpty(code4)) codes.Add(code4);
                    List<TaskMaterialInfo> atms = new List<TaskMaterialInfo>();
                    List<TaskMaterialInfo> utms = new List<TaskMaterialInfo>();
                    string time = StringProcess.NowTime;
                    foreach (string code in codes)
                    {
                        if (string.IsNullOrEmpty(code)) continue;
                        var tm = GlobalValues.GetData().FirstOrDefault<TaskMaterialInfo>(x => x.code == code);
                        if (tm != null)
                        {
                            tm.trayno = trayno;
                            tm.sysmaterialtype = agvlocationinfo.sysmaterialtype;
                            tm.agvlocationinfoid = agvlocationinfo.id;
                            utms.Add(tm);
                        }
                        else
                        {
                            tm = new TaskMaterialInfo()
                            {
                                trayno = trayno,
                                code = code,
                                sysmaterialtype = agvlocationinfo.sysmaterialtype,
                                agvlocationinfoid = agvlocationinfo.id,
                                createtime = time,
                            };
                            atms.Add(tm);
                        }
                    }
                    taskinfo = new TaskInfo()
                    {
                        taskid = $"{devid}-{time}",
                        automatictype = (int)AutomaticTypeEnum.Six,
                        devid = devid,
                        createtime = time,
                    };
                    b = GlobalValues.GetData().UpdatesAddsAdd<TaskMaterialInfo, TaskMaterialInfo, TaskInfo>(utms, atms, taskinfo);
                }
                if (!b)
                {
                    result = $"更新数据信息失败！";
                    return b;
                }
            }
            catch (Exception ex)
            {
                result = ex.Message;
            }
            return b;
        }
        /// <summary>
        /// 辊分下料人工使用PDA进行绑定-走MES
        /// </summary>
        [HttpGet]
        public HttpResponseMessage DevidBindMaterial(string devid, string trayno = null, string code1 = null, string code2 = null, string code3 = null, string code4 = null)
        {
            string lockname = "DevidBindMaterial";
            lock (lockname)
            {
                ResultClass resultClass = new ResultClass();
                resultClass.code = DevidBindMaterialMsg(devid, trayno, code1, code2, code3, code4, out string result);
                resultClass.msg = result;
                string msg = JsonConvert.SerializeObject(resultClass);
                GlobalValues.GetData().Push($"接口名：{lockname}；时间：{StringProcess.NowTime};请求参数：{devid}-{trayno}-{code1}-{code2}-{code3}-{code4};返回参数：{msg}");
                return new HttpResponseMessage { Content = new StringContent(msg, System.Text.Encoding.UTF8, "application/json") };
            }
        }
        private bool DevidBindMaterialMsg(string devid, string trayno, string code1, string code2, string code3, string code4, out string result)
        {
            bool b = false;
            result = null;
            try
            {
                var agvlocationinfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == devid);
                if (agvlocationinfo == null)
                {
                    result = $"未找到缓存架编号：{devid}的信息！";
                    return b;

                }
                var taskinfo = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.devid == devid);
                if (taskinfo != null)
                {
                    result = $"缓存架编号：{devid} 已存在任务号：{taskinfo.taskid}！";
                    return b;
                }
                var tms = GlobalValues.GetData().Query<TaskMaterialInfo>(x => x.agvlocationinfoid == agvlocationinfo.id);
                b = GlobalValues.GetData().Delete<TaskMaterialInfo>(tms);
                if (b)
                {
                    List<string> codes = new List<string>();
                    if (!string.IsNullOrEmpty(code1)) codes.Add(code1);
                    if (!string.IsNullOrEmpty(code2)) codes.Add(code2);
                    if (!string.IsNullOrEmpty(code3)) codes.Add(code3);
                    if (!string.IsNullOrEmpty(code4)) codes.Add(code4);
                    TaskMESMaterialClass taskMESMaterialClass = new TaskMESMaterialClass()
                    {
                        materialLotCodeList = codes
                    };
                    string vresult = null;
                    b = GlobalValues.GetInterfaceUseClass().WritePostOrGet(true, (int)InterfaceEnum.MESMaterial, taskMESMaterialClass, ref vresult);
                    if (!b)
                    {
                        result = $"mes接口异常：{vresult}！";
                        return b;
                    }
                    List<TaskMaterialInfo> atms = new List<TaskMaterialInfo>();
                    List<TaskMaterialInfo> utms = new List<TaskMaterialInfo>();
                    string time = StringProcess.NowTime;
                    var list = JsonConvert.DeserializeObject<TaskMESResultClass>(vresult);
                    if (list.success != "true")
                    {
                        result = $"mes接口反馈错误信息：{vresult}！";
                        return b;
                    }
                    foreach (var item in list.rows)
                    {
                        var tm = GlobalValues.GetData().FirstOrDefault<TaskMaterialInfo>(x => x.code == item.materialLotCode);
                        if (tm != null)
                        {
                            tm.trayno = trayno;
                            tm.sysmaterialtype = agvlocationinfo.sysmaterialtype;
                            tm.workorder = item.workorder;
                            tm.workunit = item.workunit;
                            tm.polarity = item.polarity;
                            tm.materialnum = item.materialnum;
                            tm.producttype = item.producttype;
                            tm.workline = item.workline;
                            tm.quantity = item.quantity;
                            tm.nondefective = item.nondefective;
                            tm.ng = item.NG;
                            tm.starttime = item.starttime;
                            tm.overtime = item.overtime;
                            tm.user = item.user;
                            tm.failuredate = item.failuredate;
                            tm.back01 = item.back01;
                            tm.back02 = item.back02;
                            tm.back03 = item.back03;
                            tm.back04 = item.back04;
                            tm.back05 = item.back05;
                            tm.agvlocationinfoid = agvlocationinfo.id;
                            utms.Add(tm);
                        }
                        else
                        {
                            tm = new TaskMaterialInfo()
                            {
                                trayno = trayno,
                                code = item.materialLotCode,
                                sysmaterialtype = agvlocationinfo.sysmaterialtype,
                                workorder = item.workorder,
                                workunit = item.workunit,
                                polarity = item.polarity,
                                materialnum = item.materialnum,
                                producttype = item.producttype,
                                workline = item.workline,
                                quantity = item.quantity,
                                nondefective = item.nondefective,
                                ng = item.NG,
                                starttime = item.starttime,
                                overtime = item.overtime,
                                user = item.user,
                                failuredate = item.failuredate,
                                back01 = item.back01,
                                back02 = item.back02,
                                back03 = item.back03,
                                back04 = item.back04,
                                back05 = item.back05,
                                agvlocationinfoid = agvlocationinfo.id,
                                createtime = time,
                            };
                            atms.Add(tm);
                        }
                    }
                    taskinfo = new TaskInfo()
                    {
                        taskid = $"{devid}-{time}",
                        automatictype = (int)AutomaticTypeEnum.Six,
                        devid = devid,
                        createtime = time,
                    };
                    b = GlobalValues.GetData().UpdatesAddsAdd<TaskMaterialInfo, TaskMaterialInfo, TaskInfo>(utms, atms, taskinfo);
                }
                if (!b)
                {
                    result = $"更新数据信息失败！";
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
