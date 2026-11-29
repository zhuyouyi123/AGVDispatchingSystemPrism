using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace AGVDispatchingSystemInterface
{
    public class LoginClass
    {
        /// <summary>
        /// 用户
        /// </summary>
        public string username { get; set; }
        /// <summary>
        /// 密码
        /// </summary>
        public string password { get; set; }
    }
    public class SysUserClass
    {
        /// <summary>
        /// 是否成功
        /// </summary>
        public bool code { get; set; }
        /// <summary>
        /// 信息
        /// </summary>
        public string msg { get; set; }
        /// <summary>
        /// PDA自动模式
        /// </summary>
        public bool pdaautomaticmanagement { get; set; }
        /// <summary>
        /// PDA手动模式
        /// </summary>
        public bool pdamanualmanagement { get; set; }
        /// <summary>
        /// 卡号
        /// </summary>
        public string cardcode { get; set; }
    }
}