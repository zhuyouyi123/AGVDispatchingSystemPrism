using System;
using System.IO;
using System.Web;
using System.Web.Http;
using System.Web.Http.Description;
using System.Web.Http.Dispatcher;
using System.Web.Routing;
using Swagger.Net;

//[assembly: WebActivator.PreApplicationStartMethod(typeof(AGVDispatchingSystemInterface.App_Start.SwaggerNet), "PreStart")]
//[assembly: WebActivator.PostApplicationStartMethod(typeof(AGVDispatchingSystemInterface.App_Start.SwaggerNet), "PostStart")]
namespace AGVDispatchingSystemInterface.App_Start 
{
    /// <summary>
    /// 早期 Swagger.Net 版本的接入代码（已停用，启动特性被注释掉）。
    /// 当前项目实际使用 App_Start/SwaggerConfig.cs 中的 Swashbuckle，此处保留仅作参考。
    /// </summary>
    public static class SwaggerNet 
    {
        /// <summary>
        /// 注册 Swagger 文档路由 api/docs/{controller}（当前未被调用）
        /// </summary>
        public static void PreStart() 
        {
            RouteTable.Routes.MapHttpRoute(
                name: "SwaggerApi",
                routeTemplate: "api/docs/{controller}",
                defaults: new { swagger = true }
            );            
        }
        
        /// <summary>
        /// 注册 Swagger 动作过滤器，并把文档提供者替换为 XML 注释提供者（当前未被调用）
        /// </summary>
        public static void PostStart() 
        {
            var config = GlobalConfiguration.Configuration;

            config.Filters.Add(new SwaggerActionFilter());
            
            try
            {
                // 用项目生成的 XML 注释文件作为接口说明来源；文件缺失时给出明确提示
                config.Services.Replace(typeof(IDocumentationProvider),
                    new XmlCommentDocumentationProvider(HttpContext.Current.Server.MapPath("~/bin/AGVDispatchingSystemInterface.XML")));
            }
            catch (FileNotFoundException)
            {
                throw new Exception("Please enable \"XML documentation file\" in project properties with default (bin\\AGVDispatchingSystemInterface.XML) value or edit value in App_Start\\SwaggerNet.cs");
            }
        }
    }
}