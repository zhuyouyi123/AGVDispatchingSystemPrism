using System.Web.Http;
using WebActivatorEx;
using AGVDispatchingSystemInterface;
using Swashbuckle.Application;

[assembly: PreApplicationStartMethod(typeof(SwaggerConfig), "Register")]

namespace AGVDispatchingSystemInterface
{
    public class SwaggerConfig
    {
        public static void Register()
        {
            var thisAssembly = typeof(SwaggerConfig).Assembly;

            GlobalConfiguration.Configuration
                .EnableSwagger(c =>
                {
                    c.SingleApiVersion("v1", "AGVDispatchingSystemInterface");
                    c.IncludeXmlComments(GetXmlCommentsPath());
                })
                .EnableSwaggerUi(c =>
                {
                });
        }

        private static string GetXmlCommentsPath()
        {
            return string.Format("{0}/bin/AGVDispatchingSystemInterface.xml", System.AppDomain.CurrentDomain.BaseDirectory);
        }
    }
}
