using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using Microsoft.Xaml.Behaviors.Media;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    public class InterfaceUseClass
    {
        private LogClass LogClass { get; set; }

        public InterfaceUseClass()
        {
            LogClass = new LogClass("接口日志记录");
        }
        public bool WritePostOrGet(bool ispost,int addresstype, object lists,ref string strResult)
        {
            bool b = false;
            var sysaddress = GlobalValues.GetData().FirstOrDefault<SysAddressInfo>(x => x.addresstype == addresstype&&x.isenable);
            if (sysaddress == null||string.IsNullOrEmpty(sysaddress.address))
            {
                strResult = $"未找到接口类型-{addresstype}信息或者未启用";
                return b;
            }
            string value=JsonConvert.SerializeObject(lists);
            if (ispost)
            {
                b = WritePost(sysaddress.address, value, ref strResult);
            }
            else
            {
                b = WriteGet(sysaddress.address, ref strResult);
            }
            return b;
        }
        /// <summary>
        /// Post请求
        /// </summary>
        /// <param name="url"></param>
        /// <param name="value"></param>
        /// <param name="strResult"></param>
        /// <returns></returns>
        private bool WritePost(string url, string value, ref string strResult)
        {
            bool b = false;
            LogClass.Push($"接口地址：{url} 传入参数：{value}");
            try
            {

                using (var client = new HttpClient())
                {
                    client.Timeout = new TimeSpan(0, 0, 10);
                    HttpContent content = new StringContent(value);
                    content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
                    var response = client.PostAsync(url, content);
                    response.Wait();
                    var result = response.Result;
                    if (result.StatusCode == HttpStatusCode.OK)
                    {
                        var readString = result.Content.ReadAsStringAsync();
                        strResult = readString.Result;
                        b = true;
                    }
                    else
                    {
                        strResult = $"上传接口返回接口状态错误：{result.StatusCode}";

                    }
                }
            }
            catch (Exception ex)
            {
                strResult = $"上传接口引发错误：{ex.Message}";

            }
            LogClass.Push($"返回参数：{strResult}");
            return b;
        }
        /// <summary>
        /// Get请求
        /// </summary>
        /// <param name="url"></param>
        /// <param name="strResult"></param>
        /// <returns></returns>
        private bool WriteGet(string url, ref string strResult)
        {
            try
            {
                LogClass.Push($"接口地址：{url}");
                using (var client = new HttpClient())
                {
                    client.Timeout = new TimeSpan(0, 0, 10);
                    var response = client.GetAsync(url);
                    response.Wait();
                    var result = response.Result;
                    if (result.StatusCode == HttpStatusCode.OK)
                    {
                        var readString = result.Content.ReadAsStringAsync();
                        strResult = readString.Result;
                        return true;
                    }
                    else
                    {
                        strResult = $"上传接口返回接口状态错误：{result.StatusCode}";
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
                strResult = $"上传接口引发错误：{ex.Message}";
                return false;
            }

        }
    }
}
