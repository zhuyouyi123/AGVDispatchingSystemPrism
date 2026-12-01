using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Common
{
    /// <summary>
    /// 主菜单栏菜单项模型。
    /// 描述左侧/顶部导航菜单的一条记录（图标、显示名、对应页面命名空间、是否启用），
    /// 由菜单 View 绑定后点击即可导航到对应功能页。
    /// </summary>
    public class MenuBarClass
    {
        /// <summary>
        /// 菜单图标
        /// </summary>
        private string icon;

        /// <summary>菜单图标资源路径</summary>
        public string Icon
        {
            get { return icon; }
            set { icon = value; }
        }

        /// <summary>
        /// 菜单名称
        /// </summary>
        private string title;

        /// <summary>菜单显示名称</summary>
        public string Title
        {
            get { return title; }
            set { title = value; }
        }

        /// <summary>
        /// 菜单命名空间
        /// </summary>
        private string nameSpace;

        /// <summary>菜单对应的页面命名空间（用于导航定位目标 View）</summary>
        public string NameSpace
        {
            get { return nameSpace; }
            set { nameSpace = value; }
        }

        /// <summary>
        /// 是否启用
        /// </summary>
        private bool isEnable;

        /// <summary>该菜单是否启用（false 时通常置灰不可点击）</summary>
        public bool IsEnable
        {
            get { return isEnable; }
            set { isEnable = value; }
        }

    }
}
