using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AGVDispatchingSystemPrism.Common
{
    /// <summary>
    /// AGV 图元背景图片转换器（IMultiValueConverter）。
    /// 在 XAML 中把 AGV 的多个状态布尔属性按固定顺序作为多值绑定传入，
    /// 取第一个为 true 的状态，映射成对应的车体图片（红/紫/黄/灰/绿）；
    /// 都没有命中或转换异常时回退为第一张（红色）图片。
    /// </summary>
    public class Converter_AGVViewBackground : IMultiValueConverter
    {
        /// <summary>
        /// 多值转换：按 values 顺序找到第一个为 true 的布尔值，返回对应索引的图片；
        /// 若全部为 false 返回索引 0 的图片，异常时返回 null（不改变界面）。
        /// </summary>
        /// <param name="values">按状态顺序绑定的多个布尔值</param>
        /// <param name="targetType">目标类型</param>
        /// <param name="parameter">转换参数（未使用）</param>
        /// <param name="culture">区域文化</param>
        /// <returns>对应状态的 AGV 图片</returns>
        object IMultiValueConverter.Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            // 图片顺序与传入布尔值的顺序一一对应：0=红 1=紫 2=黄 3=灰 4=绿
            string[] solidColorBrushes = new string[]
            {
               "Assets/Images/20240930/红色.png",
               "Assets/Images/20240930/紫色.png",
               "Assets/Images/20240930/黄色.png",
               "Assets/Images/20240930/灰色.png",
               "Assets/Images/20240930/绿色.png",
            };
            try
            {
                // 优先级由绑定顺序决定，取第一个命中的状态
                for (int i = 0; i < values.Length; i++)
                {
                    var result = Convert.ToBoolean(values[i]);
                    if (result)
                    {
                        return new BitmapImage(new Uri(solidColorBrushes[i], UriKind.Relative));
                    }
                }
                return new BitmapImage(new Uri(solidColorBrushes[0], UriKind.Relative));
            }
            catch (Exception ex)
            {
                return null;
            }
        }

        /// <summary>
        /// 反向转换（不支持，抛 NotImplementedException）。
        /// </summary>
        object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// 反向转换（不支持，抛 NotImplementedException）。
        /// </summary>
        object[] IMultiValueConverter.ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
