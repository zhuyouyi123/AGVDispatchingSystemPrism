using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace AGVDispatchingSystemInterface
{
    /// <summary>
    /// 接口统一返回体：所有对外接口都返回该结构（序列化为 JSON），调用方只需判断 code。
    /// </summary>
    public class ResultClass
    {
        /// <summary>
        /// 业务是否成功（true 成功 / false 失败），注意它不等于 HTTP 状态码
        /// </summary>
        public bool code { get; set; }
        /// <summary>
        /// 说明信息：失败时为具体原因，成功时可能为空
        /// </summary>
        public string msg { get; set; }
    }
}