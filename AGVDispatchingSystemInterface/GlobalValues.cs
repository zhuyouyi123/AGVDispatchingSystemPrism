using AGVDispatchingSystemEFModel;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

namespace AGVDispatchingSystemInterface
{
    /// <summary>
    /// 服务端全局单例容器：目前只托管仓储对象 EFServiceBase，供各 Controller 直接取用。
    /// 用双重判断（?? + lock）实现懒加载单例，避免每个请求都 new 一次仓储。
    /// </summary>
    public class GlobalValues
    {
        /// <summary>
        /// 单例创建用的同步锁
        /// </summary>
        private static object eflockobj = new object();
        /// <summary>
        /// 全局唯一的仓储实例（延迟到首次访问时创建）
        /// </summary>
        private static EFServiceBase efServiceBase { get; set; }
        /// <summary>
        /// 获取全局仓储实例：首次调用时创建，之后直接复用；内部加锁保证并发下只创建一次
        /// </summary>
        /// <returns>仓储对象 EFServiceBase</returns>
        public static EFServiceBase GetData()
        {
            lock (eflockobj)
            {
                return efServiceBase ?? (efServiceBase = new EFServiceBase());
            }
        }

        //private static string inlock = "inlock";
        //private static InterfaceUseClass interfaceUseClass { get; set; }
        //public static InterfaceUseClass GetInterfaceUseClass()
        //{
        //    lock (inlock)
        //    {
        //        return interfaceUseClass ?? (interfaceUseClass = new InterfaceUseClass());
        //    }
        //}
    }
}