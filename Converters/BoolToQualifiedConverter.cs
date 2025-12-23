using System;
using System.Globalization;
using System.Windows.Data;

namespace WeighingSystem.Converters
{
    public class BoolToQualifiedConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isQualified)
            {
                return isQualified ? "合格" : "不合格";
            }
            return "";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}

