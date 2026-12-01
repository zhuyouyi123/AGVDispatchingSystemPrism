using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemInterface.EFModel;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Http;

namespace AGVDispatchingSystemInterface.Controllers
{
    /// <summary>
    /// PDA用户登录接口：校验账号密码与 PDA 登录权限，成功时返回卡号供 PDA 后续扫码操作。
    /// 调用地址形如 /api/SysUser/UserLogin。
    /// </summary>
    public class SysUserController : ApiController
    {
        /// <summary>
        /// 用户登录调用接口
        /// </summary>
        /// <param name="obj">请求体：JSON 反序列化后按 LoginClass 解析（username/password 明文）</param>
        /// <returns>JSON 字符串包在 HttpResponseMessage 中：{code:是否登录成功, msg:失败原因, cardcode:卡号}；HTTP 状态恒为 200，靠 code 判断结果</returns>
        [HttpPost]
        public HttpResponseMessage UserLogin([FromBody] object obj)
        {
            // 登录涉及用户表查询，用固定字符串锁做接口级串行，避免并发时重复校验/写日志错乱
            lock ("UserLogin")
            {
                string value = $"{obj}";
                string msg = UserLoginMsg(value);
                GlobalValues.GetData().Push($"接口名：UserLogin；时间：{StringProcess.NowTime};请求参数：{value};返回参数：{msg}");
                return new HttpResponseMessage { Content = new StringContent(msg, System.Text.Encoding.UTF8, "application/json") };
            }
        }

        /// <summary>
        /// 登录校验核心逻辑：先按 MD5(用户名@密码) 匹配用户，再检查其角色是否存在、是否具备 PDA 登录权限；
        /// 任一环节不通过都只填 msg 不抛异常，成功则回填 code=true 与 cardcode。
        /// </summary>
        /// <param name="value">请求体 JSON 字符串</param>
        /// <returns>序列化后的 SysUserClass（{code, msg, cardcode}）</returns>
        private string UserLoginMsg(string value)
        {
            SysUserClass sysUserClass = new SysUserClass();
            try
            {
                LoginClass loginClass = JsonConvert.DeserializeObject<LoginClass>(value);
                // 库里存的是加盐（用户名@密码）后的 MD5，故入库前先做同样运算
                string pw = StringProcess.GetMD5String(loginClass.username, loginClass.password);
                var user = GlobalValues.GetData().FirstOrDefault<SysUserInfo>(x => x.username == loginClass.username && x.password == pw);
                if (user == null)
                {
                    sysUserClass.msg = "用户信息不存在！";
                }
                else
                {
                    // 用户必须绑定有效角色，角色的 pdaloginmanagement 决定能否登录 PDA
                    var sysrollinfo = GlobalValues.GetData().FirstOrDefault<SysRollInfo>(x => x.id == user.sysrollinfoid);
                    if (sysrollinfo == null)
                    {
                        sysUserClass.msg = "用户信息没有确定角色权限！";
                    }
                    else
                    {
                        if (!sysrollinfo.pdaloginmanagement)
                        {
                            sysUserClass.msg = "用户信息没有登录PDA权限！";
                        }
                        else
                        {
                            sysUserClass.code = true;
                            sysUserClass.cardcode = user.cardcode;
                        }
                    }
                }

            }
            catch (Exception ex)
            {
                sysUserClass.msg = ex.Message;
            }
            return JsonConvert.SerializeObject(sysUserClass);
        }
    }
}
