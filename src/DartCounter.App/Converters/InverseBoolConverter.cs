using System.Globalization;
using System.Windows.Data;

namespace DartCounter.App.Converters;

public sealed class InverseBoolConverter : IValueConverter
{
  public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
  {
    return value is not true;
  }

  public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
      => value is not true;
}