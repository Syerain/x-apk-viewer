using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using XApkViewer.Models;

namespace XApkViewer.Converters;

public sealed class InverseBooleanToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is true ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object parameter, CultureInfo culture)
    {
        bool invert = string.Equals(parameter as string, "invert", StringComparison.OrdinalIgnoreCase);
        bool visible = value is not null;
        if (invert)
        {
            visible = !visible;
        }

        return visible ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class EmptyStringToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object parameter, CultureInfo culture)
    {
        bool invert = string.Equals(parameter as string, "invert", StringComparison.OrdinalIgnoreCase);
        bool hasText = value is string text && !string.IsNullOrWhiteSpace(text);
        if (invert)
        {
            hasText = !hasText;
        }

        return hasText ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class SeverityToBrushConverter : IValueConverter
{
    private static readonly Brush Critical = new SolidColorBrush(Color.FromRgb(0xC4, 0x2B, 0x1C));
    private static readonly Brush Warning = new SolidColorBrush(Color.FromRgb(0x9D, 0x5D, 0x00));
    private static readonly Brush Info = new SolidColorBrush(Color.FromRgb(0x00, 0x78, 0xD4));

    public object Convert(object? value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is IssueSeverity severity)
        {
            return severity switch
            {
                IssueSeverity.Critical => Critical,
                IssueSeverity.Warning => Warning,
                _ => Info,
            };
        }

        return Info;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class SeverityToBackgroundConverter : IValueConverter
{
    private static readonly Brush Critical = new SolidColorBrush(Color.FromRgb(0xFD, 0xE7, 0xE9));
    private static readonly Brush Warning = new SolidColorBrush(Color.FromRgb(0xFF, 0xF4, 0xCE));
    private static readonly Brush Info = new SolidColorBrush(Color.FromRgb(0xE5, 0xF1, 0xFB));

    public object Convert(object? value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is IssueSeverity severity)
        {
            return severity switch
            {
                IssueSeverity.Critical => Critical,
                IssueSeverity.Warning => Warning,
                _ => Info,
            };
        }

        return Info;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class SignatureStatusBrushConverter : IValueConverter
{
    private static readonly Brush Verified = new SolidColorBrush(Color.FromRgb(0x10, 0x7C, 0x10));
    private static readonly Brush Warning = new SolidColorBrush(Color.FromRgb(0x9D, 0x5D, 0x00));
    private static readonly Brush Critical = new SolidColorBrush(Color.FromRgb(0xC4, 0x2B, 0x1C));

    public object Convert(object? value, Type targetType, object parameter, CultureInfo culture)
    {
        string status = value as string ?? string.Empty;
        if (status == "Verified")
        {
            return Verified;
        }

        if (status.Contains("v1 only", StringComparison.OrdinalIgnoreCase))
        {
            return Warning;
        }

        return Critical;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class SignatureStatusBackgroundConverter : IValueConverter
{
    private static readonly Brush Verified = new SolidColorBrush(Color.FromRgb(0xDF, 0xF6, 0xDD));
    private static readonly Brush Warning = new SolidColorBrush(Color.FromRgb(0xFF, 0xF4, 0xCE));
    private static readonly Brush Critical = new SolidColorBrush(Color.FromRgb(0xFD, 0xE7, 0xE9));

    public object Convert(object? value, Type targetType, object parameter, CultureInfo culture)
    {
        string status = value as string ?? string.Empty;
        if (status == "Verified")
        {
            return Verified;
        }

        if (status.Contains("v1 only", StringComparison.OrdinalIgnoreCase))
        {
            return Warning;
        }

        return Critical;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
