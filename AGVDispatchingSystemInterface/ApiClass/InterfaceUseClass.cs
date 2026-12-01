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
    public class InterfaceUseClass
    {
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