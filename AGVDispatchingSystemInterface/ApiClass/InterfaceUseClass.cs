using AGVDispatchingSystemEFModel;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemInterface
{
    /// <summary>
    /// 对外 HTTP 接口调用封装：向上层系统 POST/GET 报文，并把请求、响应都记入"接口日志记录"。
    /// 所有方法都不抛异常——失败时通过返回值/出参告知调用方，避免把网络异常扩散到业务逻辑。
    /// </summary>
    public class InterfaceUseClass
    {
        /// <summary>
        /// 接口日志（写入 "接口日志记录" 文件）
        /// </summary>
        private LogClass LogClass { get; set; }

        /// <summary>
        /// 构造时创建日志对象
        /// </summary>
        public InterfaceUseClass()
        {
            LogClass = new LogClass("接口日志记录");
        }

        /// <summary>
        /// Post请求
        /// </summary>
        /// <param name="url">目标接口地址</param>
        /// <param name="value">请求体（JSON 字符串）</param>
        /// <param name="strResult">输出参数：响应正文；失败时为错误描述</param>
        /// <returns>true 返回 HTTP 200；false 状态码异常或发生异常（已记日志，不抛出）</returns>
        public bool WritePost(string url, string value, ref string strResult)
        {
            bool b = false;
            LogClass.Push($"传入参数：{value}");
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
        /// <param name="url">目标接口地址（含查询参数）</param>
        /// <param name="strResult">输出参数：响应正文；失败时为错误描述</param>
        /// <returns>true 返回 HTTP 200；false 状态码异常或发生异常</returns>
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

        /// <summary>
        /// 通用实体模型验证（DataAnnotations 特性校验）
        /// </summary>
        /// <typeparam name="T">模型实体类型</typeparam>
        /// <param name="model">待校验实体对象</param>
        /// <param name="errorMsg">校验失败错误信息</param>
        /// <returns>true-校验通过 false-校验失败</returns>
        public static bool Validate<T>(T model, out string errorMsg)
        {
            errorMsg = string.Empty;

            // 空对象直接拦截
            if (model == null)
            {
                errorMsg = "入参实体不能为空";
                return false;
            }

            var context = new ValidationContext(model);
            var results = new List<ValidationResult>();
            bool isValid = Validator.TryValidateObject(model, context, results, true);

            if (!isValid && results.Any())
            {
                errorMsg = $"入参校验失败：{string.Join("；", results.Select(x => x.ErrorMessage))}";
            }

            return isValid;
        }

    }
}