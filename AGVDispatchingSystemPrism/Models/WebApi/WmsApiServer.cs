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
    /// <summary>
    /// WMS 回传服务（HTTP 自宿主）。调度系统在这里对外暴露回调接口，供 WMS 在任务节点上主动通知 AGV，
    /// 与“调度系统主动调用 WMS 上行接口”的方向相反，属于下行回调通道。
    /// <para>
    /// 当前实现状态：<see cref="Start"/> 内启动 HttpSelfHostServer 的代码已整段注释（接口地址取 SysAddressInfo 的方案停用），
    /// 因此服务实际未监听；但 <see cref="WmsApiController"/> 的接口契约与回调标志字典仍在使用，
    /// 由后续按需恢复宿主启动即可生效。
    /// </para>
    /// </summary>
    public static class WmsApiServer
    {
        /// <summary>
        /// HTTP 自宿主服务实例；Start 中创建，用于监听 WMS 的回调请求。
        /// </summary>
        private static HttpSelfHostServer _server;
        /// <summary>
        /// 回调等待标志表：key 为任务号，value 表示该任务是否已收到 WMS 的“中途点/取放货完成”回复。
        /// AGV 侧在等待某任务反馈时先写入 false 占位，收到回调后由接口置为 true。
        /// </summary>
        public static Dictionary<string, bool> WmsCallbackFlag = new Dictionary<string, bool>();
        /// <summary>
        /// 保护 WmsCallbackFlag 的互斥锁：接口线程置位与业务线程轮询读取必须串行，避免并发读写字典异常。
        /// </summary>
        public static object WmsLock = new object();

        /// <summary>
        /// 启动 WMS 回调监听服务。原实现从 SysAddressInfo 读取 InterfaceEnum.DeviceGetPutFinish 配置的监听地址，
        /// 再以 HttpSelfHostConfiguration + 默认控制器解析器 + 路由 "{controller}/{action}" 启动自宿主。
        /// 目前该段逻辑整体注释停用，方法等价于空实现，启动失败也不影响 AGV 主流程。
        /// </summary>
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

    /// <summary>
    /// WMS 回调控制器：接收 WMS 对 AGV 任务的节点反馈。路由为 /DeviceGetPutFinish，请求体为 TaskCompleteClass（JSON）。
    /// </summary>
    public class WmsApiController : ApiController
    {
        /// <summary>
        /// 等待WMS反馈“中途点”执行状态
        /// 接口地址：/DeviceGetPutFinish
        /// <para>
        /// 判定逻辑：以 taskid 在 <see cref="WmsApiServer.WmsCallbackFlag"/> 中查表——
        /// AGV 正在等待该任务（字典有该 key）时置 true 并返回成功；否则视为迟到或非法回调，返回失败。
        /// 该标志只做“已到达”通知，具体任务状态由 AGV 侧轮询该标志后自行推进。
        /// </para>
        /// </summary>
        /// <param name="request">WMS 提交的任务反馈（taskid 必填；taskstate、reqtime 本方法未使用）</param>
        /// <returns>统一 JSON：code=true 表示已受理；code=false 时 msg 说明原因（参数为空、taskid 为空、AGV 未在等待、异常信息）</returns>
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
                // 加锁保证与业务线程对字典的读写互斥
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
