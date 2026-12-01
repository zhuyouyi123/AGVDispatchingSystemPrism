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
    /// 物料类型管理 ViewModel（对应 SysMaterialMgrView，"Sys-物类管理"菜单）。
    /// 管理 SysMaterialInfo（物料类型定义），并维护 GlobalValues.MaterialTypes 下拉缓存。
    /// 关键约束：库位(AgvLocationInfo)通过 sysmaterialtype 字段引用物料类型，删除前必须先把这些库位的引用清空，
    /// 否则会留下指向已删除物料的悬空数据。
    /// </summary>
    public class SysMaterialMgrViewModel : BaseViewModel<SysMaterialInfo>
    {
        /// <summary>
        /// 构造函数：注入服务后立即刷新列表。
        /// </summary>
        public SysMaterialMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }

        /// <summary>
        /// 按钮四：删除选中物料类型。先解绑所有引用该物料类型的库位，再删除物料记录。
        /// </summary>
        public override void BtnFour()
        {
            try
            {
                if (base.List == null) { GrowlModel.Warning("请先选择删除的数据再点击删除按钮！"); return; }
                SysMaterialInfo sysMaterialInfo = base.List as SysMaterialInfo;
                //查出所有使用该物料类型的库位，逐个把物料类型置空，避免删除后库位指向不存在的物料
                var lists = GlobalValues.GetData().Query<AgvLocationInfo>(x => x.sysmaterialtype == sysMaterialInfo.sysmaterialtype);
                foreach (var list in lists)
                {
                    list.sysmaterialtype = null;
                }
                bool b = GlobalValues.GetData().Update<AgvLocationInfo>(lists);
                if (b)
                {
                    b = GlobalValues.GetData().Delete<SysMaterialInfo>(sysMaterialInfo);
                    if (b) GrowlModel.Success($"删除数据成功！");
                    else GrowlModel.Error($"删除数据失败！");
                }
                else
                {
                    GrowlModel.Error($"解绑信息失败！");
                }
                BtnOne();
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"删除数据报错：{ex.Message}！");
            }
        }
        /// <summary>
        /// 按钮一：刷新。加载物料类型列表，同时重建 GlobalValues.MaterialTypes 下拉缓存（首项为空项）。
        /// </summary>
        public override void BtnOne()
        {
            try
            {
                Lists.Clear();
                GlobalValues.MaterialTypes.Clear();
                var list = GlobalValues.GetData().Query<SysMaterialInfo>();
                GlobalValues.MaterialTypes.Add(new Val_Des());
                foreach (var l in list)
                {
                    GlobalValues.MaterialTypes.Add(new Val_Des() { ID = l.id, Vals = l.sysmaterialtype, Description = l.sysmaterialname });
                }
                Lists.AddRange(list);
                GrowlModel.Success($"刷新数据成功！");
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"刷新数据失败：{ex.Message}！");
            }
        }
        /// <summary>
        /// 按钮十一：按物料类型(materialtype)模糊搜索。
        /// </summary>
        public override void BtnEleven(object obj)
        {
            try
            {
                Lists.Clear();
                string value = $"{obj}";
                var list = GlobalValues.GetData().Query<SysMaterialInfo>(x => x.sysmaterialtype.Contains(value));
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
