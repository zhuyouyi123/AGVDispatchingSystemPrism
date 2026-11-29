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
    public class Converter_AutomaticDoorViewBackground : IMultiValueConverter
    {
        object IMultiValueConverter.Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            SolidColorBrush[] solidColorBrushes = new SolidColorBrush[]
            {
                ColorProcess.brDisconnected,
                ColorProcess.doorConnected,
            };
            try
            {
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
