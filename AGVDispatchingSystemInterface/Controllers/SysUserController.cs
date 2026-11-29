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
    /// PDA用户登录接口
    /// </summary>
    public class SysUserController : ApiController
    {
        /// <summary>
        /// 用户登录调用接口
        /// </summary>
        /// <param name="obj"></param>
        /// <returns></returns>
        [HttpPost]
        public HttpResponseMessage UserLogin([FromBody] object obj)
        {
            lock ("UserLogin")
            {
                string value = $"{obj}";
                string msg = UserLoginMsg(value);
                GlobalValues.GetData().Push($"接口名：UserLogin；时间：{StringProcess.NowTime};请求参数：{value};返回参数：{msg}");
                return new HttpResponseMessage { Content = new StringContent(msg, System.Text.Encoding.UTF8, "application/json") };
            }
        }

        private string UserLoginMsg(string value)
        {
            SysUserClass sysUserClass = new SysUserClass();
            try
            {
                LoginClass loginClass = JsonConvert.DeserializeObject<LoginClass>(value);
                string pw = StringProcess.GetMD5String(loginClass.username, loginClass.password);
                var user = GlobalValues.GetData().FirstOrDefault<SysUserInfo>(x => x.username == loginClass.username && x.password == pw);
                if (user == null)
                {
                    sysUserClass.msg = "用户信息不存在！";
                }
                else
                {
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
