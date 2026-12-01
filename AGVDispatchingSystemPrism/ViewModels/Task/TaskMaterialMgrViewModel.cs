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
    public class TaskMaterialMgrViewModel : BaseViewModel<TaskMaterialInfo>
    {
        public TaskMaterialMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }

        public override void BtnOne()
        {
            try
            {
                Lists.Clear();
                var list = GlobalValues.GetData().QueryByDescendingTake<TaskMaterialInfo, int>(x => x.id, GlobalValues.GetSetting().ShowNumber);
                Lists.AddRange(list);
                GrowlModel.Success($"刷新数据成功！");
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"刷新数据失败：{ex.Message}！");
            }
        }

        public override void BtnFour()
        {
            try
            {
                if (base.List == null) { GrowlModel.Warning("请先选择删除的数据再点击删除按钮！"); return; }
                if (!GlobalValues.RollEntity.datadeletemanagement) { GrowlModel.Warning("当前用户没有删除数据权限！"); return; }
                TaskMaterialInfo taskMaterialInfo = base.List as TaskMaterialInfo;
                bool b = GlobalValues.GetData().Delete<TaskMaterialInfo>(taskMaterialInfo);
                if (b) GrowlModel.Success($"删除数据成功！");
                else GrowlModel.Error($"删除数据失败！");
                BtnOne();
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"删除数据失败：{ex.Message}！");
            }
        }

        public override void BtnEleven(object obj)
        {
            try
            {
                Lists.Clear();
                string value = $"{obj}";
                var ls=GlobalValues.GetAgvLocationInfos().Where(x=>x.devid.Contains(value)).Select(x=>x.id).ToList();
                var list = GlobalValues.GetData().Query<TaskMaterialInfo>(x => x.code.Contains(value) || ls.Contains(x.agvlocationinfoid));
                Lists.AddRange(list);
                GrowlModel.Success($"模糊查询-{obj}成功！");
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"模糊查询-{obj}失败：{ex.Message}！");
            }
        }
    }
}
