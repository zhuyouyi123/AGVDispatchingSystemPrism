using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Common
{
    /// <summary>
    /// 下拉框数据项的通用模型（Value-Description）。
    /// 项目里所有 ComboBox 的数据源都用它：Value 绑定实际值（通常是枚举整数值），
    /// Description 显示中文名称（来自枚举的 [Description]），由 GlobalValues.GetVal_Dess&lt;T&gt; 生成。
    /// </summary>
    public class Val_Des
    {
        /// <summary>数据项 ID（一般与 Val 相同，供 SelectedValue 绑定）</summary>
        public int ID { get; set; }
        /// <summary>实际值（枚举整数值或数据库值）</summary>
        public int Val { get; set; }
        /// <summary>字符串形式的值（部分页面按字符串保存时使用）</summary>
        public string Vals { get; set; }
        /// <summary>显示文本（枚举的中文描述）</summary>
        public string Description { get; set; }
    }
}
