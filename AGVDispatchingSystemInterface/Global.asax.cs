using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Http;
using System.Web.Routing;

namespace AGVDispatchingSystemInterface
{
    /// <summary>
    /// WebAPI 应用入口：托管管道启动时（Application_Start）注册路由等 Web API 配置，
    /// Swagger 由 WebActivator 的 PreApplicationStartMethod 提前挂载，不在此处调用。
    /// </summary>
    public class WebApiApplication : System.Web.HttpApplication
    {
        /// <summary>
        /// 应用启动回调：加载 WebApiConfig 中定义的路由、CORS 等配置
        /// </summary>
        protected void Application_Start()
        {
            GlobalConfiguration.Configure(WebApiConfig.Register);
        }
    }
}
