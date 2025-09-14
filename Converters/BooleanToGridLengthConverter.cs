using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace LiteMD.Converters
{
    public class BooleanToGridLengthConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isVisible && parameter is string widthParam)
            {
                if (isVisible && double.TryParse(widthParam, out double width))
                {
                    return new GridLength(width);
                }
            }

            return new GridLength(0);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is GridLength gridLength)
            {
                return gridLength.Value > 0;
            }

            return false;
        }
    }
}