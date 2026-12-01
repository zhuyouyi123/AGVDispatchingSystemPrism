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
    /// <summary>
    /// 与 WMS/上层系统交互的 HTTP 客户端封装，由 GlobalValues.GetInterfaceUseClass() 全局持有。
    /// 提供 JSON 的 POST（WritePost）与 GET（WriteGet）两个基础能力；
    /// 统一记录请求/响应日志，并通过 ref 参数把响应体或错误信息回传给调用方。
    /// </summary>
    public class InterfaceUseClass
    {
        // 预留的接口串行锁标识
        private string inlock = "meslock";
        // 接口日志
        private LogClass LogClass { get; set; }

        /// <summary>
        /// 构造函数：初始化接口日志对象。
        /// </summary>
        public InterfaceUseClass()
        {
            LogClass = new LogClass("接口日志记录");
        }

        /// <summary>
        /// POST 请求：以 application/json 发送 value 到 url，最多等待 120 秒。
        /// 返回 true 表示 HTTP 200 且已把响应体写入 strResult；
        /// 返回 false 表示状态码非 200 或发生异常，strResult 中为错误描述。
        /// </summary>
        /// <param name="url">接口地址</param>
        /// <param name="value">请求体（JSON 字符串）</param>
        /// <param name="strResult">输出：响应体内容或错误信息</param>
        /// <returns>true=请求成功(HTTP 200)；否则 false</returns>
        public bool WritePost(string url, string value, ref string strResult)
        {
            bool b = false;
            LogClass.Push($"传入参数：{value}");
            try
            {
                using (var client = new HttpClient())
                {
                    // 120 秒超时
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
        /// GET 请求：请求 url，最多等待 10 秒。
        /// 返回 true 表示 HTTP 200 且已把响应体写入 strResult；
        /// 返回 false 表示状态码非 200 或发生异常，strResult 中为错误描述。
        /// </summary>
        /// <param name="url">接口地址</param>
        /// <param name="strResult">输出：响应体内容或错误信息</param>
        /// <returns>true=请求成功(HTTP 200)；否则 false</returns>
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