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
    /// <summary>
    /// 任务库存 ViewModel（对应 TaskMaterialMgrView，"Task-任务库存"菜单）。
    /// 管理 TaskMaterialInfo：库位上物料的库存记录，通过 agvlocationinfoid 关联库位(AgvLocationInfo)，
    /// code 为物料/批次编码。支持删除单条记录、按编码或库位编号模糊查询。
    /// </summary>
    public class TaskMaterialMgrViewModel : BaseViewModel<TaskMaterialInfo>
    {
        /// <summary>
        /// 构造函数：注入服务后立即刷新列表。
        /// </summary>
        public TaskMaterialMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }

        /// <summary>
        /// 按钮一：刷新。只取最近 ShowNumber 条库存记录（按 id 倒序）。
        /// </summary>
        public override void BtnOne()
        {
            try
            {
                Lists.Clear();
                //QueryByDescendingTake：按 id 倒序取前 N 条，N 来自系统参数 ShowNumber
                var list = GlobalValues.GetData().QueryByDescendingTake<TaskMaterialInfo, int>(x => x.id, GlobalValues.GetSetting().ShowNumber);
                Lists.AddRange(list);
                GrowlModel.Success($"刷新数据成功！");
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"刷新数据失败：{ex.Message}！");
            }
        }

        /// <summary>
        /// 按钮四：删除选中库存记录。需 datadeletemanagement 权限，删除后刷新列表。
        /// </summary>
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

        /// <summary>
        /// 按钮十一：模糊查询。命中条件为物料编码(code)包含关键字，或库存所属库位的库位编号(devid)包含关键字。
        /// </summary>
        public override void BtnEleven(object obj)
        {
            try
            {
                Lists.Clear();
                string value = $"{obj}";
                //先把库位编号模糊匹配的结果转成库位 id 集合，再与 code 匹配结果取并集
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
