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
    public class Converter_AGVViewBackground : IMultiValueConverter
    {
        object IMultiValueConverter.Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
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

        object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }

        object[] IMultiValueConverter.ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
