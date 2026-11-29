using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Common
{
    public class MenuBarClass
    {
        /// <summary>
        /// 菜单图标
        /// </summary>
        private string icon;

        public string Icon
        {
            get { return icon; }
            set { icon = value; }
        }

        /// <summary>
        /// 菜单名称
        /// </summary>
        private string title;

        public string Title
        {
            get { return title; }
            set { title = value; }
        }

        /// <summary>
        /// 菜单命名空间
        /// </summary>
        private string nameSpace;

        public string NameSpace
        {
            get { return nameSpace; }
            set { nameSpace = value; }
        }

        /// <summary>
        /// 是否启用
        /// </summary>
        private bool isEnable;

        public bool IsEnable
        {
            get { return isEnable; }
            set { isEnable = value; }
        }

    }
}
