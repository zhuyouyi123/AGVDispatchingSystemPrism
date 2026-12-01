using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Media;

namespace AGVDispatchingSystemPrism.Common
{
    /// <summary>
    /// 自动门图元背景色转换器（IMultiValueConverter）。
    /// 在 XAML 中把自动门的多个状态布尔属性按固定顺序绑定传入，
    /// 取第一个为 true 的状态映射成背景色：索引 0=灰色（未连接）、索引 1=绿色（已连接）。
    /// </summary>
    public class Converter_AutomaticDoorViewBackground : IMultiValueConverter
    {
        /// <summary>
        /// 多值转换：按 values 顺序找到第一个为 true 的布尔值并返回对应索引的背景色；
        /// 全部为 false 或异常时回退为索引 0 的灰色（视为未连接）。
        /// </summary>
        /// <param name="values">按状态顺序绑定的多个布尔值</param>
        /// <param name="targetType">目标类型</param>
        /// <param name="parameter">转换参数（未使用）</param>
        /// <param name="culture">区域文化</param>
        /// <returns>对应状态的背景画刷</returns>
        object IMultiValueConverter.Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            // 画刷顺序与传入布尔值顺序对应：0=未连接(灰) 1=已连接(绿)
            SolidColorBrush[] solidColorBrushes = new SolidColorBrush[]
            {
                ColorProcess.brDisconnected,
                ColorProcess.doorConnected,
            };
            try
            {
                // 取第一个命中的状态
                for (int i = 0; i < values.Length; i++)
                {
                    var result = Convert.ToBoolean(values[i]);
                    if (result)
                    {
                        return solidColorBrushes[i];
                    }
                }
                return solidColorBrushes[0];
            }
            catch (Exception ex)
            {
                return solidColorBrushes[0];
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
