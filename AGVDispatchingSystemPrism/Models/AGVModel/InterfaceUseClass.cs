using AGVDispatchingSystemEFModel;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using AGVDispatchingSystemPrism.Common;
using Newtonsoft.Json.Linq;
using System.IO;
using Microsoft.Xaml.Behaviors.Media;

namespace AGVDispatchingSystemPrism.Models
{
    public class InterfaceUseClass
    {
        private string inlock = "meslock";
        private LogClass LogClass { get; set; }

        public InterfaceUseClass()
        {
            LogClass = new LogClass("接口日志记录");
        }

        /// <summary>
        /// Post请求
        /// </summary>
        /// <param name="url"></param>
        /// <param name="value"></param>
        /// <param name="strResult"></param>
        /// <returns></returns>
        public bool WritePost(string url, string value, ref string strResult)
        {
            bool b = false;
            LogClass.Push($"传入参数：{value}");
            try
            {
                using (var client = new HttpClient())
                {
                    client.Timeout = new TimeSpan(0, 0, 120);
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
        public bool WriteGet(string url, ref string strResult)
        {
            try
            {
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