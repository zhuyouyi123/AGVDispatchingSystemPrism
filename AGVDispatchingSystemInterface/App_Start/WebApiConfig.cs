using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Http;
using System.Web.Http.Cors;

namespace AGVDispatchingSystemInterface
{
    /// <summary>
    /// Web API 启动配置：开启跨域、注册特性路由与默认路由。
    /// </summary>
    public static class WebApiConfig
    {
        /// <summary>
        /// 注册 Web API 配置，由 Global.asax.cs 的 Application_Start 调用
        /// </summary>
        /// <param name="config">全局 HttpConfiguration</param>
        public static void Register(HttpConfiguration config)
        {
            // 放开所有来源、所有请求头、所有方法（PDA/上层系统直连，不做来源限制）
            config.EnableCors(new EnableCorsAttribute("*", "*", "*"));
            // Web API 配置和服务

            // Web API 路由
            // 先启用 [Route] 等特性路由，再挂默认路由，特性路由优先级更高
            config.MapHttpAttributeRoutes();

            // 默认路由：api/{controller}/{action}/{id}，即 /api/Task/WirteTask 这样的显式方法名调用；id 可省略
            config.Routes.MapHttpRoute(
                name: "DefaultApi",
                routeTemplate: "api/{controller}/{action}/{id}",
                defaults: new { id = RouteParameter.Optional }
            );
        }
    }
}
