using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using Newtonsoft.Json;
using RCSAlgorithm;
using S7.Net.Types;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.UI.WebControls;
using System.Windows.Documents;

namespace AGVDispatchingSystemPrism.Models
{
    public partial class TaskProcessModel
    {
        #region 线程2

        #region 刷新任务
        /// <summary>
        /// 刷任务
        /// </summary>
        private void RefreshTaskAutomaticType()
        {
            try
            {
                var tasks = GlobalValues.GetData().Query<TaskInfo>(x => x.tasktype == 0);
                foreach (var list in tasks)
                {
                    switch ((AutomaticTypeEnum)list.automatictype)
                    {
                        case AutomaticTypeEnum.Two://涂布上料缓存架备料
                            TaskAutomaticTypeTwo(list);
                            break;
                        case AutomaticTypeEnum.Six://辊压下料小极卷库或输送线送满料
                            TaskAutomaticTypeSix(list);
                            break;
                        default:
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"方法名-RefreshTaskAutomaticType：{ex.Message}");
            }
        }
        /// <summary>
        /// 涂布上料缓存架备料
        /// </summary>
        /// <param name="taskInfo"></param>
        private void TaskAutomaticTypeTwo(TaskInfo taskInfo)
        {
            try
            {
                if(string.IsNullOrEmpty(taskInfo.code))
                {
                    GlobalValues.TaskRemark(taskInfo, $"当前任务未绑定物料信息！");
                    return;
                }
                //查找设备信息
                var devid = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == taskInfo.devid && x.isenable);
                if (devid == null)
                {
                    GlobalValues.TaskRemark(taskInfo, $"未找到设备编号：{taskInfo.devid}相关信息！");
                    return;
                }
                //查找所在区域
                var agvAreaTypeInfo = GlobalValues.GetData().FirstOrDefault<AgvAreaTypeInfo>(x => x.areatype == devid.areatype);
                if (agvAreaTypeInfo == null)
                {
                    GlobalValues.TaskRemark(taskInfo, $"未找到设备编号：{taskInfo.devid} 所在区域相关信息！");
                    return;
                }
                //提升机
                var list = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.areatype == agvAreaTypeInfo.areatype1 && x.isenable);
                if (list == null)
                {
                    GlobalValues.TaskRemark(taskInfo, $"未找到设备编号：{taskInfo.devid}相关信息！");
                    return;
                }
                //点位
                var points = GlobalValues.GetPoints(list);
                if (points == null)
                {
                    GlobalValues.TaskRemark(taskInfo, $"设备：{list.devid}点位信息出现错误");
                    return;
                }
                //是否有料
                object ovalue = true;
                bool? b = GlobalValues.ProcessPoint(points[5], ReadOrWriteType.Read, ovalue, out object retvalue);
                //是否放货
                if (taskInfo.isapply)
                {
                    GlobalValues.ProcessPoint(points[1], ReadOrWriteType.WriteOrRead, false, out retvalue);
                    GlobalValues.ProcessPoint(points[3], ReadOrWriteType.WriteOrRead, false, out retvalue);
                }
                else
                {
                    if (b != true)
                    {
                        GlobalValues.ProcessPoint(points[1], ReadOrWriteType.WriteOrRead, false, out retvalue);
                        GlobalValues.ProcessPoint(points[3], ReadOrWriteType.WriteOrRead, false, out retvalue);
                        GlobalValues.TaskRemark(taskInfo, $"设备：{list.devid}-有货检测失败！");
                        return;
                    }
                    //任务号+放货申请
                    var b0 = GlobalValues.ProcessPoint(points[0], ReadOrWriteType.WriteOrRead, taskInfo.taskid, out retvalue);
                    var b1 = GlobalValues.ProcessPoint(points[1], ReadOrWriteType.WriteOrRead, true, out retvalue);
                    if (b0 == true && b1 == true)
                    {
                        //放货允许
                        var b2 = GlobalValues.ProcessPoint(points[2], ReadOrWriteType.Read, true, out retvalue);
                        if (b2 == true)
                        {
                            //放货完成
                            var b3 = GlobalValues.ProcessPoint(points[3], ReadOrWriteType.WriteOrRead, true, out retvalue);
                            if (b3 == true)
                            {
                                //收到放货完成
                                var b4 = GlobalValues.ProcessPoint(points[4], ReadOrWriteType.Read, true, out retvalue);
                                if (b4 == true)
                                {
                                    taskInfo.isapply = true;
                                    GlobalValues.GetData().Update<TaskInfo>(taskInfo);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"方法名-TaskAutomaticTypeTwo：{ex.Message}");
            }
        }
        /// <summary>
        /// 辊压下料小极卷库或输送线送满料
        /// </summary>
        /// <param name="agvAreaTypeInfo"></param>
        private void TaskAutomaticTypeSix(TaskInfo taskInfo)
        {
            try
            {
                var item = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == taskInfo.devid && x.isenable);
                if (item == null)
                {
                    GlobalValues.TaskRemark(taskInfo, $"未找到设备编号：{taskInfo.devid}相关信息！");
                    return;
                }
                var areatypeinfo = GlobalValues.GetData().FirstOrDefault<AgvAreaTypeInfo>(x => x.areatype == item.areatype);
                if (areatypeinfo == null)
                {
                    GlobalValues.TaskRemark(taskInfo, $"未找到设备编号：{taskInfo.devid}相关区域信息！");
                    return;
                }
                var sysm = GlobalValues.GetData().FirstOrDefault<SysMaterialInfo>(x => x.materialtype == (int)MaterialTypeEnum.One);
                if (sysm == null)
                {
                    GlobalValues.TaskRemark(taskInfo, $"系统物料类型未配置：{(int)MaterialTypeEnum.One}信息！");
                    return;
                }
                var tms = GlobalValues.GetData().Query<TaskMaterialInfo>(x => x.agvlocationinfoid == item.id && x.sysmaterialtype != sysm.sysmaterialtype);
                //int count = 4;
                //if (tms.Count() != count)
                //{
                //    GlobalValues.TaskRemark(taskInfo, $"设备编号：{taskInfo.devid}相关物料信息数量不符合-{count}！");
                //    return;
                //}
               
                if (GlobalValues.GetSetting().IsHardWare)
                {
                    var points = GlobalValues.GetPoints(item);
                    if (points == null)
                    {
                        GlobalValues.TaskRemark(taskInfo, $"设备编号：{taskInfo.devid}点位信息出现错误！");
                        return;
                    }
                    object ovalue = true;
                    var b1 = GlobalValues.ProcessPoint(points[0], ReadOrWriteType.Read, ovalue, out object retvalue);
                    var b2 = GlobalValues.ProcessPoint(points[4], ReadOrWriteType.Read, ovalue, out retvalue);
                    var b3 = GlobalValues.ProcessPoint(points[5], ReadOrWriteType.Read, ovalue, out retvalue);
                    var b4 = GlobalValues.ProcessPoint(points[6], ReadOrWriteType.Read, ovalue, out retvalue);
                    var b5 = GlobalValues.ProcessPoint(points[7], ReadOrWriteType.Read, ovalue, out retvalue);
                    if (b1 != true || b2 != true || b3 != true || b4 != true || b5 != true)
                    {
                        GlobalValues.TaskRemark(taskInfo, $"设备编号：{taskInfo.devid}当前状态检测异常：{b1}-{b2}-{b3}-{b4}-{b5}！");
                        return;
                    }
                }
                if (taskInfo.isapply) return;
                var tm = tms.FirstOrDefault();
                RequestInOutClass requestInOutClass = new RequestInOutClass()
                {
                    floor = areatypeinfo.reqsource,
                    yinyang = areatypeinfo.warehouse,
                    inout = (int)WMSInOut.One,
                    taskid = taskInfo.taskid,
                    materialtype = tm.sysmaterialtype,
                    materialname=tm.sysmaterialtype,
                    traynumber = tm.trayno,
                };
                foreach (var tmitem in tms)
                {
                    MaterialInfo materialInfo = new MaterialInfo()
                    {
                        workorder = tmitem.workorder,
                        workunit = tmitem.workunit,
                        materialLotCode = tmitem.code,
                        polarity = tmitem.polarity,
                        materialnum = tmitem.materialnum,
                        producttype = tmitem.producttype,
                        workline = tmitem.workline,
                        quantity = tmitem.quantity,
                        nondefective = tmitem.nondefective,
                        NG = tmitem.ng,
                        starttime = tmitem.starttime,
                        overtime = tmitem.overtime,
                        user = tmitem.user,
                        failuredate = tmitem.failuredate,
                        back01 = tmitem.back01,
                        back02 = tmitem.back02,
                        back03 = tmitem.back03,
                        back04 = tmitem.back04,
                        back05 = tmitem.back05,
                    };
                    requestInOutClass.data.Add(materialInfo);
                }
                string msg = null;
                bool b = GlobalValues.GetInterfaceUseClass().WritePostOrGet(true, (int)InterfaceEnum.WMSRequestInOut, requestInOutClass, ref msg);
                if (b)
                {
                    ResultClass resultClass = JsonConvert.DeserializeObject<ResultClass>(msg);
                    if (resultClass.code)
                    {
                        taskInfo.actiontype = (int)ActionTypeEnum.Action1;
                        taskInfo.tasktype = areatypeinfo.tasktype1;
                        taskInfo.maptype = areatypeinfo.maptype;
                        taskInfo.areatype = areatypeinfo.areatype;
                        taskInfo.devidget = taskInfo.devid;
                        taskInfo.devidput = resultClass.devid;
                        taskInfo.code = StringProcess.CombinationS(tms.Select(x => x.code).ToList());
                        taskInfo.isapply = true;
                        item.remark = taskInfo.taskid;
                        GlobalValues.GetData().Updates<TaskInfo, AgvLocationInfo>(taskInfo,item);
                    }
                    else
                    {
                        GlobalValues.TaskRemark(taskInfo, msg);
                    }
                }
                else
                {
                    GlobalValues.TaskRemark(taskInfo, msg);
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"方法名-TaskAutomaticTypeSix：{ex.Message}");
            }
        }
        #endregion

        #region  刷新区域
        /// <summary>
        /// 刷新设备任务
        /// </summary>
        private void RefreshAgvAreaAutomaticType()
        {
            try
            {
                var lists = GlobalValues.GetData().Query<AgvAreaTypeInfo>(x => x.automatictype > 0);
                foreach (var list in lists)
                {
                    switch ((AutomaticTypeEnum)list.automatictype)
                    {
                        case AutomaticTypeEnum.One://提升机物料检测
                            AreaAutomaticTypeOne(list);
                            break;
                        case AutomaticTypeEnum.Two://涂布上料缓存架备料
                            AreaAutomaticTypeTwo(list);
                            break;
                        case AutomaticTypeEnum.Three://涂布上料口任务
                            AreaAutomaticTypeThree(list);
                            break;
                        case AutomaticTypeEnum.Four://涂布下料口任务
                            AreaAutomaticTypeFour(list);
                            break;
                        case AutomaticTypeEnum.Five://辊压上料口任务
                            AreaAutomaticTypeFive(list);
                            break;
                        case AutomaticTypeEnum.Seven://辊压下料小极卷库或输送线取空托盘
                            AreaAutomaticTypeSeven(list);
                            break;
                        default:
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"方法名-RefreshAgvAreaAutomaticType：{ex.Message}");
            }
        }
        /// <summary>
        /// 检测提升机状态
        /// </summary>
        /// <param name="agvAreaTypeInfo"></param>
        private void AreaAutomaticTypeOne(AgvAreaTypeInfo agvAreaTypeInfo)
        {
            try
            {
                //提升机
                var list = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.areatype == agvAreaTypeInfo.areatype && x.isenable);
                if (list == null)
                {
                    LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}未找到取满料设备信息");
                    return;
                }
                //是否有任务占用
                var taskinfo = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.taskid == list.remark);
                if (taskinfo != null)
                {
                    LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{list.devid}已被任务号：{taskinfo.taskid}占用");
                    return;
                }
                //点位
                var points = GlobalValues.GetPoints(list);
                if (points == null)
                {
                    LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{list.devid}点位信息出现错误");
                    return;
                }

                //任务号
                GlobalValues.ProcessPoint(points[6], ReadOrWriteType.Read, null, out object retvalue);
                string taskid = $"{retvalue}";
                if (string.IsNullOrEmpty(taskid))
                {
                    LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{list.devid}-点位：{points[1]}读取任务号为空");
                    return;
                }
                taskinfo = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.taskid == taskid);
                if(taskinfo==null)
                {
                    LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{list.devid}-点位：{points[1]}读取任务号:{taskid}未找到相关任务信息，请人工进行处理！");
                    return;
                }
                int tasktype = 0;
                int tasktype1 = 0;
                string devidget = null;
                string devidgetput = null;
                string devidput = null;
                if (taskinfo.actiontype ==  (int)ActionTypeEnum.Action1)
                {
                   
                    tasktype = agvAreaTypeInfo.tasktype1;
                    devidget = list.devid;
                    devidput = taskinfo.devid;
                }
                else
                {
                    tasktype = agvAreaTypeInfo.tasktype5;
                    tasktype1 = agvAreaTypeInfo.tasktype6;
                    devidget = taskinfo.devid;
                    devidgetput = list.devid;
                    devidput = taskinfo.devid;
                }
                taskinfo.tasktype = tasktype;
                taskinfo.tasktype1 = tasktype1;
                taskinfo.devidget = devidget;
                taskinfo.devidgetput = devidgetput;
                taskinfo.devidput = devidput;
                taskinfo.isapply = true;
                list.remark = taskinfo.taskid;
                GlobalValues.GetData().Updates<TaskInfo, AgvLocationInfo>(taskinfo, list);
            }
            catch (Exception ex)
            {
                LogClass.Push($"方法名-AreaAutomaticTypeOne：{ex.Message}");
            }
        }
        /// <summary>
        /// 涂布上料缓存架备料
        /// </summary>
        /// <param name="agvAreaTypeInfo"></param>
        private void AreaAutomaticTypeTwo(AgvAreaTypeInfo agvAreaTypeInfo)
        {
            try
            {
                var sysm = GlobalValues.GetData().FirstOrDefault<SysMaterialInfo>(x => x.materialtype == (int)MaterialTypeEnum.One);
                if (sysm == null)
                {
                    LogClass.PushRecord($"系统物料类型未配置：{(int)MaterialTypeEnum.One}信息！");
                    return;
                }
                AgvLocationInfo devid = null;
                ActionTypeEnum actiontype = ActionTypeEnum.Action0;
                var lists = GlobalValues.GetData().Query<AgvLocationInfo>(x => x.areatype == agvAreaTypeInfo.areatype && x.isenable).OrderBy(x => x.sort);
                foreach (var item in lists)
                {
                    var task = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.taskid == item.remark);
                    if (task != null)
                    {
                        LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid}已被任务号：{task.taskid}占用");
                        continue;
                    }
                    var tm = GlobalValues.GetData().FirstOrDefault<TaskMaterialInfo>(x => x.agvlocationinfoid == item.id);
                    if (GlobalValues.GetSetting().IsHardWare)
                    {
                        var points = GlobalValues.GetPoints(item);
                        if (points == null)
                        {
                            LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid}点位信息出现错误");
                            continue;
                        }
                        bool ovalue = false;
                        var b = GlobalValues.ProcessPoint(points[0], ReadOrWriteType.Read, ovalue, out object retvalue);
                        if (tm == null && b == false)
                        {
                            devid = item;
                            actiontype = ActionTypeEnum.Action1;
                            break;
                        }
                        if (tm?.sysmaterialtype == sysm.sysmaterialtype && b == true)
                        {
                            devid = item;
                            actiontype = ActionTypeEnum.Action4;
                            break;
                        }
                    }
                    else
                    {
                        if (tm == null)
                        {
                            devid = item;
                            actiontype = ActionTypeEnum.Action1;
                            break;
                        }
                        if (tm?.sysmaterialtype == sysm.sysmaterialtype)
                        {
                            devid = item;
                            actiontype = ActionTypeEnum.Action4;
                            break;
                        }
                    }
                }
                if (devid == null)
                {
                    LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-无需要备料缓存架");
                    return;
                }
                string time = StringProcess.NowTime2;
                TaskInfo taskInfo = new TaskInfo()
                {
                    taskid = $"{devid.devid}-{time}",
                    automatictype = agvAreaTypeInfo.automatictype,
                    actiontype = (int)actiontype,
                    maptype = agvAreaTypeInfo.maptype,
                    areatype = agvAreaTypeInfo.areatype,
                    devid = devid.devid,
                    createtime = time,
                };
                devid.remark = taskInfo.taskid;
                GlobalValues.GetData().UpdateAdd<AgvLocationInfo, TaskInfo>(devid, taskInfo);
            }
            catch (Exception ex)
            {
                LogClass.Push($"方法名-AreaAutomaticTypeTwo：{ex.Message}");
            }
        }
        /// <summary>
        /// 涂布上料口任务
        /// </summary>
        /// <param name="agvAreaTypeInfo"></param>
        private void AreaAutomaticTypeThree(AgvAreaTypeInfo agvAreaTypeInfo)
        {
            try
            {
                var lists = GlobalValues.GetData().Query<AgvLocationInfo>(x => x.areatype == agvAreaTypeInfo.areatype && x.isenable).OrderBy(x => x.sort);
                foreach (var item in lists)
                {
                    var taskinfo = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.taskid == item.remark);
                    if (taskinfo != null)
                    {
                        LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid}已被任务号：{taskinfo.taskid}占用");
                        continue;
                    }
                    var points = GlobalValues.GetPoints(item);
                    if (points == null)
                    {
                        LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid}点位信息出现错误");
                        continue;
                    }
                    object ovalue = (int)HostTaskTypeEnum.Zero;
                    var b = GlobalValues.ProcessPoint(points[0], ReadOrWriteType.Read, ovalue, out object retvalue);
                    if (b != false)
                    {
                        LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid}当前点位状态：{retvalue}");
                        continue;
                    }
                    taskinfo = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.devid == item.devid&&x.automatictype== agvAreaTypeInfo.automatictype);
                    if (taskinfo == null)
                    {
                        string time = StringProcess.NowTime;
                        taskinfo = new TaskInfo()
                        {
                            taskid = $"{item.devid}-{time}",
                            automatictype = agvAreaTypeInfo.automatictype,
                            maptype = agvAreaTypeInfo.maptype,
                            areatype = agvAreaTypeInfo.areatype,
                            devid = item.devid,
                            createtime = time,
                        };
                        GlobalValues.GetData().Insert<TaskInfo>(taskinfo);
                        continue;
                    }
                    else
                    {
                        if (taskinfo.tasktype > 0)continue;
                    }
                    var sysm = GlobalValues.GetData().FirstOrDefault<SysMaterialInfo>(x => x.materialtype == (int)MaterialTypeEnum.One);
                    if (sysm == null)
                    {
                        GlobalValues.TaskRemark(taskinfo, $"系统物料类型未配置：{(int)MaterialTypeEnum.One}信息！");
                        return;
                    }
                    string hosttasktype = $"{retvalue}";
                    if(hosttasktype==$"{(int)HostTaskTypeEnum.One}")
                    {
                        AreaAutomaticTypeThree(agvAreaTypeInfo, item, HostTaskTypeEnum.One,IsFull, taskinfo, sysm);
                    }
                    if (hosttasktype == $"{(int)HostTaskTypeEnum.Two}")
                    {
                        AreaAutomaticTypeThree(agvAreaTypeInfo, item, HostTaskTypeEnum.Two, IsEmpty, taskinfo, sysm);
                    }
                    if (hosttasktype == $"{(int)HostTaskTypeEnum.Three}")
                    {
                        AreaAutomaticTypeThree(agvAreaTypeInfo, item, HostTaskTypeEnum.Three, IsFull, taskinfo, sysm);
                    }
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"方法名-AreaAutomaticTypeThree：{ex.Message}");
            }
        }
        /// <summary>
        /// 涂布上料口动作类型
        /// </summary>
        /// <param name="agvAreaTypeInfo"></param>
        /// <param name="hostdevid"></param>
        /// <param name="hostTaskTypeEnum"></param>
        /// <param name="action"></param>
        private void AreaAutomaticTypeThree(AgvAreaTypeInfo agvAreaTypeInfo, AgvLocationInfo hostdevid, HostTaskTypeEnum hostTaskTypeEnum, Func<TaskMaterialInfo, bool?, string, bool> action, TaskInfo taskinfo, SysMaterialInfo sysm)
        {
            AgvLocationInfo devid = null;
            string code = null;
            var lists = GlobalValues.GetData().Query<AgvLocationInfo>(x => x.areatype == agvAreaTypeInfo.areatype1 && x.isenable).OrderBy(x => x.sort);
            foreach (var item in lists)
            {
                var task = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.taskid == item.remark);
                if (task != null)
                {
                    LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid}已被任务号：{task.taskid}占用");
                    continue;
                }
                var tm = GlobalValues.GetData().FirstOrDefault<TaskMaterialInfo>(x => x.agvlocationinfoid == item.id);
                if (GlobalValues.GetSetting().IsHardWare)
                {
                    var points = GlobalValues.GetPoints(item);
                    if (points == null)
                    {
                        LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid}点位信息出现错误");
                        continue;
                    }
                    var b = GlobalValues.ProcessPoint(points[0], ReadOrWriteType.Read, false, out object retvalue);
                    if (action(tm, b, hostdevid.sysmaterialtype))
                    {
                        devid = item;
                        code = tm?.code;
                        break;
                    }
                }
                else
                {
                    if (action(tm, false, hostdevid.sysmaterialtype))
                    {
                        devid = item;
                        code = tm?.code;
                        break;
                    }
                }
            }
            if (devid == null)
            {
                GlobalValues.TaskRemark(taskinfo, $"未找到合适缓存架");
                return;
            }
            ActionTypeEnum actiontype = ActionTypeEnum.Action0;
            int tasktype = 0;
            int tasktype1 = 0;
            string devidget = null;
            string devidgetput = null;
            string devidput = null;
            //上料
            if (hostTaskTypeEnum == HostTaskTypeEnum.One)
            {
                actiontype = ActionTypeEnum.Action1;
                tasktype = agvAreaTypeInfo.tasktype1;
                devidget = devid.devid;
                devidput = hostdevid.devid;
            }
            //下料
            if (hostTaskTypeEnum == HostTaskTypeEnum.Two)
            {
                actiontype = ActionTypeEnum.Action2;
                tasktype = agvAreaTypeInfo.tasktype2;
                devidget = hostdevid.devid;
                devidput = devid.devid;
            }
            //换料
            if (hostTaskTypeEnum == HostTaskTypeEnum.Three)
            {
                actiontype = ActionTypeEnum.Action3;
                tasktype = agvAreaTypeInfo.tasktype3;
                tasktype1 = agvAreaTypeInfo.tasktype4;
                devidget = devid.devid;
                devidgetput = hostdevid.devid;
                devidput = devid.devid;
            }
            string time = StringProcess.NowTime;
            taskinfo.actiontype = (int)actiontype;
            taskinfo.tasktype = tasktype;
            taskinfo.tasktype1 = tasktype1;
            taskinfo.devidget = devidget;
            taskinfo.devidgetput = devidgetput;
            taskinfo.devidput = devidput;
            taskinfo.code = code;

            hostdevid.remark = taskinfo.taskid;
            devid.remark = taskinfo.taskid;
            List<AgvLocationInfo> agvLocationInfos = new List<AgvLocationInfo>();
            agvLocationInfos.Add(hostdevid);
            agvLocationInfos.Add(devid);
            GlobalValues.GetData().Updates<TaskInfo, AgvLocationInfo>(taskinfo, agvLocationInfos);
        }
        /// <summary>
        /// 是否满料
        /// </summary>
        /// <param name="tm"></param>
        /// <param name="readvalue"></param>
        /// <returns></returns>
        private bool IsFull(TaskMaterialInfo tm, bool? readvalue, string sysmaterialtype)
        {
            bool b = false;
            if (GlobalValues.GetSetting().IsHardWare)
            {
                if (tm != null && tm.sysmaterialtype == sysmaterialtype && readvalue == true)
                {
                    b = true;
                }
            }
            else
            {
                if (tm != null && tm.sysmaterialtype == sysmaterialtype)
                {
                    b = true;
                }
            }
            return b;
        }
        /// <summary>
        /// 是否无料
        /// </summary>
        /// <param name="tm"></param>
        /// <param name="readvalue"></param>
        /// <returns></returns>
        private bool IsEmpty(TaskMaterialInfo tm, bool? readvalue, string sysmaterialtype)
        {
            bool b = false;
            if (GlobalValues.GetSetting().IsHardWare)
            {
                if (tm == null && readvalue == false)
                {
                    b = true;
                }
            }
            else
            {

                if (tm == null)
                {
                    b = true;
                }
            }
            return b;
        }
        /// <summary>
        /// 辊压上料口任务
        /// </summary>
        /// <param name="agvAreaTypeInfo"></param>
        private void AreaAutomaticTypeFive(AgvAreaTypeInfo agvAreaTypeInfo)
        {
            try
            {
                var lists = GlobalValues.GetData().Query<AgvLocationInfo>(x => x.areatype == agvAreaTypeInfo.areatype && x.isenable).OrderBy(x => x.sort);
                foreach (var item in lists)
                {
                    var taskinfo = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.taskid == item.remark);
                    if (taskinfo != null)
                    {
                        LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid}已被任务号：{taskinfo.taskid}占用");
                        continue;
                    }
                    var points = GlobalValues.GetPoints(item);
                    if (points == null)
                    {
                        LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid}点位信息出现错误");
                        continue;
                    }
                    object ovalue = (int)HostTaskTypeEnum.Zero;
                    var b = GlobalValues.ProcessPoint(points[1], ReadOrWriteType.Read, ovalue, out object retvalue);
                    if (b != false)
                    {
                        LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid}当前点位状态：{retvalue}");
                        continue;
                    }
                    taskinfo = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.devid == item.devid && x.automatictype == agvAreaTypeInfo.automatictype);
                    if (taskinfo == null)
                    {
                        string time = StringProcess.NowTime;
                        taskinfo = new TaskInfo()
                        {
                            taskid = $"{item.devid}-{time}",
                            automatictype = agvAreaTypeInfo.automatictype,
                            maptype = agvAreaTypeInfo.maptype,
                            areatype = agvAreaTypeInfo.areatype,
                            devid = item.devid,
                            createtime = time,
                        };
                        GlobalValues.GetData().Insert<TaskInfo>(taskinfo);
                        continue;
                    }
                    else
                    {
                        if (taskinfo.tasktype > 0) continue;
                    }
                    var sysm = GlobalValues.GetData().FirstOrDefault<SysMaterialInfo>(x => x.materialtype == (int)MaterialTypeEnum.One);
                    if (sysm == null)
                    {
                        GlobalValues.TaskRemark(taskinfo, $"系统物料类型未配置：{(int)MaterialTypeEnum.One}信息！");
                        return;
                    }
                    string hosttasktype = $"{retvalue}";
                    if (hosttasktype == $"{(int)GYHostTaskTypeEnum.Three}")
                    {
                        AreaAutomaticTypeFiveOne(agvAreaTypeInfo, item, taskinfo, sysm);
                    }
                    if (hosttasktype == $"{(int)GYHostTaskTypeEnum.Two}")
                    {
                        AreaAutomaticTypeFiveTwo(agvAreaTypeInfo, item, taskinfo, sysm);
                    }
                    if (hosttasktype == $"{(int)GYHostTaskTypeEnum.One}")
                    {
                        AreaAutomaticTypeFiveThree(agvAreaTypeInfo, item, taskinfo, sysm);
                    }
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"方法名-AreaAutomaticTypeFive：{ex.Message}");
            }
        }
        /// <summary>
        /// 辊压上料口上满料
        /// </summary>
        /// <param name="agvAreaTypeInfo"></param>
        /// <param name="hostdevid"></param>
        /// <param name="taskinfo"></param>
        /// <param name="sysm"></param>
        private void AreaAutomaticTypeFiveOne(AgvAreaTypeInfo agvAreaTypeInfo, AgvLocationInfo hostdevid, TaskInfo taskinfo, SysMaterialInfo sysm)
        {
            AgvLocationInfo devid = AreaAutomaticTypeFiveF(agvAreaTypeInfo, agvAreaTypeInfo.areatype1, hostdevid, sysm, out string code);
            if (devid == null)
            {
                GlobalValues.TaskRemark(taskinfo, $"未找到合适取料缓存架");
                return;
            }
            string time = StringProcess.NowTime;
            taskinfo.actiontype = (int)ActionTypeEnum.Action1;
            taskinfo.tasktype = agvAreaTypeInfo.tasktype1;
            taskinfo.devidget = devid.devid;
            taskinfo.devidput = hostdevid.devid;
            taskinfo.code = code;

            hostdevid.remark = taskinfo.taskid;
            devid.remark = taskinfo.taskid;
            List<AgvLocationInfo> agvLocationInfos = new List<AgvLocationInfo>();
            agvLocationInfos.Add(hostdevid);
            agvLocationInfos.Add(devid);
            GlobalValues.GetData().Updates<TaskInfo, AgvLocationInfo>(taskinfo, agvLocationInfos);
        }

        /// <summary>
        /// 辊压上料口上空轴
        /// </summary>
        /// <param name="agvAreaTypeInfo"></param>
        /// <param name="hostdevid"></param>
        /// <param name="taskinfo"></param>
        /// <param name="sysm"></param>
        private void AreaAutomaticTypeFiveTwo(AgvAreaTypeInfo agvAreaTypeInfo, AgvLocationInfo hostdevid, TaskInfo taskinfo, SysMaterialInfo sysm)
        {
            AgvLocationInfo devid = AreaAutomaticTypeFiveE(agvAreaTypeInfo, agvAreaTypeInfo.areatype2, sysm, out string code);
            if (devid == null)
            {
                GlobalValues.TaskRemark(taskinfo, $"未找到合适放料缓存架");
                return;
            }
            string time = StringProcess.NowTime;
            taskinfo.actiontype = (int)ActionTypeEnum.Action2;
            taskinfo.tasktype = agvAreaTypeInfo.tasktype2;
            taskinfo.devidget = hostdevid.devid;
            taskinfo.devidput = devid.devid;
            taskinfo.code = code;

            hostdevid.remark = taskinfo.taskid;
            devid.remark = taskinfo.taskid;
            List<AgvLocationInfo> agvLocationInfos = new List<AgvLocationInfo>();
            agvLocationInfos.Add(hostdevid);
            agvLocationInfos.Add(devid);
            GlobalValues.GetData().Updates<TaskInfo, AgvLocationInfo>(taskinfo, agvLocationInfos);
        }
        /// <summary>
        /// 辊压上料口换料
        /// </summary>
        /// <param name="agvAreaTypeInfo"></param>
        /// <param name="hostdevid"></param>
        /// <param name="taskinfo"></param>
        /// <param name="sysm"></param>
        private void AreaAutomaticTypeFiveThree(AgvAreaTypeInfo agvAreaTypeInfo, AgvLocationInfo hostdevid, TaskInfo taskinfo, SysMaterialInfo sysm)
        {
            AgvLocationInfo devidget = AreaAutomaticTypeFiveF (agvAreaTypeInfo, agvAreaTypeInfo.areatype1, hostdevid, sysm, out string code1);
            if (devidget == null)
            {
                GlobalValues.TaskRemark(taskinfo, $"未找到合适取料缓存架");
                return;
            }

            AgvLocationInfo  devidput = AreaAutomaticTypeFiveE(agvAreaTypeInfo, agvAreaTypeInfo.areatype2, sysm, out string code);
            if (devidput == null)
            {
                GlobalValues.TaskRemark(taskinfo, $"未找到合适放料缓存架");
                return;
            }

            string time = StringProcess.NowTime;
            taskinfo.actiontype = (int)ActionTypeEnum.Action3;
            taskinfo.tasktype = agvAreaTypeInfo.tasktype3;
            taskinfo.tasktype1 = agvAreaTypeInfo.tasktype4;
            taskinfo.devidget = devidget.devid;
            taskinfo.devidgetput = hostdevid.devid;
            taskinfo.devidput = devidput.devid;
            taskinfo.code = code;

            hostdevid.remark = taskinfo.taskid;
            devidget.remark = taskinfo.taskid;
            devidput.remark = taskinfo.taskid;
            List<AgvLocationInfo> agvLocationInfos = new List<AgvLocationInfo>();
            agvLocationInfos.Add(hostdevid);
            agvLocationInfos.Add(devidget);
            agvLocationInfos.Add(devidput);
            GlobalValues.GetData().Updates<TaskInfo, AgvLocationInfo>(taskinfo, agvLocationInfos);
        }
        /// <summary>
        /// 取满料位置
        /// </summary>
        /// <param name="agvAreaTypeInfo"></param>
        /// <param name="areatype"></param>
        /// <param name="sysm"></param>
        /// <param name="code"></param>
        /// <returns></returns>
        private AgvLocationInfo AreaAutomaticTypeFiveF(AgvAreaTypeInfo agvAreaTypeInfo, int areatype, AgvLocationInfo hostdevid , SysMaterialInfo sysm, out string code)
        {
            AgvLocationInfo devid = null;
            code = null;
            string time = null;
            var lists = GlobalValues.GetData().Query<AgvLocationInfo>(x => x.areatype == areatype && x.isenable).OrderBy(x => x.sort);
            foreach (var item in lists)
            {
                var task = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.taskid == item.remark);
                if (task != null)
                {
                    LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid}已被任务号：{task.taskid}占用");
                    continue;
                }
                var tm = GlobalValues.GetData().FirstOrDefault<TaskMaterialInfo>(x => x.agvlocationinfoid == item.id);
                if (GlobalValues.GetSetting().IsHardWare)
                {
                    var points = GlobalValues.GetPoints(item);
                    if (points == null)
                    {
                        LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid}点位信息出现错误");
                        continue;
                    }
                    var b = GlobalValues.ProcessPoint(points[0], ReadOrWriteType.Read, false, out object retvalue);
                    if (tm != null&&tm.sysmaterialtype== hostdevid.sysmaterialtype && b == true)
                    {
                        if (devid == null)
                        {
                            devid = item;
                            code = tm?.code;
                        }
                        else
                        {
                            if(!StringProcess.RetNowTime(time,tm?.createtime))
                            {
                                devid = item;
                                code = tm?.code;
                            }
                        }
                    }
                }
                else
                {
                    if (tm != null && tm.sysmaterialtype == hostdevid.sysmaterialtype)
                    {
                        if (devid == null)
                        {
                            devid = item;
                            code = tm?.code;
                        }
                        else
                        {
                            if (!StringProcess.RetNowTime(time, tm?.createtime))
                            {
                                devid = item;
                                code = tm?.code;
                            }
                        }
                    }
                }
            }
            return devid;
        }
        /// <summary>
        /// 放空轴位置
        /// </summary>
        /// <param name="agvAreaTypeInfo"></param>
        /// <param name="areatype"></param>
        /// <param name="sysm"></param>
        /// <param name="code"></param>
        /// <returns></returns>
        private AgvLocationInfo AreaAutomaticTypeFiveE(AgvAreaTypeInfo agvAreaTypeInfo, int areatype, SysMaterialInfo sysm, out string code)
        {
            AgvLocationInfo devid = null;
            code = null;
            var lists = GlobalValues.GetData().Query<AgvLocationInfo>(x => x.areatype == areatype && x.isenable).OrderBy(x => x.sort);
            foreach (var item in lists)
            {
                var task = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.taskid == item.remark);
                if (task != null)
                {
                    LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid}已被任务号：{task.taskid}占用");
                    break;
                }
                var tm = GlobalValues.GetData().FirstOrDefault<TaskMaterialInfo>(x => x.agvlocationinfoid == item.id);
                if (GlobalValues.GetSetting().IsHardWare)
                {
                    var points = GlobalValues.GetPoints(item);
                    if (points == null)
                    {
                        LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid}点位信息出现错误");
                        break;
                    }
                    var b = GlobalValues.ProcessPoint(points[0], ReadOrWriteType.Read, true, out object retvalue);
                    if (tm == null && b == true)
                    {
                        devid = item;
                        code = tm?.code;
                    }
                    else
                    {
                        LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid} 数据异常！");
                        break;
                    }
                }
                else
                {
                    if (tm == null)
                    {
                        devid = item;
                        code = tm?.code;
                    }
                    else
                    {
                        LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid} 数据异常！");
                        break;
                    }
                }
            }
            return devid;
        }
        /// <summary>
        /// 涂布下料口任务
        /// </summary>
        /// <param name="agvAreaTypeInfo"></param>
        private void AreaAutomaticTypeFour(AgvAreaTypeInfo agvAreaTypeInfo)
        {
            try
            {
                var lists = GlobalValues.GetData().Query<AgvLocationInfo>(x => x.areatype == agvAreaTypeInfo.areatype && x.isenable).OrderBy(x => x.sort);
                foreach (var item in lists)
                {
                    var taskinfo = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.taskid == item.remark);
                    if (taskinfo != null)
                    {
                        LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid}已被任务号：{taskinfo.taskid}占用");
                        continue;
                    }
                    var points = GlobalValues.GetPoints(item);
                    if (points == null)
                    {
                        LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid}点位信息出现错误");
                        continue;
                    }
                    object ovalue = (int)HostTaskTypeEnum.Zero;
                    var b = GlobalValues.ProcessPoint(points[0], ReadOrWriteType.Read, ovalue, out object retvalue);
                    if (b != false)
                    {
                        LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid}当前点位状态：{retvalue}");
                        continue;
                    }
                    taskinfo = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.devid == item.devid);
                    if (taskinfo == null)
                    {
                        string time = StringProcess.NowTime;
                        taskinfo = new TaskInfo()
                        {
                            taskid = $"{item.devid}-{time}",
                            automatictype = agvAreaTypeInfo.automatictype,
                            maptype = agvAreaTypeInfo.maptype,
                            areatype = agvAreaTypeInfo.areatype,
                            devid = item.devid,
                            createtime = time,
                        };
                        GlobalValues.GetData().Insert<TaskInfo>(taskinfo);
                        continue;
                    }
                    else
                    {
                        if (taskinfo.tasktype > 0) continue;
                    }
                    var sysm = GlobalValues.GetData().FirstOrDefault<SysMaterialInfo>(x => x.materialtype == (int)MaterialTypeEnum.One);
                    if (sysm == null)
                    {
                        GlobalValues.TaskRemark(taskinfo, $"系统物料类型未配置：{(int)MaterialTypeEnum.One}信息！");
                        return;
                    }
                    string hosttasktype = $"{retvalue}";
                    if (hosttasktype == $"{(int)HostTaskTypeEnum.One}")
                    {
                        AreaAutomaticTypeFourOne(agvAreaTypeInfo, item,taskinfo, sysm);
                    }
                    if (hosttasktype == $"{(int)HostTaskTypeEnum.Two}")
                    {
                        AreaAutomaticTypeFourTwo(agvAreaTypeInfo, item,taskinfo, sysm);
                    }
                    if (hosttasktype == $"{(int)HostTaskTypeEnum.Three}")
                    {
                        AreaAutomaticTypeFourThree(agvAreaTypeInfo, item,taskinfo, sysm);
                    }
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"方法名-AreaAutomaticTypeThree：{ex.Message}");
            }
        }
        /// <summary>
        /// 涂布下料口找空轴
        /// </summary>
        /// <param name="agvAreaTypeInfo"></param>
        /// <param name="hostdevid"></param>
        /// <param name="hostTaskTypeEnum"></param>
        /// <param name="action"></param>
        private void AreaAutomaticTypeFourOne(AgvAreaTypeInfo agvAreaTypeInfo, AgvLocationInfo hostdevid, TaskInfo taskinfo,SysMaterialInfo sysm)
        {
            AgvLocationInfo devid = AreaAutomaticTypeFourE(agvAreaTypeInfo, agvAreaTypeInfo.areatype2,sysm,out string code);
            if (devid == null)
            {
                GlobalValues.TaskRemark(taskinfo, $"未找到合适取料缓存架");
                return;
            }

            string time = StringProcess.NowTime;
            taskinfo.actiontype = (int)ActionTypeEnum.Action2;
            taskinfo.tasktype = agvAreaTypeInfo.tasktype2;
            taskinfo.devidget = devid.devid;
            taskinfo.devidput = hostdevid.devid;
            taskinfo.code = code;

            hostdevid.remark = taskinfo.taskid;
            devid.remark = taskinfo.taskid;
            List<AgvLocationInfo> agvLocationInfos = new List<AgvLocationInfo>();
            agvLocationInfos.Add(hostdevid);
            agvLocationInfos.Add(devid);
            GlobalValues.GetData().Updates<TaskInfo, AgvLocationInfo>(taskinfo, agvLocationInfos);
        }
        /// <summary>
        /// 取空轴位置
        /// </summary>
        /// <param name="agvAreaTypeInfo"></param>
        /// <param name="areatype"></param>
        /// <param name="sysm"></param>
        /// <param name="code"></param>
        /// <returns></returns>
        private AgvLocationInfo AreaAutomaticTypeFourE(AgvAreaTypeInfo agvAreaTypeInfo,int areatype, SysMaterialInfo sysm,out string code)
        {
            AgvLocationInfo devid = null;
            code = null;
            var lists = GlobalValues.GetData().Query<AgvLocationInfo>(x => x.areatype == areatype && x.isenable).OrderBy(x => x.sort);
            foreach (var item in lists)
            {
                var task = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.taskid == item.remark);
                if (task != null)
                {
                    LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid}已被任务号：{task.taskid}占用");
                    break;
                }
                var tm = GlobalValues.GetData().FirstOrDefault<TaskMaterialInfo>(x => x.agvlocationinfoid == item.id);
                if (GlobalValues.GetSetting().IsHardWare)
                {
                    var points = GlobalValues.GetPoints(item);
                    if (points == null)
                    {
                        LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid}点位信息出现错误");
                        break;
                    }
                    var b = GlobalValues.ProcessPoint(points[0], ReadOrWriteType.Read, false, out object retvalue);
                    if (tm != null && tm.sysmaterialtype == sysm.sysmaterialtype && b == true)
                    {
                        devid = item;
                        code = tm?.code;
                        break;
                    }
                    else
                    {
                        if (tm == null && b == false)
                        {
                            continue;
                        }
                        else
                        {
                            LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid} 数据异常！");
                            break;
                        }
                    }

                }
                else
                {
                    if (tm != null && tm.sysmaterialtype == sysm.sysmaterialtype)
                    {
                        devid = item;
                        code = tm?.code;
                        break;
                    }
                    else
                    {
                        if (tm == null)
                        {
                            continue;
                        }
                        else
                        {
                            LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid} 数据异常！");
                            break;
                        }
                    }
                }
            }
            return devid;
        }
        /// <summary>
        /// 放满料位置
        /// </summary>
        /// <param name="agvAreaTypeInfo"></param>
        /// <param name="areatype"></param>
        /// <param name="sysm"></param>
        /// <param name="code"></param>
        /// <returns></returns>
        private AgvLocationInfo AreaAutomaticTypeFourF(AgvAreaTypeInfo agvAreaTypeInfo, int areatype, AgvLocationInfo hostdevid, SysMaterialInfo sysm, out string code)
        {
            AgvLocationInfo devid = null;
            code = null;
            var lists = GlobalValues.GetData().Query<AgvLocationInfo>(x => x.areatype == areatype&&x.sysmaterialtype== hostdevid.sysmaterialtype && x.isenable).OrderBy(x => x.sort);
            foreach (var item in lists)
            {
                var task = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.taskid == item.remark);
                if (task != null)
                {
                    LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid}已被任务号：{task.taskid}占用");
                    continue;
                }
                var tm = GlobalValues.GetData().FirstOrDefault<TaskMaterialInfo>(x => x.agvlocationinfoid == item.id);
                if (GlobalValues.GetSetting().IsHardWare)
                {
                    var points = GlobalValues.GetPoints(item);
                    if (points == null)
                    {
                        LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid}点位信息出现错误");
                        continue;
                    }
                    var b = GlobalValues.ProcessPoint(points[0], ReadOrWriteType.Read, true, out object retvalue);
                    if (tm == null && b == true)
                    {
                        devid = item;
                        code = tm?.code;
                        break;
                    }
                }
                else
                {
                    if (tm == null)
                    {
                        devid = item;
                        code = tm?.code;
                        break;
                    }
                }
            }
            return devid;
        }
        /// <summary>
        /// 涂布下料口下满料
        /// </summary>
        /// <param name="agvAreaTypeInfo"></param>
        /// <param name="hostdevid"></param>
        /// <param name="taskinfo"></param>
        /// <param name="sysm"></param>
        private void AreaAutomaticTypeFourTwo(AgvAreaTypeInfo agvAreaTypeInfo, AgvLocationInfo hostdevid, TaskInfo taskinfo, SysMaterialInfo sysm)
        {
            AgvLocationInfo devid = AreaAutomaticTypeFourF(agvAreaTypeInfo, agvAreaTypeInfo.areatype1, hostdevid,sysm, out string code);
            if (devid == null)
            {
                GlobalValues.TaskRemark(taskinfo, $"未找到合适放料缓存架");
                return;
            }
            string time = StringProcess.NowTime;
            TaskMaterialInfo taskMaterialInfo = new TaskMaterialInfo()
            {
                code=time,
                sysmaterialtype=hostdevid.sysmaterialtype,
                createtime=time,
            };
            taskinfo.actiontype = (int)ActionTypeEnum.Action1;
            taskinfo.tasktype = agvAreaTypeInfo.tasktype1;
            taskinfo.devidget = hostdevid.devid;
            taskinfo.devidput = devid.devid;
            taskinfo.code = taskMaterialInfo.code;

            hostdevid.remark = taskinfo.taskid;
            devid.remark = taskinfo.taskid;
            List<AgvLocationInfo> agvLocationInfos = new List<AgvLocationInfo>();
            agvLocationInfos.Add(hostdevid);
            agvLocationInfos.Add(devid);
            GlobalValues.GetData().UpdatesAdd<TaskInfo, AgvLocationInfo, TaskMaterialInfo>(taskinfo, agvLocationInfos, taskMaterialInfo);
        }
        /// <summary>
        /// 涂布下料口换料
        /// </summary>
        /// <param name="agvAreaTypeInfo"></param>
        /// <param name="hostdevid"></param>
        /// <param name="taskinfo"></param>
        /// <param name="sysm"></param>
        private void AreaAutomaticTypeFourThree(AgvAreaTypeInfo agvAreaTypeInfo, AgvLocationInfo hostdevid, TaskInfo taskinfo, SysMaterialInfo sysm)
        {
            AgvLocationInfo devidget = AreaAutomaticTypeFourE(agvAreaTypeInfo, agvAreaTypeInfo.areatype2, sysm, out string code1);
            if (devidget == null)
            {
                GlobalValues.TaskRemark(taskinfo, $"未找到合适取料缓存架");
                return;
            }

            AgvLocationInfo devidput = AreaAutomaticTypeFourF(agvAreaTypeInfo, agvAreaTypeInfo.areatype1, hostdevid, sysm, out string code);
            if (devidput == null)
            {
                GlobalValues.TaskRemark(taskinfo, $"未找到合适放料缓存架");
                return;
            }
            string time = StringProcess.NowTime;
            TaskMaterialInfo taskMaterialInfo = new TaskMaterialInfo()
            {
                code = time,
                sysmaterialtype = hostdevid.sysmaterialtype,
                createtime = time,
            };
            
            taskinfo.actiontype = (int)ActionTypeEnum.Action4;
            taskinfo.tasktype = agvAreaTypeInfo.tasktype5;
            taskinfo.tasktype1 = agvAreaTypeInfo.tasktype6;
            taskinfo.devidget = devidget.devid;
            taskinfo.devidgetput = hostdevid.devid;
            taskinfo.devidput = devidput.devid;
            taskinfo.code = taskMaterialInfo.code;

            hostdevid.remark = taskinfo.taskid;
            devidget.remark = taskinfo.taskid;
            devidput.remark = taskinfo.taskid;
            List<AgvLocationInfo> agvLocationInfos = new List<AgvLocationInfo>();
            agvLocationInfos.Add(hostdevid);
            agvLocationInfos.Add(devidget);
            agvLocationInfos.Add(devidput);
            GlobalValues.GetData().UpdatesAdd<TaskInfo, AgvLocationInfo, TaskMaterialInfo>(taskinfo, agvLocationInfos, taskMaterialInfo);
        }

        /// <summary>
        /// 辊压下料小极卷库或输送线取空托盘
        /// </summary>
        /// <param name="agvAreaTypeInfo"></param>
        private void AreaAutomaticTypeSeven(AgvAreaTypeInfo agvAreaTypeInfo)
        {
            try
            {
                var lists= GlobalValues.GetData().Query<AgvLocationInfo>(x => x.areatype== agvAreaTypeInfo.areatype && x.isenable);
                foreach (var item in lists)
                {
                  
                    var tm = GlobalValues.GetData().FirstOrDefault<TaskMaterialInfo>(x => x.agvlocationinfoid == item.id);
                    if (tm != null)
                    {
                        LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid}存在物料信息");
                        continue;
                    }
                    if (GlobalValues.GetSetting().IsHardWare)
                    {
                        var points = GlobalValues.GetPoints(item);
                        if (points == null)
                        {
                            LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid}点位信息出现错误");
                            continue;
                        }
                        bool ovalue = false;
                        var b = GlobalValues.ProcessPoint(points[0], ReadOrWriteType.Read, ovalue, out object retvalue);
                        if (b != true)
                        {
                            LogClass.PushRecord($"区域：{agvAreaTypeInfo.remark}-设备：{item.devid}当前点位状态：{retvalue}");
                            continue;
                        }
                    }
                    var taskinfo = GlobalValues.GetData().FirstOrDefault<TaskInfo>(x => x.taskid == item.remark);
                    if (taskinfo == null)
                    {
                        string time = StringProcess.NowTime;
                        taskinfo = new TaskInfo()
                        {
                            taskid = $"{item.devid}-{time}",
                            automatictype = agvAreaTypeInfo.automatictype,
                            actiontype = (int)ActionTypeEnum.Action2,
                            maptype = agvAreaTypeInfo.maptype,
                            areatype = agvAreaTypeInfo.areatype,
                            devid = item.devid,
                            createtime = time,
                        };
                        item.remark = taskinfo.taskid;
                        GlobalValues.GetData().UpdateAdd<AgvLocationInfo,TaskInfo>(item,taskinfo);
                        continue;
                    }
                    else
                    {
                        if (taskinfo.tasktype > 0) continue;
                    }
                    if (taskinfo.isapply) continue;
                    var sysm = GlobalValues.GetData().FirstOrDefault<SysMaterialInfo>(x => x.materialtype == (int)MaterialTypeEnum.One);
                    if (sysm == null)
                    {
                        GlobalValues.TaskRemark(taskinfo, $"未找到系统配置物料类型：{(int)MaterialTypeEnum.One}数据！");
                        return;
                    }
                    RequestInOutClass requestInOutClass = new RequestInOutClass()
                    {
                        floor = agvAreaTypeInfo.reqsource,
                        yinyang = agvAreaTypeInfo.warehouse,
                        inout = (int)WMSInOut.Two,
                        taskid = taskinfo.taskid,
                        materialtype = sysm.sysmaterialtype,
                        materialname = sysm.sysmaterialtype,
                    };
                    string msg = null;
                    var isture = GlobalValues.GetInterfaceUseClass().WritePostOrGet(true, (int)InterfaceEnum.WMSRequestInOut, requestInOutClass, ref msg);
                    if (isture)
                    {
                        ResultClass resultClass = JsonConvert.DeserializeObject<ResultClass>(msg);
                        if (resultClass.code)
                        {
                            taskinfo.isapply = true;
                            GlobalValues.GetData().Update<TaskInfo>(taskinfo);
                        }
                        else
                        {
                            GlobalValues.TaskRemark(taskinfo, msg);
                        }
                    }
                    else
                    {
                        GlobalValues.TaskRemark(taskinfo, msg);
                    }
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"方法名-AreaAutomaticTypeSeven：{ex.Message}");
            }
        }
        #endregion
        #endregion
    }
}
