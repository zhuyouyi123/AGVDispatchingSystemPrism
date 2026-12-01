using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Http;
using System.Web.Http.Dispatcher;
using System.Web.Http.SelfHost;

namespace AGVDispatchingSystemPrism.Models.WebApi
{
    public static class WmsApiServer
    {
        private static HttpSelfHostServer _server;
        public static Dictionary<string, bool> WmsCallbackFlag = new Dictionary<string, bool>();
        public static object WmsLock = new object();

        public static void Start()
        {
            try
            {
                //var interfaceEnum = InterfaceEnum.DeviceGetPutFinish;
                //var addressInfo = GlobalValues.GetData().FirstOrDefault<SysAddressInfo>(x => x.addresstype == (int)interfaceEnum);
                //if (addressInfo == null || string.IsNullOrWhiteSpace(addressInfo.address)) { return; }

                //string listenUrl = addressInfo.address.Trim();
                //var config = new HttpSelfHostConfiguration(listenUrl);
                //config.Services.Replace(typeof(IHttpControllerTypeResolver), new DefaultHttpControllerTypeResolver());
                //config.Routes.MapHttpRoute(name: "DefaultApi", routeTemplate: "{controller}/{action}");

                //_server = new HttpSelfHostServer(config);
                //_server.OpenAsync().Wait();
            }
            catch
            {
                // 启动失败不影响AGV系统
            }
        }

    }

    public class WmsApiController : ApiController
    {
        /// <summary>
        /// 等待WMS反馈“中途点”执行状态
        /// 接口地址：/DeviceGetPutFinish
        /// </summary>
        [HttpPost]
        public IHttpActionResult DeviceGetPutFinish(TaskCompleteClass request)
        {
            try
            {
                // 1. 基础校验
                if (request == null)
                    return Json(new { code = false, msg = "参数不能为空" });

                if (string.IsNullOrWhiteSpace(request.taskid))
                    return Json(new { code = false, msg = "taskid不能为空" });

                string taskId = request.taskid.Trim();

                // 【核心逻辑】默认返回 false；只有 AGV 正在等待这个 taskid，才返回 true；
                lock (WmsApiServer.WmsLock)
                {
                    if (WmsApiServer.WmsCallbackFlag.ContainsKey(taskId))
                    {
                        WmsApiServer.WmsCallbackFlag[taskId] = true;
                        return Json(new { code = true, msg = "成功" });
                    }
                    else
                    {
                        return Json(new { code = false, msg = "AGV未在等待该任务" });
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { code = false, msg = ex.Message });
            }
        }

    }
}
