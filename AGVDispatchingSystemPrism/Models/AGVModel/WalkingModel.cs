using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Properties;
using DryIoc;
using log4net;
using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Documents;
using System.Windows.Media.Media3D;

namespace AGVDispatchingSystemPrism.Models
{
    public class WalkingModel
    {

        /// <summary>
        /// 记录时间的起始时间  20240413
        /// </summary>
        public DateTime startime { get; set; }

        /// <summary>
        /// AGVModel
        /// </summary>
        private AGVModel AGVModel;

        /// <summary>
        ///总共站点
        /// </summary>
        public List<int> Path_Total { get; set; } = new List<int>();

        /// <summary>
        /// 经过站点
        /// </summary>
        public List<int> Path_Passed { get; set; } = new List<int>();

        /// <summary>
        /// 未经过站点
        /// </summary>
        public List<int> Path_Left { get; set; } = new List<int>();

        public List<int> WalkingRoute { get; set; } = new List<int>();


        public List<StationPackage> walkingRoutePackage = new List<StationPackage>();


        public WalkingModel(AGVModel aGVModel)
        {
            this.AGVModel = aGVModel;
        }

        public void ReturnInitial()
        {
            Path_Total.Clear();
            Path_Passed.Clear();
            Path_Left.Clear();
            walkingRoutePackage.Clear();
            AGVModel.PathViewModel.PathClear();
        }


        #region 站点释放
        //20240702  新版
        private string lockDequeue = "WalkingModel";

        /// <summary>
        /// 无法释放前置站点
        /// </summary>
        /// <param name="AGVPreviousStation"></param>
        public void Dequeue(int AGVPreviousStation)
        {
            lock (lockDequeue)
            {
                try
                {
                    if (Path_Total.Count != 0)
                    {
                        StationPackage stationPackage = walkingRoutePackage.FirstOrDefault(x => x.station == AGVPreviousStation && x.isIssue && !x.isRelease);
                        if (stationPackage != null)
                        {
                            AGVModel.logclass.Push($"站点【{AGVPreviousStation}】!任务编号【{AGVModel.TaskInfo?.id}】");
                            var lists = walkingRoutePackage.Where(x => x.isIssue && !x.isRelease);
                            foreach (var list in lists)
                            {
                                if (list.station == AGVPreviousStation) break;
                                list.isRelease = true;
                                Path_Left.Remove(list.station);
                                Path_Passed.Add(list.station);
                            }
                            List<int> left = Path_Left.Take(GlobalValues.GetSetting().StationNumberDifference + 1).ToList();
                            GlobalValues.GetQueueModel().ReleaseStation(AGVModel.agvinfo.devid, left, Path_Passed);
                        }
                    }
                }
                catch (Exception ex)
                {
                    AGVModel.logclass.Push($"释放当前站点【{AGVPreviousStation}】之前站点报错【{ex.Message}】!");
                }
            }
        }
        #endregion
        public void Enqueue(StationPackage stationPackage)
        {
            lock (lockDequeue)
            {
                stationPackage.isIssue = true;
            }
        }
        public List<int> TaskObjPath(int aGVCurrentStation, IEnumerable<TaskActionDetailInfo> taskActionDetailInfos)
        {
            try
            {
                ReturnInitial();
                int currentstation = aGVCurrentStation;
                Path_Passed.Add(currentstation);
                List<int> paths = new List<int>();
                foreach (var taskActionDetailInfo in taskActionDetailInfos)
                {
                    if (walkingRoutePackage.Count() != 0)
                    {
                        StationPackage stationPackage = walkingRoutePackage.Last();
                        if (stationPackage.station == taskActionDetailInfo.station)
                        {
                            stationPackage.taskActionDetails.Add(taskActionDetailInfo);
                            continue;
                        }
                    }

                    AGVModel.logclass.Push($"动作起点【{currentstation}】,目标站点【{taskActionDetailInfo.station}】!任务编号：【{AGVModel.TaskInfo.taskid}】");
                    var path = GlobalValues.GetStationNetwork().CalcShortestRoute(currentstation, taskActionDetailInfo.station);
                    if ((path == null||path.Count==0) && aGVCurrentStation != taskActionDetailInfo.station)
                    {
                        AGVModel.logclass.Push($"动作起点【{currentstation}】到目标站点【{taskActionDetailInfo.station}】没有规划路径!任务编号：【{AGVModel.TaskInfo.taskid}】");
                        return null;
                    }
                    if (path.Count == 0)
                    {
                        path.Add(taskActionDetailInfo.station);
                        path.Add(taskActionDetailInfo.station);
                    }
                    path.RemoveAt(0);
                    InitPath(path, taskActionDetailInfo);
                    paths.AddRange(path);
                    currentstation = taskActionDetailInfo.station;
                }
                int index = 0;
                foreach(var item in  walkingRoutePackage)
                {
                    item.index = index;
                    index++;
                }
                StringBuilder stringBuilder = new StringBuilder();
                stringBuilder.Append($"Deviceid为【{AGVModel.agvinfo.devid}】的小车现进行路径规划：");
                foreach (int p in paths)
                {
                    stringBuilder.Append($"站点【{p}】--");
                }
                AGVModel.logclass.Push(stringBuilder.ToString());
                return paths;
            }
            catch (Exception ex)
            {
                AGVModel.logclass.Push($"规划路径出现错误【{ex.Message}】;任务编号【{AGVModel.TaskInfo.taskid}】");
                return null;
            }
        }
        public void ADDPath(int pIndex, int pindex, List<int> path)
        {
            int laststation = path.Last();
            List<int> lists = new List<int>();
            foreach (var index in path)
            {
                StationPackage stationPackage = new StationPackage
                {
                    station = index,
                };
                if (laststation == index)
                {
                    var taskActionDetailInfo1 = new TaskActionDetailInfo()
                    {
                        station = laststation,
                        action = (int)AGVActionEnum.SysStatus05,
                        createtime = StringProcess.NowTime,
                    };
                    var taskActionDetailInfo2 = new TaskActionDetailInfo()
                    {
                        station = laststation,
                        action = (int)AGVActionEnum.SysStatus06,
                        createtime = StringProcess.NowTime,
                    };
                    stationPackage.taskActionDetails.Add(taskActionDetailInfo1);
                    stationPackage.taskActionDetails.Add(taskActionDetailInfo2);
                }
                Path_Left.Insert(pindex, index);
                walkingRoutePackage.Insert(pIndex, stationPackage);
                pIndex++;
                pindex++;
            }
            lists.AddRange(path);
            path.Reverse();
            path.RemoveAt(0);
            foreach (var index in path)
            {
                StationPackage stationPackage = new StationPackage
                {
                    station = index,
                };
                Path_Left.Insert(pindex, index);
                walkingRoutePackage.Insert(pIndex, stationPackage);
                pIndex++;
                pindex++;
            }
            lists.AddRange(path);

            StringBuilder stringBuilder = new StringBuilder();
            stringBuilder.Append($"避让规划：");
            foreach (var p in lists)
            {
                stringBuilder.Append($"站点{p},");
            }
            AGVModel.logclass.Push(stringBuilder.ToString());

            stringBuilder = new StringBuilder();
            stringBuilder.Append($"小车新路线：");
            foreach (var p in walkingRoutePackage)
            {
                stringBuilder.Append($"站点{p.station},");
            }
            AGVModel.logclass.Push(stringBuilder.ToString());
        }

        public void ADDPath(int pIndex, int pindex, List<int> path1, List<int> path2)
        {
            int laststation = path1.Last();
            List<int> lists = new List<int>();
            foreach (var index in path1)
            {
                StationPackage stationPackage = new StationPackage
                {
                    station = index,
                };
                if (laststation == index)
                {
                    var taskActionDetailInfo1 = new TaskActionDetailInfo()
                    {
                        station = laststation,
                        action = (int)AGVActionEnum.SysStatus05,
                        createtime = StringProcess.NowTime,
                    };
                    var taskActionDetailInfo2 = new TaskActionDetailInfo()
                    {
                        station = laststation,
                        action = (int)AGVActionEnum.SysStatus06,
                        createtime = StringProcess.NowTime,
                    };
                    stationPackage.taskActionDetails.Add(taskActionDetailInfo1);
                    stationPackage.taskActionDetails.Add(taskActionDetailInfo2);
                }
                Path_Left.Insert(pindex, index);
                walkingRoutePackage.Insert(pIndex, stationPackage);
                pIndex++;
                pindex++;
            }
            lists.AddRange(path1);
            path2.RemoveAt(0);
            foreach (var index in path2)
            {
                StationPackage stationPackage = new StationPackage
                {
                    station = index,
                };
                Path_Left.Insert(pindex, index);
                walkingRoutePackage.Insert(pIndex, stationPackage);
                pIndex++;
                pindex++;
            }
            lists.AddRange(path2);

            StringBuilder stringBuilder = new StringBuilder();
            stringBuilder.Append($"避让规划：");
            foreach (var p in lists)
            {
                stringBuilder.Append($"站点{p},");
            }
            AGVModel.logclass.Push(stringBuilder.ToString());

            stringBuilder = new StringBuilder();
            stringBuilder.Append($"小车新路线：");
            foreach (var p in walkingRoutePackage)
            {
                stringBuilder.Append($"站点{p.station},");
            }
            AGVModel.logclass.Push(stringBuilder.ToString());
        }
        public void InitPath(IEnumerable<int> path, TaskActionDetailInfo taskActionDetailInfo)
        {
            foreach (var index in path)
            {
                StationPackage stationPackage = new StationPackage()
                {
                    station = index,
                };
                if (index == taskActionDetailInfo.station)
                {
                    stationPackage.taskActionDetails.Add(taskActionDetailInfo);
                }
                walkingRoutePackage.Add(stationPackage);
            }
            Path_Total.AddRange(path);
            Path_Left.AddRange(path);
            var height = AGVModel.agvinfo.ismapheight ? GlobalValues.GetSetting().MapNameHeight : 0;
            AGVModel.PathViewModel.Path_Total(Path_Total, height);
        }

        public bool LoadAction(TaskActionDetailInfo taskActionDetailInfo)
        {
            bool b = false;
            try
            {
                switch ((AGVActionEnum)taskActionDetailInfo.action)
                {
                    #region AGV车体控制动作
                    case AGVActionEnum.AGVRadar01://AGV点位下降
                        b = AGVModel.agvsuperclass.ForkLift(0, false);
                        break;
                    case AGVActionEnum.AGVRadar02://AGV点位上升
                        b = AGVModel.agvsuperclass.ForkLift(0, true);
                        break;
                    case AGVActionEnum.AGVRadar03://AGV高度举升
                        b = AGVModel.agvsuperclass.ForkLift((float)taskActionDetailInfo.height, true);
                        break;
                    case AGVActionEnum.AGVRadar04://AGV高度检测并举升
                        b = AGVModel.agvsuperclass.IsHeightForkLift((float)taskActionDetailInfo.frontheight, (float)taskActionDetailInfo.height, true);
                        break;
                    case AGVActionEnum.AGVRadar05://AGV有货检测
                        b = AGVModel.agvsuperclass.MaterialDetection(true);
                        break;
                    case AGVActionEnum.AGVRadar06: //AGV无货检测
                        b = AGVModel.agvsuperclass.MaterialDetection(false);
                        break;
                    case AGVActionEnum.AGVRadar07: //AGV发出动作开始提示
                        b = AGVModel.OpenAudio(GlobalValues.GetSetting().ActionName, true);
                        break;
                    case AGVActionEnum.AGVRadar08: //AGV关闭动作开始提示
                        b = AGVModel.CloseAudio();
                        break;
                    case AGVActionEnum.AGVRadar09: //AGV开始执行实时动作
                        if (AGVModel.AGVActionTask?.Status == TaskStatus.Running)
                        {
                            b = true;
                        }
                        else
                        {
                            AGVModel.IsAGVAction = true;
                            AGVModel.AGVActionTask = Task.Factory.StartNew(AGVDetection09, TaskCreationOptions.LongRunning);
                            b = AGVModel.AGVActionTask?.Status == TaskStatus.Running;
                        }
                        break;
                    case AGVActionEnum.AGVRadar10: //AGV结束执行实时动作
                        AGVModel.IsAGVAction = false;
                        b = AGVModel.AGVActionTask?.IsCompleted != false;
                        break;
                    case AGVActionEnum.AGVRadar11://双举升AGV检测满料-有料
                        b = AGVModel.agvsuperclass.MaterialDetection2(true);
                        break;
                    case AGVActionEnum.AGVRadar12://双举升AGV检测满料-无料
                        b = AGVModel.agvsuperclass.MaterialDetection2(false);
                        break;
                    case AGVActionEnum.AGVRadar13://双举升AGV检测空轴-有料
                        b = AGVModel.agvsuperclass.MaterialDetection1(true);
                        break;
                    case AGVActionEnum.AGVRadar14://双举升AGV检测空轴-无料
                        b = AGVModel.agvsuperclass.MaterialDetection1(false);
                        break;
                    case AGVActionEnum.AGVRadar15://双举升AGV打开前雷达-空轴
                        b = AGVModel.agvsuperclass.OpenOrCloseFront(true);
                        break;
                    case AGVActionEnum.AGVRadar16://双举升AGV关闭前雷达-空轴
                        b = AGVModel.agvsuperclass.OpenOrCloseFront(false);
                        break;
                    case AGVActionEnum.AGVRadar17://双举升AGV打开后雷达-满料
                        b = AGVModel.agvsuperclass.OpenOrCloseBck(true);
                        break;
                    case AGVActionEnum.AGVRadar18://双举升AGV关闭后雷达-满料
                        b = AGVModel.agvsuperclass.OpenOrCloseBck(false);
                        break;
                    case AGVActionEnum.AGVRadar20://双举升AGV左右纠偏
                        b = AGVModel.agvsuperclass.Deviation(AGVModel.agvinfo.middeviation);
                        break;
                    case AGVActionEnum.AGVRadar21://AGV复位动作点位
                        b = AGVModel.agvsuperclass.Reset();
                        break;
                    case AGVActionEnum.AGVRadar22://双举升AGV根据数据宽度调整
                        b = AGVRadar22(taskActionDetailInfo);
                        break;
                    case AGVActionEnum.AGVRadar23://双举升AGV打开左右雷达1
                        b = AGVModel.agvsuperclass.OpenOrCloseLeftRight01(true);
                        break;
                    case AGVActionEnum.AGVRadar24://双举升AGV关闭左右雷达1
                        b = AGVModel.agvsuperclass.OpenOrCloseLeftRight01(false);
                        break;
                    case AGVActionEnum.AGVRadar25://双举升AGV打开左右雷达2
                        b = AGVModel.agvsuperclass.OpenOrCloseLeftRight02(true);
                        break;
                    case AGVActionEnum.AGVRadar26://双举升AGV关闭左右雷达2
                        b = AGVModel.agvsuperclass.OpenOrCloseLeftRight02(false);
                        break;
                    case AGVActionEnum.AGVRadar27://双举升AGV打开触摸屏侧相机自动定位
                        b = AGVModel.agvsuperclass.OpenFrontCamera();
                        break;
                    case AGVActionEnum.AGVRadar28://双举升AGV打开触摸屏对面侧相机自动定位
                        b = AGVModel.agvsuperclass.OpenBackCamera();
                        break;
                    case AGVActionEnum.AGVRadar29://双举升AGV放好状态-放好
                        b = AGVModel.agvsuperclass.PutAway(0);
                        break;
                    case AGVActionEnum.AGVRadar30://双举升AGV放好状态-未放好
                        b = AGVModel.agvsuperclass.PutAway(1);
                        break;
                    case AGVActionEnum.AGVRadar32://双举升AGV根据主机AB轴写入数据类型
                        b = AGVRadar32(taskActionDetailInfo);
                        break;
                    case AGVActionEnum.AGVRadar33://双举升AGV复位AGV取料信号
                        b = AGVModel.agvsuperclass.IsTake(0);
                        break;
                    case AGVActionEnum.AGVRadar34://双举升AGV给AGV当前是取料
                        b = AGVModel.agvsuperclass.IsTake(1);
                        break;
                    #endregion


                    #region 缓存架控制检测
                    case AGVActionEnum.CacheStatus01://缓存架有货检测
                        b = CacheDevidStatus(taskActionDetailInfo, false);
                        break;
                    case AGVActionEnum.CacheStatus02://缓存架无货检测
                        b = CacheDevidStatus(taskActionDetailInfo, true);
                        break;
                    case AGVActionEnum.CacheStatus04://托盘缓存架OHT-申请取货进入并允许
                        b = DevidStatus01(taskActionDetailInfo, 8, 9, true, true);
                        break;
                    case AGVActionEnum.CacheStatus05://托盘缓存架OHT-取货完成并收到
                        b = DevidStatus01(taskActionDetailInfo, 10, 11, true, true);
                        break;
                    case AGVActionEnum.CacheStatus06://托盘缓存架OHT-申请放货进入并允许
                        b = DevidStatus01(taskActionDetailInfo, 12, 13, true, true);
                        break;
                    case AGVActionEnum.CacheStatus07://托盘缓存架OHT-放货完成并收到
                        b = DevidStatus01(taskActionDetailInfo, 14, 15, true, true);
                        break;
                    case AGVActionEnum.CacheStatus08://输送线-申请取放货进入并允许
                        b = DevidStatus01(taskActionDetailInfo, 0, 1, true, true);
                        break;
                    case AGVActionEnum.CacheStatus09://输送线-取放货完成并收到
                        b = DevidStatus01(taskActionDetailInfo, 2, 3, true, true);
                        break;
                    case AGVActionEnum.CacheStatus10://输送线-清空信号
                        b = DevidStatus01(taskActionDetailInfo, 0, 2, ReadOrWriteType.WriteOrRead, false);
                        break;
                    case AGVActionEnum.CacheStatus11://输送线-申请放货进入并允许
                        b = DevidStatus01(taskActionDetailInfo, 4, 5, true, true);
                        break;
                    case AGVActionEnum.CacheStatus12://输送线-放货完成并收到
                        b = DevidStatus01(taskActionDetailInfo, 6, 7, true, true);
                        break;
                    case AGVActionEnum.CacheStatus13://输送线-放货清空信号
                        b = DevidStatus01(taskActionDetailInfo, 4, 6, ReadOrWriteType.WriteOrRead, false);
                        break;
                    case AGVActionEnum.CacheStatus14://托盘缓存架OHT-取货清空信号
                        b = DevidStatus01(taskActionDetailInfo, 8, 10, ReadOrWriteType.WriteOrRead, false);
                        break;
                    case AGVActionEnum.CacheStatus15://托盘缓存架OHT-放货清空信号
                        b = DevidStatus01(taskActionDetailInfo, 12, 14, ReadOrWriteType.WriteOrRead, false);
                        break;
                    case AGVActionEnum.CacheStatus16://提升机-申请取货进入并允许
                        b = DevidStatus01(taskActionDetailInfo, 7, 8, true,true);
                        break;
                    case AGVActionEnum.CacheStatus17://提升机-取货完成并收到
                        b = DevidStatus01(taskActionDetailInfo, 9, 10, true, true);
                        break;
                    case AGVActionEnum.CacheStatus18://提升机-取货清空信号
                        b = DevidStatus01(taskActionDetailInfo, 7, 9, ReadOrWriteType.WriteOrRead, false);
                        break;
                    case AGVActionEnum.CacheStatus19://提升机-清空任务号
                        b = DevidStatus01(taskActionDetailInfo, 6, ReadOrWriteType.WriteOrRead, null);
                        break;
                    case AGVActionEnum.CacheStatus20://提升机-托盘类型给0
                        b = DevidStatus01(taskActionDetailInfo, 11, ReadOrWriteType.WriteOrRead, 0);
                        break;
                    case AGVActionEnum.CacheStatus21://提升机-托盘类型给1-空卷筒
                        b = DevidStatus01(taskActionDetailInfo, 11, ReadOrWriteType.WriteOrRead, 1);
                        break;

                    #endregion


                    #region 系统内部信息处理
                    case AGVActionEnum.SysStatus01://系统内缓存架解绑
                        b = SysStatus01(taskActionDetailInfo);
                        break;
                    case AGVActionEnum.SysStatus02://系统内缓存架绑定
                        b = SysStatus02(taskActionDetailInfo);
                        break;
                    case AGVActionEnum.SysStatus03://系统内删除物料信息
                        b = SysStatus03(taskActionDetailInfo);
                        break;
                    case AGVActionEnum.SysStatus04://系统内记录取料完成
                        b = GlobalValues.GetTaskProcessModel().UpdateTaskState(AGVModel.agvinfo.devid, AGVModel.TaskInfo, TaskStateEnum.PickServed);
                        break;
                    case AGVActionEnum.SysStatus05://系统内记录释放AGV所在队列
                        b = AGVModel.ReleaseAGVQueue();
                        break;
                    case AGVActionEnum.SysStatus06://系统内停顿让AGV停顿
                        b = AGVModel.agvsuperclass.Pause();
                        break;
                    case AGVActionEnum.SysStatus07://输送线送料申请进入
                        b = SysStatus07(taskActionDetailInfo, WMSInOut.One, InterfaceEnum.WMSApplyEnter);
                        break;
                    case AGVActionEnum.SysStatus08://输送线取料申请进入
                        b = SysStatus07(taskActionDetailInfo, WMSInOut.Two, InterfaceEnum.WMSApplyEnter);
                        break;
                    case AGVActionEnum.SysStatus09://输送线送料完成
                        b = SysStatus07(taskActionDetailInfo, WMSInOut.One, InterfaceEnum.WMSTaskComplete);
                        break;
                    case AGVActionEnum.SysStatus10://输送线取料完成
                        b = SysStatus07(taskActionDetailInfo, WMSInOut.Two, InterfaceEnum.WMSTaskComplete);
                        break;
                    case AGVActionEnum.SysStatus11://系统内缓存架绑定空托
                        b = SysStatus11(taskActionDetailInfo);
                        break;
                    case AGVActionEnum.SysStatus12://系统内缓存架任务释放
                        b = SysStatus12(taskActionDetailInfo);
                        break;
                    case AGVActionEnum.SysStatus13://系统内缓存架禁用
                        b = SysStatus13(taskActionDetailInfo);
                        break;
                    #endregion

                    #region 生产主机对接
                    case AGVActionEnum.OtherDevice01://辊分主机-是否报警-换料
                        b = DevidStatus01(taskActionDetailInfo, 0, ReadOrWriteType.Read, 0);
                        break;
                    case AGVActionEnum.OtherDevice02://辊分主机-复核叫料信号
                        b = OtherDevice02(taskActionDetailInfo, 1);
                        break;
                    case AGVActionEnum.OtherDevice03://辊分主机-上料申请进入并收到允许进入
                        b = DevidStatus01(taskActionDetailInfo, 2, 3, 1, 1);
                        break;
                    case AGVActionEnum.OtherDevice04://辊分主机-上料纠偏值进行同向纠偏
                        b = AGVRadar15(taskActionDetailInfo, 4,2.5);
                        break;
                    case AGVActionEnum.OtherDevice05://辊分主机-上料纠偏值进行异向纠偏
                        b = AGVRadar31(taskActionDetailInfo, 4, 2.5);
                        break;
                    case AGVActionEnum.OtherDevice06://辊分主机-上料完成并收到允许离开
                        b = DevidStatus01(taskActionDetailInfo, 2, 3, 2, 3);
                        break;
                    case AGVActionEnum.OtherDevice07://辊分主机-上料允许离开收到
                        b = DevidStatus01(taskActionDetailInfo, 2, ReadOrWriteType.WriteOrRead, 7);
                        break;
                    case AGVActionEnum.OtherDevice08://辊分主机-信号复位
                        b = DevidStatus01(taskActionDetailInfo, 2, ReadOrWriteType.WriteOrRead, 0);
                        break;
                    case AGVActionEnum.OtherDevice09://辊分主机-下料申请进入并收到允许进入
                        b = DevidStatus01(taskActionDetailInfo, 2, 3, 4, 4);
                        break;
                    case AGVActionEnum.OtherDevice10://辊分主机-下料离开
                        b = DevidStatus01(taskActionDetailInfo, 2, ReadOrWriteType.WriteOrRead, 8);
                        break;
                    case AGVActionEnum.OtherDevice11://辊分主机-夹紧完成
                        b = DevidStatus01(taskActionDetailInfo, 5, ReadOrWriteType.Read, 1);
                        break;
                    case AGVActionEnum.OtherDevice12://辊分主机-松开完成
                        b = DevidStatus01(taskActionDetailInfo, 6, ReadOrWriteType.Read, 1);
                        break;
                    case AGVActionEnum.OtherDevice13://辊分主机-写入条码
                        b = DevidStatus01(taskActionDetailInfo, 7, ReadOrWriteType.WriteOrRead, AGVModel.TaskInfo.code);
                        break;



                    case AGVActionEnum.OtherDevice20://涂布主机-上料口复核叫料信号
                        b = OtherDevice20(taskActionDetailInfo, 0);
                        break;
                    case AGVActionEnum.OtherDevice21://涂布主机-上料送料申请并收到允许进入
                        b = DevidStatus01(taskActionDetailInfo, 5, 3, 1, 1);
                        break;
                    case AGVActionEnum.OtherDevice22://涂布主机-纠偏值进行同向纠偏
                        b = AGVRadar15(taskActionDetailInfo, 1,1);
                        break;
                    case AGVActionEnum.OtherDevice23://涂布主机-纠偏值进行异向纠偏
                        b = AGVRadar31(taskActionDetailInfo, 1,1);
                        break;
                    case AGVActionEnum.OtherDevice24://涂布主机-上料送料到达并松开夹头
                        b = DevidStatus01(taskActionDetailInfo, 5, 3, 2, 2);
                        break;
                    case AGVActionEnum.OtherDevice25://涂布主机-上料送料离开
                        b = DevidStatus01(taskActionDetailInfo, 5, ReadOrWriteType.WriteOrRead, 3);
                        break;
                    case AGVActionEnum.OtherDevice26://涂布主机-信号复位
                        b = DevidStatus01(taskActionDetailInfo, 5, ReadOrWriteType.WriteOrRead, 0);
                        break;
                    case AGVActionEnum.OtherDevice27://涂布主机-下料取料申请进入并收到允许进入
                        b = DevidStatus01(taskActionDetailInfo, 5, 3, 4, 3);
                        break;
                    case AGVActionEnum.OtherDevice28://涂布主机-下料送料到达并夹紧夹头
                        b = DevidStatus01(taskActionDetailInfo, 5, 3, 5, 4);
                        break;
                    case AGVActionEnum.OtherDevice29://涂布主机-下料取料离开
                        b = DevidStatus01(taskActionDetailInfo, 5, ReadOrWriteType.WriteOrRead, 6);
                        break;
                    case AGVActionEnum.OtherDevice30://涂布主机-下料口复核叫料信号
                        b = OtherDevice31(taskActionDetailInfo, 0);
                        break;
                    case AGVActionEnum.OtherDevice31://涂布主机-写入条码
                        b = DevidStatus01(taskActionDetailInfo, 2, ReadOrWriteType.WriteOrRead, AGVModel.TaskInfo.code);
                        break;
                    #endregion
                    default:
                        break;
                }
            }
            catch (Exception ex)
            {
                b = false;
                AGVModel.logclass.Push($"报错信息【{ex.Message}】");
            }
            return b;
        }
        /// <summary>
        /// AGV开始执行实时动作
        /// </summary>
        private void AGVDetection09()
        {
            while (GlobalValues.isClosing && AGVModel.IsWalking&&AGVModel.IsAGVAction)
            {
            }
        }
        /// <summary>
        /// 双举升AGV根据主机左右同向纠偏
        /// </summary>
        /// <param name="taskActionDetailInfo"></param>
        /// <returns></returns>
        private bool AGVRadar15(TaskActionDetailInfo taskActionDetailInfo,int index,double mul)
        {
            bool b = false;
            var agvLocationInfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == taskActionDetailInfo.devid);
            if (agvLocationInfo == null)
            {
                AGVModel.logclass.Push($"未找到设备编号：{taskActionDetailInfo.devid}相关信息！");
                return b;
            }
            var ps = GlobalValues.GetPoints(agvLocationInfo);
            if (ps == null)
            {
                AGVModel.logclass.Push($"设备编号为：{taskActionDetailInfo.devid} 点位数据异常!");
                return b;
            }
            GlobalValues.ProcessPoint(ps[index], ReadOrWriteType.Read, 0, out object result);
            //读取主机纠偏值
            if (!int.TryParse($"{result}", out int iresult))
            {
                AGVModel.logclass.Push($"读取点位信息失败！");
                return b;
            }
            AGVModel.logclass.Push($"读取纠偏值为：{iresult}");
            //减去主机中心值，获取主机真实纠偏值
            iresult = (int)((iresult - agvLocationInfo.deviation)* mul); 
            int matha = Math.Abs(iresult);
            //判断是否大于AGV最大纠偏值
            if (matha > AGVModel.agvinfo.maxdeviation)
            {
                AGVModel.logclass.Push($"读取纠偏值为：{iresult},主机中心纠偏值：{agvLocationInfo.deviation},超过AGV设定最大纠偏值：{AGVModel.agvinfo.maxdeviation}！");
                return b;
            }
            //根据主机真实纠偏值+AGV中心值得出真实纠偏值
            iresult = iresult + AGVModel.agvinfo.middeviation;
            AGVModel.logclass.Push($"AGV纠偏：{iresult}");
            b = AGVModel.agvsuperclass.Deviation(iresult);
            return b;
        }
        /// <summary>
        ///  双举升AGV根据数据宽度进行调整
        /// </summary>
        /// <param name="taskActionDetailInfo"></param>
        /// <returns></returns>
        private bool AGVRadar22(TaskActionDetailInfo taskActionDetailInfo)
        {
            bool b = false;
            var agvLocationInfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == taskActionDetailInfo.devid);
            if (agvLocationInfo == null)
            {
                AGVModel.logclass.Push($"未找到设备编号：{taskActionDetailInfo.devid}相关信息！");
                return b;
            }
            b = AGVModel.agvsuperclass.AdjustWidth(agvLocationInfo.width);
            return b;
        }
        /// <summary>
        /// 双举升AGV根据主机左右异向纠偏
        /// </summary>
        /// <param name="taskActionDetailInfo"></param>
        /// <returns></returns>
        private bool AGVRadar31(TaskActionDetailInfo taskActionDetailInfo,int index,double mul)
        {
            bool b = false;
            var agvLocationInfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == taskActionDetailInfo.devid);
            if (agvLocationInfo == null)
            {
                AGVModel.logclass.Push($"未找到设备编号：{taskActionDetailInfo.devid}相关信息！");
                return b;
            }
            var ps = GlobalValues.GetPoints(agvLocationInfo);
            if (ps == null)
            {
                AGVModel.logclass.Push($"设备编号：{taskActionDetailInfo.devid} 未配置相关信息！");
                return b;
            }
            GlobalValues.ProcessPoint(ps[index], ReadOrWriteType.Read, 0, out object result);
            //读取主机纠偏值
            if (!int.TryParse($"{result}", out int iresult))
            {
                AGVModel.logclass.Push($"读取点位信息失败！");
                return b;
            }
            AGVModel.logclass.Push($"读取纠偏值为：{iresult}");
            //减去主机中心值，获取主机真实纠偏值  纠偏值减去中心值获取相反纠偏数据+AGV中心值得出相反真实纠偏值
            iresult = (int)((agvLocationInfo.deviation - iresult)*mul);
            int matha = Math.Abs(iresult);
            //判断是否大于AGV最大纠偏值
            if (matha > AGVModel.agvinfo.maxdeviation)
            {
                AGVModel.logclass.Push($"读取纠偏值为：{iresult},主机中心纠偏值：{agvLocationInfo.deviation},超过AGV设定最大纠偏值：{AGVModel.agvinfo.maxdeviation}！");
                return b;
            }
            //根据主机真实纠偏值+AGV中心值得出真实纠偏值
            iresult = iresult + AGVModel.agvinfo.middeviation;
            AGVModel.logclass.Push($"AGV纠偏：{iresult}");
            b = AGVModel.agvsuperclass.Deviation(iresult);
            return b;
        }
        /// <summary>
        /// 双举升AGV根据主机AB轴写入数据类型
        /// </summary>
        /// <param name="taskActionDetailInfo"></param>
        /// <returns></returns>
        private bool AGVRadar32(TaskActionDetailInfo taskActionDetailInfo)
        {
            bool b = false;
            try
            {
                var agvLocationInfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == taskActionDetailInfo.devid);
                if (agvLocationInfo == null)
                {
                    AGVModel.logclass.Push($"未找到设备编号：{taskActionDetailInfo.devid}相关信息！");
                    return b;
                }
                var ps = GlobalValues.GetPoints(agvLocationInfo);
                if (ps == null)
                {
                    AGVModel.logclass.Push($"设备编号：{taskActionDetailInfo.devid} 未配置相关信息！");
                    return b;
                }
                var b1 = GlobalValues.ProcessPoint(ps[9], ReadOrWriteType.Read, 0, out object result);
                if (b1 == true)
                {
                    AGVModel.logclass.Push($"设备编号：{taskActionDetailInfo.devid}给出AB轴信息为0！");
                    b = false;
                    return b;
                }
                if (!int.TryParse($"{result}", out int iresult))
                {
                    AGVModel.logclass.Push($"设备编号：{taskActionDetailInfo.devid}给出AB轴信息-{iresult} 无法转换数字！");
                    b = false;
                    return b;
                }
                //iresult = iresult == 1 ? 2 : 1;
                iresult = agvLocationInfo.sort * 10 + iresult;
                b = AGVModel.agvsuperclass.WriteDeviceType(iresult);
               
            }
            catch(Exception ex)
            {
                AGVModel.logclass.Push($"方法：AGVRadar32 出现错误：{ex.Message}！");
            }
            return b;
        }


        /// <summary>
        /// 缓存架状态处理
        /// </summary>
        /// <param name="taskActionDetailInfo"></param>
        /// <returns></returns>
        private bool CacheDevidStatus(TaskActionDetailInfo taskActionDetailInfo, bool value)
        {
            bool b = false;
            try
            {
                var agvLocationInfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == taskActionDetailInfo.devid);
                if (agvLocationInfo == null)
                {
                    AGVModel.logclass.Push($"未找到设备编号：{taskActionDetailInfo.devid}相关信息！");
                    return b;
                }
                if (GlobalValues.GetSetting().IsHardWare)
                {
                    b = GlobalValues.CacheStuts(agvLocationInfo, value);
                }
                else
                {
                    b = true;
                }
            }
            catch(Exception ex)
            {
                AGVModel.logclass.Push($"报错：{ex.Message}！");
            }
            return b;
        }

        /// <summary>
        /// 系统内缓存架解绑
        /// </summary>
        /// <param name="taskActionDetailInfo"></param>
        /// <returns></returns>
        private bool SysStatus01(TaskActionDetailInfo taskActionDetailInfo)
        {
            bool b = false;
            try
            {
                var agvLocationInfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == taskActionDetailInfo.devid);
                if (agvLocationInfo == null)
                {
                    AGVModel.logclass.Push($"未找到设备编号：{taskActionDetailInfo.devid}相关信息！");
                    return b;
                }
                var tms = GlobalValues.GetData().Query<TaskMaterialInfo>(x => x.agvlocationinfoid == agvLocationInfo.id);
                foreach (var item in tms)
                {
                    item.agvlocationinfoid = 0;
                }
                b = GlobalValues.GetData().Update<TaskMaterialInfo>(tms);
            }
            catch (Exception ex)
            {
                AGVModel.logclass.Push($"报错：{ex.Message}！");
            }
            return b;
        }
        /// <summary>
        /// 系统内缓存架绑定
        /// </summary>
        /// <param name="taskActionDetailInfo"></param>
        /// <returns></returns>
        private bool SysStatus02(TaskActionDetailInfo taskActionDetailInfo)
        {
            bool b = false;
            try
            {
                var agvLocationInfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == taskActionDetailInfo.devid);
                if (agvLocationInfo == null)
                {
                    AGVModel.logclass.Push($"未找到设备编号：{taskActionDetailInfo.devid}相关信息！");
                    return b;
                }
                var tms = GlobalValues.GetData().Query<TaskMaterialInfo>(x => x.code == AGVModel.TaskInfo.code);
                foreach (var item in tms)
                {
                    item.agvlocationinfoid = agvLocationInfo.id;
                }
                b = GlobalValues.GetData().Update<TaskMaterialInfo>(tms);
            }
            catch (Exception ex)
            {
                AGVModel.logclass.Push($"报错：{ex.Message}！");
            }
            return b;
        }
        /// <summary>
        /// 系统内删除物料信息
        /// </summary>
        /// <param name="taskActionDetailInfo"></param>
        /// <returns></returns>
        private bool SysStatus03(TaskActionDetailInfo taskActionDetailInfo)
        {
            bool b = false;
            try
            {
                var agvLocationInfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == taskActionDetailInfo.devid);
                if (agvLocationInfo == null)
                {
                    AGVModel.logclass.Push($"未找到设备编号：{taskActionDetailInfo.devid}相关信息！");
                    return b;
                }
                var tms = GlobalValues.GetData().Query<TaskMaterialInfo>(x => x.agvlocationinfoid == agvLocationInfo.id);
                b = GlobalValues.GetData().Delete<TaskMaterialInfo>(tms);
            }
            catch (Exception ex)
            {
                AGVModel.logclass.Push($"报错：{ex.Message}！");
            }
            return b;
        }


        /// <summary>
        /// 输送线申请进入
        /// </summary>
        /// <param name="taskActionDetailInfo"></param>
        /// <returns></returns>
        private bool SysStatus07(TaskActionDetailInfo taskActionDetailInfo, WMSInOut wmsinout, InterfaceEnum interfaceEnum)
        {
            bool b = false;
            try
            {
                ApplyEnter item = new ApplyEnter()
                {
                    devid = taskActionDetailInfo.devid,
                    taskid = taskActionDetailInfo.taskid,
                    inout = (int)wmsinout
                };
                string msg = null;
                var isture = GlobalValues.GetInterfaceUseClass().WritePostOrGet(true, (int)interfaceEnum, item, ref msg);
                if (isture)
                {
                    ResultClass resultClass = JsonConvert.DeserializeObject<ResultClass>(msg);
                    if (resultClass.code)
                    {
                        b = true;
                    }
                    else
                    {
                        AGVModel.logclass.Push($"接口报错：{msg}！");
                    }
                }
                else
                {
                    AGVModel.logclass.Push($"接口报错：{msg}！");
                }
            }
            catch (Exception ex)
            {
                AGVModel.logclass.Push($"报错：{ex.Message}！");
            }
            return b;
        }
        /// <summary>
        /// 系统内缓存架绑定空托
        /// </summary>
        /// <param name="taskActionDetailInfo"></param>
        /// <returns></returns>
        private bool SysStatus11(TaskActionDetailInfo taskActionDetailInfo)
        {
            bool b = false;
            try
            {
                var agvLocationInfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == taskActionDetailInfo.devid);
                if (agvLocationInfo == null)
                {
                    AGVModel.logclass.Push($"未找到设备编号：{taskActionDetailInfo.devid}相关信息！");
                    return b;
                }
                var sysm = GlobalValues.GetData().FirstOrDefault<SysMaterialInfo>(x => x.materialtype == (int)MaterialTypeEnum.One);
                if (sysm == null)
                {
                    AGVModel.logclass.Push($"未找到空载具的物料类型！");
                    return b;
                }
                string time = StringProcess.NowTime;
                TaskMaterialInfo taskMaterialInfo = new TaskMaterialInfo()
                {
                    code = time,
                    sysmaterialtype = sysm.sysmaterialtype,
                    agvlocationinfoid = agvLocationInfo.id,
                    createtime = time,
                };
                b = GlobalValues.GetData().Insert<TaskMaterialInfo>(taskMaterialInfo);
            }
            catch (Exception ex)
            {
                AGVModel.logclass.Push($"报错：{ex.Message}！");
            }
            return b;
        }

        /// <summary>
        /// 系统内缓存架任务释放
        /// </summary>
        /// <param name="taskActionDetailInfo"></param>
        /// <returns></returns>
        private bool SysStatus12(TaskActionDetailInfo taskActionDetailInfo)
        {
            bool b = false;
            try
            {
                var agvLocationInfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == taskActionDetailInfo.devid);
                if (agvLocationInfo == null)
                {
                    AGVModel.logclass.Push($"未找到设备编号：{taskActionDetailInfo.devid}相关信息！");
                    return b;
                }

                agvLocationInfo.remark = string.Empty;
                b = GlobalValues.GetData().Update<AgvLocationInfo>(agvLocationInfo);
            }
            catch (Exception ex)
            {
                AGVModel.logclass.Push($"报错：{ex.Message}！");
            }
            return b;
        }
        /// <summary>
        /// 系统内缓存架禁用
        /// </summary>
        /// <param name="taskActionDetailInfo"></param>
        /// <returns></returns>
        private bool SysStatus13(TaskActionDetailInfo taskActionDetailInfo)
        {
            bool b = false;
            try
            {
                var agvLocationInfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == taskActionDetailInfo.devid);
                if (agvLocationInfo == null)
                {
                    AGVModel.logclass.Push($"未找到设备编号：{taskActionDetailInfo.devid}相关信息！");
                    return b;
                }

                agvLocationInfo.isenable = false;
                b = GlobalValues.GetData().Update<AgvLocationInfo>(agvLocationInfo);
            }
            catch (Exception ex)
            {
                AGVModel.logclass.Push($"报错：{ex.Message}！");
            }
            return b;
        }


        /// <summary>
        /// 1个点位用于读写确认
        /// </summary>
        /// <param name="taskActionDetailInfo"></param>
        /// <param name="index"></param>
        /// <param name="readorwritetype"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        private bool DevidStatus01(TaskActionDetailInfo taskActionDetailInfo, int index, ReadOrWriteType readorwritetype, object value)
        {
            bool b = false;
            var agvLocationInfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == taskActionDetailInfo.devid);
            if (agvLocationInfo == null)
            {
                AGVModel.logclass.Push($"未找到设备编号：{taskActionDetailInfo.devid}相关信息！");
                return b;
            }
            var ps = GlobalValues.GetPoints(agvLocationInfo);
            if (ps == null)
            {
                AGVModel.logclass.Push($"设备编号：{taskActionDetailInfo.devid}点位数据异常！");
                return b;
            }
            while (GlobalValues.isClosing && AGVModel.IsWalking)
            {
                var b1 = GlobalValues.ProcessPoint(ps[index], readorwritetype, value, out object result);
                b = b1 == true;
                AGVModel.logclass.Push($"点位id：{index},写入数据：{value}！");
                if (b) break;
                Task.Delay(PineMath.MaxTime).Wait();
            }
            return b;
        }
        /// <summary>
        /// 2个点位用于读写确认
        /// </summary>
        /// <param name="taskActionDetailInfo"></param>
        /// <param name="index1"></param>
        /// <param name="index2"></param>
        /// <param name="readorwritetype"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        private bool DevidStatus01(TaskActionDetailInfo taskActionDetailInfo, int index1,int index2, ReadOrWriteType readorwritetype, object value)
        {
            bool b = false;
            var agvLocationInfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == taskActionDetailInfo.devid);
            if (agvLocationInfo == null)
            {
                AGVModel.logclass.Push($"未找到设备编号：{taskActionDetailInfo.devid}相关信息！");
                return b;
            }
            var ps = GlobalValues.GetPoints(agvLocationInfo);
            if (ps == null)
            {
                AGVModel.logclass.Push($"设备编号：{taskActionDetailInfo.devid}点位数据异常！");
                return b;
            }
            while (GlobalValues.isClosing && AGVModel.IsWalking)
            {
                var b1 = GlobalValues.ProcessPoint(ps[index1], readorwritetype, value, out object result);
                var b2 = GlobalValues.ProcessPoint(ps[index2], readorwritetype, value, out result);
                if(b1==true&&b2==true)
                {
                    b = true;
                }
                AGVModel.logclass.Push($"点位id：{index1}-{index2},写入数据：{value}！");
                if (b) break;
                Task.Delay(PineMath.MaxTime).Wait();
            }
            return b;
        }
        /// <summary>
        /// 用于写入值并确认返回值是否正确
        /// </summary>
        /// <param name="taskActionDetailInfo"></param>
        /// <param name="index1"></param>
        /// <param name="index2"></param>
        /// <param name="value1"></param>
        /// <param name="value2"></param>
        /// <returns></returns>
        private bool DevidStatus01(TaskActionDetailInfo taskActionDetailInfo, int index1, int index2, object value1,object value2)
        {
            bool b = false;
            var agvLocationInfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == taskActionDetailInfo.devid);
            if (agvLocationInfo == null)
            {
                AGVModel.logclass.Push($"未找到设备编号：{taskActionDetailInfo.devid}相关信息！");
                return b;
            }
            var ps = GlobalValues.GetPoints(agvLocationInfo);//5.3.1.1
            if (ps == null)
            {
                AGVModel.logclass.Push($"设备编号：{taskActionDetailInfo.devid}点位数据异常！");
                return b;
            }
           
            while (GlobalValues.isClosing && AGVModel.IsWalking)
            {
                var b1 = GlobalValues.ProcessPoint(ps[index1], ReadOrWriteType.WriteOrRead, value1, out object result);
                if (b1 == true)
                {
                    b1 = GlobalValues.ProcessPoint(ps[index2], ReadOrWriteType.Read, value2, out result);
                    b = b1 == true;
                }
                AGVModel.logclass.Push($"写入点位id：{index1},读取点位id:{index2},写入数据：{value1} 想要结果：{value2}！");
                if (b) break;
                Task.Delay(PineMath.MaxTime).Wait();
            }
            return b;
        }


        /// <summary>
        /// 辊分
        /// </summary>
        /// <param name="taskActionDetailInfo"></param>
        /// <param name="index"></param>
        /// <returns></returns>
        private bool OtherDevice02(TaskActionDetailInfo taskActionDetailInfo, int index)
        {
            bool b = false;
            var agvLocationInfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == taskActionDetailInfo.devid);
            if (agvLocationInfo == null)
            {
                AGVModel.logclass.Push($"未找到设备编号：{taskActionDetailInfo.devid}相关信息！");
                return b;
            }
            var ps = GlobalValues.GetPoints(agvLocationInfo);
            if (ps == null)
            {
                AGVModel.logclass.Push($"设备编号：{taskActionDetailInfo.devid}点位数据异常！");
                return b;
            }
            int value = 0;
            if (AGVModel.TaskInfo.actiontype == (int)ActionTypeEnum.Action1)
            {
                value = (int)GYHostTaskTypeEnum.Three;
            }
            if (AGVModel.TaskInfo.actiontype == (int)ActionTypeEnum.Action2)
            {
                value = (int)GYHostTaskTypeEnum.Two;
            }
            if (AGVModel.TaskInfo.actiontype == (int)ActionTypeEnum.Action3)
            {
                value = (int)GYHostTaskTypeEnum.One;
            }
            if (value == 0)
            {
                AGVModel.logclass.Push($"当前执行任务动作属性异常：{AGVModel.TaskInfo.actiontype}！");
                return b;
            }
            var b1 = GlobalValues.ProcessPoint(ps[index], ReadOrWriteType.Read, value, out object result);
            b = b1 == true;
            return b;
        }
        /// <summary>
        /// 上料口复合叫料信号
        /// </summary>
        /// <param name="taskActionDetailInfo"></param>
        /// <param name="index"></param>
        /// <returns></returns>
        private bool OtherDevice20(TaskActionDetailInfo taskActionDetailInfo, int index)
        {
            bool b = false;
            var agvLocationInfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == taskActionDetailInfo.devid);
            if (agvLocationInfo == null)
            {
                AGVModel.logclass.Push($"未找到设备编号：{taskActionDetailInfo.devid}相关信息！");
                return b;
            }
            var ps = GlobalValues.GetPoints(agvLocationInfo);
            if (ps == null)
            {
                AGVModel.logclass.Push($"设备编号：{taskActionDetailInfo.devid}点位数据异常！");
                return b;
            }
            int value = 0;
            if(AGVModel.TaskInfo.actiontype==(int)ActionTypeEnum.Action1)
            {
                value = (int)HostTaskTypeEnum.One;
            }
            if (AGVModel.TaskInfo.actiontype == (int)ActionTypeEnum.Action2)
            {
                value = (int)HostTaskTypeEnum.Two;
            }
            if (AGVModel.TaskInfo.actiontype == (int)ActionTypeEnum.Action3)
            {
                value = (int)HostTaskTypeEnum.Three;
            }
            if (value == 0)
            {
                AGVModel.logclass.Push($"当前执行任务动作属性异常：{AGVModel.TaskInfo.actiontype}！");
                return b;
            }
            var b1 = GlobalValues.ProcessPoint(ps[index],ReadOrWriteType.Read, value, out object result);
            b = b1 == true;
            return b;
        }
        /// <summary>
        /// 下料口复核叫料信号
        /// </summary>
        /// <param name="taskActionDetailInfo"></param>
        /// <param name="index"></param>
        /// <returns></returns>
        private bool OtherDevice31(TaskActionDetailInfo taskActionDetailInfo, int index)
        {
            bool b = false;
            var agvLocationInfo = GlobalValues.GetData().FirstOrDefault<AgvLocationInfo>(x => x.devid == taskActionDetailInfo.devid);
            if (agvLocationInfo == null)
            {
                AGVModel.logclass.Push($"未找到设备编号：{taskActionDetailInfo.devid}相关信息！");
                return b;
            }
            var ps = GlobalValues.GetPoints(agvLocationInfo);
            if (ps == null)
            {
                AGVModel.logclass.Push($"设备编号：{taskActionDetailInfo.devid}点位数据异常！");
                return b;
            }
            int value = 0;
            if (AGVModel.TaskInfo.actiontype == (int)ActionTypeEnum.Action2)
            {
                value = (int)HostTaskTypeEnum.One;
            }
            if (AGVModel.TaskInfo.actiontype == (int)ActionTypeEnum.Action1)
            {
                value = (int)HostTaskTypeEnum.Two;
            }
            if (AGVModel.TaskInfo.actiontype == (int)ActionTypeEnum.Action4)
            {
                value = (int)HostTaskTypeEnum.Three;
            }
            if (value == 0)
            {
                AGVModel.logclass.Push($"当前执行任务动作属性异常：{AGVModel.TaskInfo.actiontype}！");
                return b;
            }
            var b1 = GlobalValues.ProcessPoint(ps[index], ReadOrWriteType.Read, value, out object result);
            b = b1 == true;
            return b;
        }
    }






    public class StationPackage
    {
        /// <summary>
        /// 序号
        /// </summary>
        public int index { get; set; }
        /// <summary>
        /// 是否已经下发
        /// </summary>
        public bool isIssue { get; set; }
        /// <summary>
        /// 是否释放
        /// </summary>
        public bool isRelease { get; set; }
        /// <summary>
        /// 是否完成
        /// </summary>
        public bool isComplete { get; set; }
        /// <summary>
        /// 站点号
        /// </summary>
        public int station { get; set; }
        /// <summary>
        /// 动作集合
        /// </summary>
        public List<TaskActionDetailInfo> taskActionDetails { get; set; } = new List<TaskActionDetailInfo>();
    }
}
