using AGVDispatchingSystemPrism.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.ViewModels
{
    /// <summary>
    /// 首页地图底图图元 ViewModel（对应 MAPView）。
    /// 本身不持有数据：地图的站点与线路由 MAPView 在 Loaded 时直接从数据库绘制，
    /// 它只是占一个"图元"位置，使底图能和其他图元一起放进首页的图元集合统一管理。
    /// </summary>
    public class MAPViewModel: BaseMinViewModelTemplate
    {
    }
}
