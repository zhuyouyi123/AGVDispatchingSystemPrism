using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using Prism.Regions;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.ViewModels
{
    public class TaskHisMgrViewModel : BaseViewModel<TaskHisInfo>
    {
        private DateTime? starttime;

        public DateTime? StartTime
        {
            get { return starttime; }
            set { starttime = value; RaisePropertyChanged(); }
        }

        private DateTime? endtime;

        public DateTime? EndTime
        {
            get { return endtime; }
            set { endtime = value; RaisePropertyChanged(); }
        }
        public TaskHisMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
           
        }
        public override void BtnOne()
        {
            try
            {
                Lists.Clear();
                var ls = GlobalValues.GetData().QueryByDescendingTake<TaskHisInfo, int>(x => x.id, GlobalValues.GetSetting().ShowNumber);
                Lists.AddRange(ls);
                GrowlModel.Success($"刷新数据成功！");
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"刷新数据报错：{ex.Message}！");
            }
        }

        public override void BtnThree()
        {
            try
            {
                if (StartTime == null || EndTime == null)
                {
                    GrowlModel.Warning("请打开时间选择器选择时间并点击确认！");
                    return;
                }
                if(string.IsNullOrEmpty(GlobalValues.GetSetting().FileName))
                {
                    GrowlModel.Warning("未设置存放文件路径！");
                    return;
                }
                string time1 = StartTime?.ToString(StringProcess.TimeFormat);
                string time2 = EndTime?.ToString(StringProcess.TimeFormat);
                var ls = GlobalValues.GetData().Query<TaskHisInfo>(x => String.Compare(x.implementtime, time1, StringComparison.Ordinal) >= 0 &&
                String.Compare(x.implementtime, time2, StringComparison.Ordinal) <= 0);
                List<TaskHisClass> taskHisClasses = new List<TaskHisClass>();
                foreach (var l in ls)
                {
                    if (string.IsNullOrEmpty(l.implementtime) || string.IsNullOrEmpty(l.finishtime)) continue;
                    var time = StringProcess.RetNowTimeInt(l.implementtime, l.finishtime);
                    TaskHisClass taskHisClass = new TaskHisClass()
                    {
                        taskid=string.IsNullOrEmpty(l.taskid)?"": l.taskid,
                        devidget= string.IsNullOrEmpty(l.devidget) ? "" : l.taskid,
                        devidgetput = string.IsNullOrEmpty(l.devidgetput) ? "" : l.taskid,
                        devidput = string.IsNullOrEmpty(l.devidput) ? "" : l.taskid,
                        agvdevid = $"{l.agvdevid}",
                        devid = string.IsNullOrEmpty(l.devid) ? "" : l.devid,
                        code = string.IsNullOrEmpty(l.code) ? "" : l.code,
                        createtime = string.IsNullOrEmpty(l.createtime) ? "" : l.createtime,
                        implementtime = string.IsNullOrEmpty(l.implementtime) ? "" : l.implementtime,
                        completetime = string.IsNullOrEmpty(l.completetime) ? "" : l.completetime,
                        finishtime = string.IsNullOrEmpty(l.finishtime) ? "" : l.finishtime,
                        time =$"{time}"
                    };
                    taskHisClasses.Add(taskHisClass);
                }
                GlobalValues.GetExportCsv().Export_Tests<TaskHisClass>($"{GlobalValues.GetSetting().FileName}\\{StringProcess.NowTime2}.csv", taskHisClasses);
                //GlobalValues.GetExportCsv().Export_Tests<TaskHisClass>($"{StringProcess.NowTime}.csv", taskHisClasses);
                GrowlModel.Success($"导出成功！");
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"导出数据报错：{ex.Message}！");
            }
        }
        /// <summary>
        /// 任务号搜索
        /// </summary>
        /// <param name="obj"></param>
        public override void BtnEleven(object obj)
        {
            string value = $"{obj}";
            try
            {
                Lists.Clear();
                var querylists = GlobalValues.GetData().Query<TaskHisInfo>(x => x.taskid.Contains(value));
                Lists.AddRange(querylists);
                GrowlModel.Success($"模糊查询-{value}成功！");
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"模糊查询-{value}失败：{ex.Message}！");
            }
        }
    }
}
