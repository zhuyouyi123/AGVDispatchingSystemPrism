using System.Web.Http;
using WebActivatorEx;
using AGVDispatchingSystemInterface;
using Swashbuckle.Application;

// 通过 WebActivator 在应用启动（PreApplicationStartMethod）时自动调用 SwaggerConfig.Register，
// 无需在 Global.asax 中手工注册；生成文档地址为 /swagger
[assembly: PreApplicationStartMethod(typeof(SwaggerConfig), "Register")]

namespace AGVDispatchingSystemInterface
{
    /// <summary>
    /// Swagger（Swashbuckle）接口文档配置：开启 Swagger 文档与 UI，并引入 XML 注释让文档显示中文说明。
    /// </summary>
    public class SwaggerConfig
    {
        /// <summary>
        /// 启用 Swagger：注册一个 v1 版本，并加载项目生成的 XML 注释文件
        /// </summary>
        public static void Register()
        {
            var thisAssembly = typeof(SwaggerConfig).Assembly;

            GlobalConfiguration.Configuration
                .EnableSwagger(c =>
                {
                    // 文档版本与标题（显示在 Swagger UI 顶部）
                    c.SingleApiVersion("v1", "AGVDispatchingSystemInterface");
                    // 读取 XML 注释：Controller 与 DTO 上的 /// 说明会显示在接口文档里
                    c.IncludeXmlComments(GetXmlCommentsPath());
                })
                .EnableSwaggerUi(c =>
                {
                });
        }

        /// <summary>
        /// 拼接 XML 注释文件路径：需在项目属性中开启"生成 XML 文档文件"，生成到 bin 目录下
        /// </summary>
        /// <returns>XML 注释文件的绝对路径</returns>
        private static string GetXmlCommentsPath()
        {
            return string.Format("{0}/bin/AGVDispatchingSystemInterface.xml", System.AppDomain.CurrentDomain.BaseDirectory);
        }
    }
}
