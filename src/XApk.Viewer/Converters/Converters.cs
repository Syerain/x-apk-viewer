using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using XApkViewer.Models;
using XApkViewer.Theming;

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

/// <summary>
/// Resolves a palette brush by key at conversion time, so a theme change is
/// reflected as soon as the binding is re-evaluated.
/// </summary>
internal static class PaletteBrush
{
    public static Brush Get(string key, Color fallback) =>
        ThemeManager.Brush(key) ?? new SolidColorBrush(fallback);
}

public sealed class SeverityToBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is IssueSeverity severity)
        {
            return severity switch
            {
                IssueSeverity.Critical => PaletteBrush.Get("CriticalBrush", Color.FromRgb(0xC4, 0x2B, 0x1C)),
                IssueSeverity.Warning => PaletteBrush.Get("WarningBrush", Color.FromRgb(0x9D, 0x5D, 0x00)),
                _ => PaletteBrush.Get("AccentBrush", Color.FromRgb(0x00, 0x78, 0xD4)),
            };
        }

        return PaletteBrush.Get("AccentBrush", Color.FromRgb(0x00, 0x78, 0xD4));
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class SeverityToBackgroundConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is IssueSeverity severity)
        {
            return severity switch
            {
                IssueSeverity.Critical => PaletteBrush.Get("CriticalLightBrush", Color.FromRgb(0xFD, 0xE7, 0xE9)),
                IssueSeverity.Warning => PaletteBrush.Get("WarningLightBrush", Color.FromRgb(0xFF, 0xF4, 0xCE)),
                _ => PaletteBrush.Get("InfoLightBrush", Color.FromRgb(0xE5, 0xF1, 0xFB)),
            };
        }

        return PaletteBrush.Get("InfoLightBrush", Color.FromRgb(0xE5, 0xF1, 0xFB));
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class SignatureStatusBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object parameter, CultureInfo culture) =>
        (value as string) switch
        {
            "ok" => PaletteBrush.Get("SuccessBrush", Color.FromRgb(0x10, 0x7C, 0x10)),
            "warn" => PaletteBrush.Get("WarningBrush", Color.FromRgb(0x9D, 0x5D, 0x00)),
            _ => PaletteBrush.Get("CriticalBrush", Color.FromRgb(0xC4, 0x2B, 0x1C)),
        };

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class SignatureStatusBackgroundConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object parameter, CultureInfo culture) =>
        (value as string) switch
        {
            "ok" => PaletteBrush.Get("SuccessLightBrush", Color.FromRgb(0xDF, 0xF6, 0xDD)),
            "warn" => PaletteBrush.Get("WarningLightBrush", Color.FromRgb(0xFF, 0xF4, 0xCE)),
            _ => PaletteBrush.Get("CriticalLightBrush", Color.FromRgb(0xFD, 0xE7, 0xE9)),
        };

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class PhraseConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object parameter, CultureInfo culture) =>
        Localization.S.Phrase(value as string);

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class ComponentKindConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object parameter, CultureInfo culture)
    {
        string kind = value as string ?? string.Empty;
        string key = kind switch
        {
            "Activity" => "S.Kind.Activity",
            "Activity alias" => "S.Kind.ActivityAlias",
            "Service" => "S.Kind.Service",
            "Receiver" => "S.Kind.Receiver",
            "Provider" => "S.Kind.Provider",
            _ => string.Empty,
        };

        return key.Length == 0 ? kind : Localization.S.L(key);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class LanguageLabelConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object parameter, CultureInfo culture)
    {
        string setting = value as string ?? "auto";
        return setting.ToLowerInvariant() switch
        {
            "zh" => "中文",
            "en" => "English",
            _ => Localization.S.IsChinese ? "跟随系统" : "Follow system",
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
