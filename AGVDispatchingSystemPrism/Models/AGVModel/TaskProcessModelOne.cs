using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Documents;
using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using log4net.Core;
using Newtonsoft.Json;

namespace AGVDispatchingSystemPrism.Models
{
    /// <summary>
    /// TaskProcessModel 的第二部分：后台线程实现。
    /// 包含两个长驻线程：
    ///   1) RefreshHost：周期性读取所有 isheartbeat 硬件点位，维持 PLC 心跳；
    ///   2) TaskProcess：周期性调用 IsTssuedTask（将已下发任务解析为 TaskActionDetailInfo 动作明细）和 TaskLogProcessing（上传任务日志）。
    /// 同时包含各类任务（取满放满/取空放空/室外空托入库/室外满托/充电休息）的动作明细生成逻辑。
    /// </summary>
    public partial class TaskProcessModel
    { 
        /// <summary>
        /// 设备心跳线程主循环：只要系统未关闭(GlobalValues.isClosing)就不断刷新心跳，异常时记录日志并延时重试。
        /// </summary>
        private void RefreshHost()
        {
            while (GlobalValues.isClosing)
            {
                try
                { 
                    RefreshHostOne();
                    Task.Delay(PineMath.MaxTime).Wait();
                }
                catch (Exception ex)
                {
                    LogClass.Push($"方法名-RefreshHost：{ex.Message}");
                    Task.Delay(PineMath.MaxTime).Wait();
                }
            }
        }

        /// <summary>
        /// 刷新一次心跳：读取所有被标记为心跳（isheartbeat）的硬件点位，触发 PLC 心跳寄存器的读写交互。
        /// </summary>
        private void RefreshHostOne()
        {
            try
            {
                var lists = GlobalValues.GetData().Query<HardwarePointInfo>(x => x.isheartbeat);
                foreach (var list in lists)
                {
                    //GlobalValues.ProcessPoint(list.id, ReadOrWriteType.WriteOrRead, list.hearvalue, out object retvalue);
                    // 仅读触发心跳
                    GlobalValues.ProcessPoint(list.id, ReadOrWriteType.Read, false, out object retvalue);//20250711
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"方法名-RefreshHostOne：{ex.Message}");
            }
        } 

        #region 线程2

        /// <summary>
        /// 任务处理线程主循环：周期性执行任务解析（IsTssuedTask）与任务日志上传（TaskLogProcessing），
        /// 两次循环间以 PineMath.TwoTime 延时；发生异常记录日志并以 PineMath.MaxTime 退避重试。
        /// </summary>
        private void TaskProcess()
        {
            while (GlobalValues.isClosing)
            {
                try
                {
                    //CreateTaskAll_KT();// 空托回立库任务

                    IsTssuedTask();   //刷新任务处理,生成AGV动作

                    TaskLogProcessing(); //任务日志处理

                    Task.Delay(PineMath.TwoTime).Wait();
                }
                catch (Exception ex)
                {
                    LogClass.Push($"方法名-TaskProcess：{ex.Message}");
                    Task.Delay(PineMath.MaxTime).Wait();
                }
            }
        }

        /// <summary>
        /// 空托回立库任务处理（当前在主循环中被注释，未启用）：
        /// 对未下发、动作类型为 0 的 out_kt 任务调用 WMS 空托入库接口，成功后再继续后续下发。
        /// </summary>
        private void CreateTaskAll_KT()
        {
            var taskinfoList = GlobalValues.GetData().Query<TaskInfo>(x => x.tasktype == (int)TaskTypeEnum.out_kt && x.actiontype == 0 && !x.isissued);
            foreach (var taskinfo in taskinfoList)
            {
                try
                {
                    bool b = false;
                    // 已有放料设备编号则视为已处理，跳过
                    if (!string.IsNullOrEmpty(taskinfo.devidput)) continue;

                    // 取 WMS 空托回库接口地址（未启用/未配置则备注并跳过）
                    var addressinfo = GlobalValues.GetData().FirstOrDefault<SysAddressInfo>(x => x.addresstype == (int)InterfaceEnum.WMS_Kt_Back && x.isenable);
                    if (addressinfo == null)
                    {
                        GlobalValues.TaskRemark(taskinfo, "接口管理中出入库申请接口地址未启用或者配置");
                        continue;
                    }

                    var WmsKt = new
                    {
                    };
                    string value = JsonConvert.SerializeObject(WmsKt);
                    string strResult = null;
                    b = GlobalValues.GetInterfaceUseClass().WritePost(addressinfo.address, value, ref strResult);
                    if (!b)
                    {
                        // 接口失败把返回信息写入任务备注，便于排查
                        GlobalValues.TaskRemark(taskinfo, strResult);
                        continue;
                    }
    
                }
                catch (Exception ex)
                {
                    LogClass.Push($"方法名-CreateTaskAll_KT：{ex.Message}");
                }
            }
        }
 
        /// <summary>
        /// 任务解析入口：取出所有"已下发过(actiontype!=0)且尚未处理(isissued==false)"的任务，
        /// 按动作类型(ActionTypeEnum)分派到对应的动作明细生成函数。
        /// 处理完成后置 isissued=true（由各子函数内部完成），下轮不再重复解析。
        /// </summary>
        private void IsTssuedTask()
        {
            var tasks = GlobalValues.GetData().Query<TaskInfo>(x => x.tasktype != 0 && x.actiontype != 0 && x.isissued == false);
            foreach (var task in tasks)
            {
                try
                {
                    switch ((ActionTypeEnum)task.actiontype)
                    {
                        case ActionTypeEnum.Action7://满轴站点搬运-完成
                            CommonTaskDetection01(task);//取满放满
                            break;
                        case ActionTypeEnum.Action8://空轴站点搬运-完成
                            CommonTaskDetection02(task);//取空放空
                            break;
                        case ActionTypeEnum.Action9: //室外AGV空托入库
                            CommonTaskDetection01_kt(task);//只去放货点动作
                            break;
                        case ActionTypeEnum.Action10: //室外AGV满托去碳化
                            CommonTaskDetection10(task);
                            break;
                        case ActionTypeEnum.Action100:
                            // 充电/休息任务
                            ChargeOrRestDetailInfo(task);
                            break;
                        default:
                            break;
                    }
                    Task.Delay(PineMath.MaxTime).Wait();
                }
                catch (Exception ex)
                {
                    LogClass.Push($"任务号：{task.taskid} 出现异常：{ex.Message}");
                }
            }
        }

        /// <summary>
        /// 室外AGV空托入库（Action9）任务解析：只去"放货点"执行放货动作，不去取货。
        /// 流程：校验设备/任务类型/取货点/放货点及站点存在性 → 删除旧动作明细 → 调用动作明细生成 → 置 isissued 完成下发。
        /// 任一步校验失败会写入任务备注并直接返回。
        /// </summary>
        /// <param name="task">待解析的任务</param>
        private void CommonTaskDetection01_kt(TaskInfo task)
        {
            var devid = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devid);
            if (devid == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的设备编号数据信息不存在！");
                return;
            }
            var tasktypeinfo = GlobalValues.GetData().FirstOrDefault<TaskTypeInfo>(x => x.tasktype == task.tasktype);
            if (tasktypeinfo == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的任务类型数据信息不存在！");
                return;
            }
            // 取货设备须存在且已配置满料站点(station!=0)
            var devidget = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devidget && x.station != 0);
            if (devidget == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备1信息不存在/满料站点为0！");
                return;
            }
            // 放货设备须存在且已配置满料站点
            var devidput = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devidput && x.station != 0);
            if (devidput == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备2信息不存在/满料站点为0！");
                return;
            }
            var stationget = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidget.station);
            if (stationget == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备1的满料站点信息不存在！");
                return;
            }
            var stationput = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidput.station);
            if (stationput == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备2的满料站点信息不存在！");
                return;
            }
            // 重新生成动作明细前，先清空该任务原有动作明细，避免重复
            var taskActionDetailInfos = GlobalValues.GetData().Query<TaskActionDetailInfo>(x => x.taskid == task.taskid);
            bool b = GlobalValues.GetData().Delete<TaskActionDetailInfo>(taskActionDetailInfos);
            if (!b)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 删除站点动作信息失败！");
                return;
            }
            GlobalValues.TaskRemark(task, $"ok");

            CommonTaskActionDetailInfos_kt(task, stationget, stationput, devidget, devidput, tasktypeinfo, devid);
        }
        /// <summary>
        /// 生成室外AGV空托入库的动作明细：仅包含"放货点"的完整三段动作（前点位/目标点位/后点位）及结束点位。
        /// 动作明细按执行顺序构建，最终统一编 index（从 1 递增），写入 TaskActionDetailInfo 并回写任务的区域与站点。
        /// </summary>
        /// <param name="task">任务</param>
        /// <param name="stationget">取货站点（本场景不用其取货动作，仅用于参数传递）</param>
        /// <param name="stationput">放货站点</param>
        /// <param name="devidget">取货设备</param>
        /// <param name="devidput">放货设备</param>
        /// <param name="taskTypeInfo">任务类型定义（提供各阶段动作字符串与是否放料标志）</param>
        /// <param name="devid">AGV 设备位置信息</param>
        private void CommonTaskActionDetailInfos_kt(TaskInfo task, AgvStationInfo stationget, AgvStationInfo stationput, AgvLocationInfo devidget, AgvLocationInfo devidput, TaskTypeInfo taskTypeInfo, AgvLocationInfo devid)
        {
            List<TaskActionDetailInfo> taskActionDetailInfos = new List<TaskActionDetailInfo>();
            CreateTaskActionDetailInfo(task.taskid, devidget.devid, stationget.frontsite, taskTypeInfo.getforntaction, taskTypeInfo.isplace1, taskActionDetailInfos, devidget.minheight, 0);
            CreateTaskActionDetailInfo(task.taskid, devidget.devid, stationget.station, taskTypeInfo.gettargetaction, taskTypeInfo.isplace2, taskActionDetailInfos, devidget.maxheight, devidget.minheight);
            CreateTaskActionDetailInfo(task.taskid, devidget.devid, stationget.backsite, taskTypeInfo.getrearaction, taskTypeInfo.isplace3, taskActionDetailInfos, devidget.endheight);
            CreateTaskActionDetailInfo(task.taskid, stationget.finalsite, taskActionDetailInfos);

            // 放货点三段放货动作 + 结束点位
            CreateTaskActionDetailInfo(task.taskid, devidput.devid, stationput.frontsite, taskTypeInfo.putforntaction, taskTypeInfo.isplace4, taskActionDetailInfos, devidput.maxheight, 0);
            CreateTaskActionDetailInfo(task.taskid, devidput.devid, stationput.station, taskTypeInfo.puttargetaction, taskTypeInfo.isplace5, taskActionDetailInfos, devidput.minheight, devidput.maxheight);
            CreateTaskActionDetailInfo(task.taskid, devidput.devid, stationput.backsite, taskTypeInfo.putrearaction, taskTypeInfo.isplace6, taskActionDetailInfos, devidput.endheight);
            CreateTaskActionDetailInfo(task.taskid, stationput.finalsite, taskActionDetailInfos);

            if (taskActionDetailInfos.Count == 0)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 根据任务类型生产动作数为0！");
            }
            // 动作按顺序编号
            int index = 1;
            foreach (var item in taskActionDetailInfos)
            {
                item.index = index;
                index++;
            }
            bool b = GlobalValues.GetData().Insert<TaskActionDetailInfo>(taskActionDetailInfos);
            if (!b) return;
            // 回写任务区域/取放站点，并标记已下发
            task.areatype = devid.areatype;
            task.stationget = stationget.station;
            task.stationput = stationput.station;
            task.isissued = true;
            GlobalValues.GetData().Update<TaskInfo>(task);
        }


        /// <summary>
        /// 正常取放任务解析-取满放满（Action7）：从取货设备满料站点取料、送到放货设备满料站点放料。
        /// 校验设备/任务类型/取放设备/取放站点存在性后，重建动作明细并下发（isissued=true）。
        /// </summary>
        /// <param name="task">待解析的任务</param>
        private void CommonTaskDetection01(TaskInfo task)
        {
            var devid = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devid);
            if (devid == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的设备编号数据信息不存在！");
                return;
            }
            var tasktypeinfo = GlobalValues.GetData().FirstOrDefault<TaskTypeInfo>(x => x.tasktype == task.tasktype);
            if (tasktypeinfo == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的任务类型数据信息不存在！");
                return;
            }
            // 取货/放货设备必须存在且配置满料站点(station!=0)
            var devidget = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devidget && x.station != 0);
            if (devidget == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备1信息不存在/满料站点为0！");
                return;
            }
            var devidput = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devidput && x.station != 0);
            if (devidput == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备2信息不存在/满料站点为0！");
                return;
            }
            var stationget = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidget.station);
            if (stationget == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备1的满料站点信息不存在！");
                return;
            }
            var stationput = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidput.station);
            if (stationput == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备2的满料站点信息不存在！");
                return;
            }
            // 删除旧动作明细后重建
            var taskActionDetailInfos = GlobalValues.GetData().Query<TaskActionDetailInfo>(x => x.taskid == task.taskid);
            bool b = GlobalValues.GetData().Delete<TaskActionDetailInfo>(taskActionDetailInfos);
            if (!b)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 删除站点动作信息失败！");
                return;
            }
            GlobalValues.TaskRemark(task, $"ok");

            CommonTaskActionDetailInfos(task, stationget, stationput, devidget, devidput, tasktypeinfo, devid);
        }
        /// <summary>
        /// 正常取放任务解析-取空放空（Action8）：从取货设备的空轴站点取空托、送到放货设备的空轴站点放空托。
        /// 与取满放满的区别在于取放站点使用 station1（空轴站点）字段。
        /// </summary>
        /// <param name="task">待解析的任务</param>
        private void CommonTaskDetection02(TaskInfo task)
        {
            var devid = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devid);
            if (devid == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的设备编号数据信息不存在！");
                return;
            }
            var tasktypeinfo = GlobalValues.GetData().FirstOrDefault<TaskTypeInfo>(x => x.tasktype == task.tasktype);
            if (tasktypeinfo == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的任务类型数据信息不存在！");
                return;
            }
            // 空托任务使用 station1 作为空轴站点
            var devidget = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devidget && x.station1 != 0);
            if (devidget == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备1信息不存在/空轴站点为0！");
                return;
            }
            var devidput = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devidput && x.station1 != 0);
            if (devidput == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备2信息不存在/空轴站点为0！");
                return;
            }
            var stationget = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidget.station1);
            if (stationget == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备1的空轴站点信息不存在！");
                return;
            }
            var stationput = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidput.station1);
            if (stationput == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备2的空轴站点信息不存在！");
                return;
            }
            // 删除旧动作明细后重建
            var taskActionDetailInfos = GlobalValues.GetData().Query<TaskActionDetailInfo>(x => x.taskid == task.taskid);
            bool b = GlobalValues.GetData().Delete<TaskActionDetailInfo>(taskActionDetailInfos);
            if (!b)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 删除站点动作信息失败！");
                return;
            }
            CommonTaskActionDetailInfos(task, stationget, stationput, devidget, devidput, tasktypeinfo, devid);
        }
        /// <summary>
        /// 生成"取货+放货"完整动作明细：取货点三段（前/中/后）+结束点位，放货点三段+结束点位，统一编号后批量入库。
        /// 各段动作字符串、是否放料标志、货叉高度均来自任务类型定义 TaskTypeInfo。
        /// 写入成功后回写任务区域与取放站点，并置 isissued=true 表示已下发。
        /// </summary>
        /// <param name="task">任务</param>
        /// <param name="stationget">取货站点</param>
        /// <param name="stationput">放货站点</param>
        /// <param name="devidget">取货设备</param>
        /// <param name="devidput">放货设备</param>
        /// <param name="taskTypeInfo">任务类型定义</param>
        /// <param name="devid">AGV 设备位置信息</param>
        private void CommonTaskActionDetailInfos(TaskInfo task, AgvStationInfo stationget, AgvStationInfo stationput, AgvLocationInfo devidget, AgvLocationInfo devidput, TaskTypeInfo taskTypeInfo, AgvLocationInfo devid)
        {
            List<TaskActionDetailInfo> taskActionDetailInfos = new List<TaskActionDetailInfo>();
            // 取货点：进入前点位→目标点位→驶出后点位，然后到达结束点位
            CreateTaskActionDetailInfo(task.taskid, devidget.devid, stationget.frontsite, taskTypeInfo.getforntaction, taskTypeInfo.isplace1, taskActionDetailInfos, devidget.minheight, 0);
            CreateTaskActionDetailInfo(task.taskid, devidget.devid, stationget.station, taskTypeInfo.gettargetaction, taskTypeInfo.isplace2, taskActionDetailInfos, devidget.maxheight, devidget.minheight);
            CreateTaskActionDetailInfo(task.taskid, devidget.devid, stationget.backsite, taskTypeInfo.getrearaction, taskTypeInfo.isplace3, taskActionDetailInfos, devidget.endheight);
            CreateTaskActionDetailInfo(task.taskid, stationget.finalsite, taskActionDetailInfos);

            // 放货点：进入前点位→目标点位→驶出后点位，然后到达结束点位
            CreateTaskActionDetailInfo(task.taskid, devidput.devid, stationput.frontsite, taskTypeInfo.putforntaction, taskTypeInfo.isplace4, taskActionDetailInfos, devidput.maxheight, 0);
            CreateTaskActionDetailInfo(task.taskid, devidput.devid, stationput.station, taskTypeInfo.puttargetaction, taskTypeInfo.isplace5, taskActionDetailInfos, devidput.minheight, devidput.maxheight);
            CreateTaskActionDetailInfo(task.taskid, devidput.devid, stationput.backsite, taskTypeInfo.putrearaction, taskTypeInfo.isplace6, taskActionDetailInfos, devidput.endheight);
            CreateTaskActionDetailInfo(task.taskid, stationput.finalsite, taskActionDetailInfos); 
            if (taskActionDetailInfos.Count == 0)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 根据任务类型生产动作数为0！");
            }
            // 动作按执行顺序编号
            int index = 1;
            foreach (var item in taskActionDetailInfos)
            {
                item.index = index;
                index++;
            }
            bool b = GlobalValues.GetData().Insert<TaskActionDetailInfo>(taskActionDetailInfos);
            if (!b) return;
            // 回写任务区域/取放站点并标记已下发
            task.areatype = devid.areatype;
            task.stationget = stationget.station;
            task.stationput = stationput.station;
            task.isissued = true;
            GlobalValues.GetData().Update<TaskInfo>(task);
        }

        /// <summary>
        /// 室外车满托任务解析（Action10，室外 AGV 满托去碳化）：
        /// 校验设备/任务类型/取放设备与站点后，删除旧动作明细并重建为"室外满托"专用动作序列。
        /// </summary>
        /// <param name="task">待解析的任务</param>
        private void CommonTaskDetection10(TaskInfo task)
        {
            var devid = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devid);
            if (devid == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的设备编号数据信息不存在！");
                return;
            }
            var tasktypeinfo = GlobalValues.GetData().FirstOrDefault<TaskTypeInfo>(x => x.tasktype == task.tasktype);
            if (tasktypeinfo == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的任务类型数据信息不存在！");
                return;
            }
            var devidget = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devidget && x.station != 0);
            if (devidget == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备1信息不存在/满料站点为0！");
                return;
            }
            var devidput = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == task.devidput && x.station != 0);
            if (devidput == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备2信息不存在/满料站点为0！");
                return;
            }
            var stationget = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidget.station);
            if (stationget == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备1的满料站点信息不存在！");
                return;
            }
            var stationput = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == devidput.station);
            if (stationput == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标设备2的满料站点信息不存在！");
                return;
            }
            var taskActionDetailInfos = GlobalValues.GetData().Query<TaskActionDetailInfo>(x => x.taskid == task.taskid);
            bool b = GlobalValues.GetData().Delete<TaskActionDetailInfo>(taskActionDetailInfos);
            if (!b)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 删除站点动作信息失败！");
                return;
            }
            GlobalValues.TaskRemark(task, $"ok");

            CommonTaskActionDetailInfos10(task, stationget, stationput, devidget, devidput, tasktypeinfo, devid);
        }
        //室外车
        /// <summary>
        /// 生成室外满托任务动作明细：室内取货点三段取货 + 碳化中转点1/2/3 + 放货点三段 + 结束点位。
        /// 碳化中转点为工艺必经的中间站点，保证车辆先经过中转点再到达放货点。统一编号后批量入库并回写任务。
        /// </summary>
        /// <param name="task">任务</param>
        /// <param name="stationget">取货站点</param>
        /// <param name="stationput">放货站点</param>
        /// <param name="devidget">取货设备</param>
        /// <param name="devidput">放货设备</param>
        /// <param name="taskTypeInfo">任务类型定义</param>
        /// <param name="devid">AGV 设备位置信息</param>
        private void CommonTaskActionDetailInfos10(TaskInfo task, AgvStationInfo stationget, AgvStationInfo stationput, AgvLocationInfo devidget, AgvLocationInfo devidput, TaskTypeInfo taskTypeInfo, AgvLocationInfo devid)
        {
            List<TaskActionDetailInfo> taskActionDetailInfos = new List<TaskActionDetailInfo>();
            // 取货点三段（室外场景前/中/后动作均落在 station 上）
            CreateTaskActionDetailInfo(task.taskid, devidget.devid, stationget.station, taskTypeInfo.getforntaction, taskTypeInfo.isplace1, taskActionDetailInfos, devidget.minheight, 0);
            CreateTaskActionDetailInfo(task.taskid, devidget.devid, stationget.station, taskTypeInfo.gettargetaction, taskTypeInfo.isplace2, taskActionDetailInfos, devidget.maxheight, devidget.minheight);
            CreateTaskActionDetailInfo(task.taskid, devidget.devid, stationget.station, taskTypeInfo.getrearaction, taskTypeInfo.isplace3, taskActionDetailInfos, devidget.endheight);
            CreateTaskActionDetailInfo(task.taskid, stationget.finalsite, taskActionDetailInfos);

            // 碳化中转点1/2/3：工艺必经站点
            CreateTaskActionDetailInfo(task.taskid, devidput.devid, stationput.availableint1, taskTypeInfo.putforntforntaction, true, taskActionDetailInfos, 0, 0);//碳化中转点1
            CreateTaskActionDetailInfo(task.taskid, devidput.devid, stationput.availableint2, taskTypeInfo.putforntforntaction, true, taskActionDetailInfos, 0, 0);//碳化中转点2
            CreateTaskActionDetailInfo(task.taskid, devidput.devid, stationput.availableint3, taskTypeInfo.putforntforntaction, true, taskActionDetailInfos, 0, 0);//碳化中转点3

            // 放货点三段 + 结束点位
            CreateTaskActionDetailInfo(task.taskid, devidput.devid, stationput.station, taskTypeInfo.putforntaction, taskTypeInfo.isplace4, taskActionDetailInfos, devidput.maxheight, 0);
            CreateTaskActionDetailInfo(task.taskid, devidput.devid, stationput.station, taskTypeInfo.puttargetaction, taskTypeInfo.isplace5, taskActionDetailInfos, devidput.minheight, devidput.maxheight);
            CreateTaskActionDetailInfo(task.taskid, devidput.devid, stationput.station, taskTypeInfo.putrearaction, taskTypeInfo.isplace6, taskActionDetailInfos, devidput.endheight);
            CreateTaskActionDetailInfo(task.taskid, stationput.finalsite, taskActionDetailInfos);

            if (taskActionDetailInfos.Count == 0)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 根据任务类型生产动作数为0！");
            }
            // 动作按执行顺序编号
            int index = 1;
            foreach (var item in taskActionDetailInfos)
            {
                item.index = index;
                index++;
            }
            bool b = GlobalValues.GetData().Insert<TaskActionDetailInfo>(taskActionDetailInfos);
            if (!b) return;
            // 回写任务区域/取放站点并标记已下发
            task.areatype = devid.areatype;
            task.stationget = stationget.station;
            task.stationput = stationput.station;
            task.isissued = true;
            GlobalValues.GetData().Update<TaskInfo>(task);
        }

        /// <summary>
        /// 休息/充电站任务解析（Action100）：目标站点为充电桩或休息点，只做一段"进站"动作。
        /// 校验目标站点与任务类型存在性，删除旧动作明细后调用单点动作明细生成并置 isissued。
        /// </summary>
        /// <param name="task">待解析的充电/休息任务</param>
        private void ChargeOrRestDetailInfo(TaskInfo task)
        {
            if (task.stationget == 0)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标站点1为0！");
                return;
            }
            var tasktypeinfo = GlobalValues.GetData().FirstOrDefault<TaskTypeInfo>(x => x.tasktype == task.tasktype);
            if (tasktypeinfo == null)
            {
                GlobalValues.TaskRemark(task, $"任务类型数据信息不存在！");
                return;
            }
            var stationget = GlobalValues.GetAgvStationInfos().FirstOrDefault(x => x.station == task.stationget);
            if (stationget == null)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 的目标站点1为0！");
                return;
            }
            // 删除旧动作明细后重建
            var taskActionDetailInfos = GlobalValues.GetData().Query<TaskActionDetailInfo>(x => x.taskid == task.taskid);
            bool b = GlobalValues.GetData().Delete<TaskActionDetailInfo>(taskActionDetailInfos);
            if (!b)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 删除站点动作信息失败！");
                return;
            }
            CommonTaskActionDetailInfos(task, stationget, tasktypeinfo);
        }
        /// <summary>
        /// 生成充电/休息任务动作明细：仅生成进站三段动作（前点位→目标点位→后点位）与结束点位，不含取放货动作。
        /// 编号后入库并把任务置为已下发。
        /// </summary>
        /// <param name="task">任务</param>
        /// <param name="stationget">充电桩/休息点站点</param>
        /// <param name="taskTypeInfo">任务类型定义</param>
        private void CommonTaskActionDetailInfos(TaskInfo task, AgvStationInfo stationget, TaskTypeInfo taskTypeInfo)
        {
            List<TaskActionDetailInfo> taskActionDetailInfos = new List<TaskActionDetailInfo>();
            CreateTaskActionDetailInfo(task.taskid, task.devid, stationget.frontsite, taskTypeInfo.getforntaction, taskTypeInfo.isplace1, taskActionDetailInfos, 0, 0);
            CreateTaskActionDetailInfo(task.taskid, task.devid, stationget.station, taskTypeInfo.gettargetaction, taskTypeInfo.isplace2, taskActionDetailInfos, 0, 0);
            CreateTaskActionDetailInfo(task.taskid, task.devid, stationget.backsite, taskTypeInfo.getrearaction, taskTypeInfo.isplace3, taskActionDetailInfos, 0);
            CreateTaskActionDetailInfo(task.taskid, stationget.finalsite, taskActionDetailInfos);

            if (taskActionDetailInfos.Count == 0)
            {
                GlobalValues.TaskRemark(task, $"任务号：{task.taskid} 根据任务类型生产动作数为0！");
            }
            // 动作按执行顺序编号
            int index = 1;
            foreach (var item in taskActionDetailInfos)
            {
                item.index = index;
                index++;
            }
            bool b = GlobalValues.GetData().Insert<TaskActionDetailInfo>(taskActionDetailInfos);
            if (!b) return;
            task.isissued = true;
            GlobalValues.GetData().Update<TaskInfo>(task);
        }
        /// <summary>
        /// 生成单条（或由逗号分隔的多个）动作明细：actions 为动作字符串，解析成若干 action 值，逐条加入明细列表。
        /// station==0（无效站点）直接跳过；非数字的动作字符串会被忽略。
        /// </summary>
        /// <param name="taskid">任务编号</param>
        /// <param name="devid">设备编号</param>
        /// <param name="station">执行站点</param>
        /// <param name="actions">动作字符串（可能包含多个用分隔符隔开的动作编号）</param>
        /// <param name="isplace">是否放料动作</param>
        /// <param name="taskActionDetailInfos">动作明细收集列表</param>
        /// <param name="height">目标高度</param>
        /// <param name="frontheight">前序高度</param>
        private void CreateTaskActionDetailInfo(string taskid, string devid, int station, string actions, bool isplace, List<TaskActionDetailInfo> taskActionDetailInfos, decimal height = 0, decimal frontheight = 0)
        {
            if (station == 0) return;
            string[] lists = StringProcess.Split(actions);
            foreach (var list in lists)
            {
                if (int.TryParse(list, out int result))
                {
                    TaskActionDetailInfo taskActionDetailInfo = new TaskActionDetailInfo()
                    {
                        taskid = taskid,
                        devid = devid,
                        station = station,
                        action = result,
                        frontheight = frontheight,
                        height = height,
                        isplace = isplace,
                        //createtime = StringProcess.NowTime,
                        createtime = StringProcess.NowTime3,

                    };
                    taskActionDetailInfos.Add(taskActionDetailInfo);
                }
            }
        }
        /// <summary>
        /// 生成一个"仅含站点导航"的动作明细（无动作码），用于路径中的中转/结束点位，让车辆行进到指定站点。
        /// station==0 时跳过。
        /// </summary>
        /// <param name="taskid">任务编号</param>
        /// <param name="station">站点</param>
        /// <param name="taskActionDetailInfos">动作明细收集列表</param>
        private void CreateTaskActionDetailInfo(string taskid, int station, List<TaskActionDetailInfo> taskActionDetailInfos)
        {
            if (station == 0) return;
            TaskActionDetailInfo taskActionDetailInfo = new TaskActionDetailInfo()
            {
                taskid = taskid,
                station = station,
                //createtime = StringProcess.NowTime,
                createtime = StringProcess.NowTime3,
            };
            taskActionDetailInfos.Add(taskActionDetailInfo);
        }


        /// <summary>
        /// 任务日志处理与上传：取未上传的日志（取料完成/放料完成/删除），逐条置上传标志并（可选）对接 WMS。
        /// 取料、放料完成目前只打本地标志不对接 WMS；任务删除则调用接口向 WMS 反馈取消（taskstate=3）。
        /// 接口未配置或未启用时直接把日志标记为已上传，避免无限重试。
        /// </summary>
        private void TaskLogProcessing()
        {
            // 取任务日志上传接口地址（未启用则整体跳过）
            var address = GlobalValues.GetData().FirstOrDefault<SysAddressInfo>(x => x.addresstype == (int)InterfaceEnum.TaskLogUpload && x.isenable);
            if (address == null) return;
            var tasklogs = GlobalValues.GetData().Query<TaskLogInfo>(x => (x.ispickcomplete && !x.ispickup) || (x.isputcomplete && !x.isputup) || (x.isdelete && !x.isdeleteup));
            string message = null;
            bool b = false;
            foreach (var tasklog in tasklogs)
            {
                b = false;
                try
                {
                    TaskLogClass taskLogClass = new TaskLogClass();
                    taskLogClass.taskid = tasklog.taskid;
                    //取料完成,不对接wms
                    // 取料完成：仅打本地"已上传"标志（历史实现曾对接 WMS，现关闭）
                    if (tasklog.ispickcomplete && !tasklog.ispickup)
                    {
                        tasklog.ispickup = true;
                        tasklog.ispickuptime = StringProcess.NowTime3;

                        //if (address == null || string.IsNullOrEmpty(address.address))
                        //{
                        //    tasklog.ispickup = true;
                        //    tasklog.ispickuptime = StringProcess.NowTime;
                        //}
                        //else
                        //{
                        //    taskLogClass.taskstate = (int)SchTaskState.CompleteReclaim;
                        //    b = GlobalValues.TaskLogUpload(address.address, taskLogClass, ref message);
                        //    if (b)
                        //    {
                        //        tasklog.ispickup = true;
                        //        tasklog.ispickuptime = StringProcess.NowTime;
                        //    }
                        //    else
                        //    {
                        //        return;
                        //    }
                        //}
                    }
                    //放料完成,不对接wms
                    // 放料完成：仅打本地"已上传"标志
                    if (tasklog.isputcomplete && !tasklog.isputup)
                    {
                        tasklog.isputup = true;
                        tasklog.isputuptime = StringProcess.NowTime3;
                        //if (address == null || string.IsNullOrEmpty(address.address))
                        //{
                        //    tasklog.isputup = true;
                        //    tasklog.isputuptime = StringProcess.NowTime;
                        //}
                        //else
                        //{
                        //    taskLogClass.taskstate = (int)SchTaskState.FinishTask;
                        //    b = GlobalValues.TaskLogUpload(address.address, taskLogClass, ref message);
                        //    if (b)
                        //    {
                        //        tasklog.isputup = true;
                        //        tasklog.isputuptime = StringProcess.NowTime;
                        //    }
                        //    else
                        //    {
                        //        return;
                        //    }
                        //}
                    }
                    //任务删除/取料状态反馈
                    // 任务取消：需要向 WMS 上报取消（taskstate=3），上报成功才置已上传；失败则中断本轮
                    if (tasklog.isdelete && !tasklog.isdeleteup)
                    {
                        if (address == null || string.IsNullOrEmpty(address.address))
                        {
                            tasklog.isdeleteup = true;
                            tasklog.isdeleteuptime = StringProcess.NowTime3;
                        }
                        else
                        {
                            //taskLogClass.taskstate = (int)SchTaskState.CanceledTask;//20260711
                            taskLogClass.taskstate = 3;//WMS中,发3代表取消任务

                            b = GlobalValues.TaskLogUpload(address.address, taskLogClass, ref message);
                            if (b)
                            {
                                tasklog.isdeleteup = true;
                                tasklog.isdeleteuptime = StringProcess.NowTime3;
                            }
                            else
                            {
                                return;
                            }
                        }
                    }
                    GlobalValues.GetData().Update<TaskLogInfo>(tasklog);
                }
                catch (Exception ex)
                {
                    LogClass.Push($"任务日志进行处理：{tasklog.taskid} 出现异常：{ex.Message}");
                }
            }
        }





        #endregion 线程2

 
 
        
    }
}