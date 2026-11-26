using System.Globalization;
using System.Windows;
using System.Windows.Data;
using DartCounter.App.ViewModels;

namespace DartCounter.App.Converters;

public sealed class AppPageToVisibilityConverter : IValueConverter
{
  public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
  {
    if (value is not AppPage current || parameter is not string s)
      return Visibility.Collapsed;
    if (!Enum.TryParse<AppPage>(s, out var target))
      return Visibility.Collapsed;
    return current == target ? Visibility.Visible : Visibility.Collapsed;
  }

  public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
      => throw new NotSupportedException();
}