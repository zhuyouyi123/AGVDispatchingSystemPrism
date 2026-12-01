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
    /// 系统接口地址管理 ViewModel（对应 SysAddressMgrView，"Sys-接口管理"菜单）。
    /// 管理 SysAddressInfo 表：这类记录对应 WMS/上位系统等外部接口的地址与参数，接口种类由 InterfaceEnumList 内置枚举定义。
    /// 刷新时先为枚举里每种接口补齐一条空记录（保证表格行不缺项），再叠加数据库中已有的配置。
    /// </summary>
    public class SysAddressMgrViewModel : BaseViewModel<SysAddressInfo>
    {
        /// <summary>
        /// 构造函数：注入区域管理器与弹窗服务后立即刷新列表。
        /// </summary>
        public SysAddressMgrViewModel(IRegionManager regionManager, IDialogService dialogService) : base(regionManager, dialogService)
        {
            BtnOne();
        }

        /// <summary>
        /// 按钮一：刷新。清空列表后先按内置接口枚举补齐缺失记录，再加载库中全部接口地址配置。
        /// </summary>
        public override void BtnOne()
        {
            lock ("BtnOne")
            {
                try
                {
                    Lists.Clear();
                    //遍历内置接口枚举，缺失的接口种类自动插入一条占位记录
                    foreach (var list in GlobalValues.InterfaceEnumList)
                    {
                        AddSysAddressInfo(list);
                    }
                    var lists =GlobalValues.GetData().Query<SysAddressInfo>();
                    Lists.AddRange(lists);
                    GrowlModel.Success($"刷新数据成功！");
                }
                catch (Exception ex)
                {
                    GrowlModel.Error($"刷新数据报错：{ex.Message}！");
                }
            }
        }


        /// <summary>
        /// 确保指定接口类型在数据库中存在记录：不存在则按枚举项描述新建一条（地址等字段留空待用户填写）。
        /// </summary>
        /// <param name="val_Des">接口枚举项，Val 为接口类型标识，Description 为接口名称</param>
        private void AddSysAddressInfo(Val_Des val_Des)
        {
            SysAddressInfo sysAddressInfo = GlobalValues.GetData().FirstOrDefault<SysAddressInfo>(x => x.addresstype == val_Des.Val);
            if (sysAddressInfo == null)
            {
                sysAddressInfo = new SysAddressInfo()
                {
                    addresstype = val_Des.Val,
                    remark = val_Des.Description,
                };
                GlobalValues.GetData().Insert<SysAddressInfo>(sysAddressInfo);
            }
        }
    }
}
