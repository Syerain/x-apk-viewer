using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace XApkViewer.Theming;

public enum ThemeMode
{
    Auto,
    Light,
    Dark,
}

/// <summary>
/// Applies the light or dark palette, follows the Windows application theme when
/// the mode is automatic, and repaints the window chrome accordingly.
/// </summary>
internal static class ThemeManager
{
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const int DwmUseImmersiveDarkMode = 20;
    private const int DwmUseImmersiveDarkModeBefore20H1 = 19;

    private static readonly List<Window> Windows = new();
    private static DispatcherTimer? _pollTimer;
    private static string _appliedPalette = string.Empty;

    public static ThemeMode Mode { get; private set; } = ThemeMode.Auto;

    public static bool IsDark { get; private set; }

    public static event EventHandler? ThemeChanged;

    public static void Initialize(ThemeMode mode)
    {
        Mode = mode;
        Apply(force: true);
        StartPolling();
    }

    public static void SetMode(ThemeMode mode)
    {
        Mode = mode;
        Apply(force: true);
    }

    public static void RegisterWindow(Window window)
    {
        if (!Windows.Contains(window))
        {
            Windows.Add(window);
        }

        window.Closed += (_, _) => Windows.Remove(window);
        ApplyTitleBar(window);
    }

    private static void StartPolling()
    {
        if (_pollTimer is not null)
        {
            return;
        }

        _pollTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(2),
        };

        _pollTimer.Tick += (_, _) => Apply(force: false);
        _pollTimer.Start();
    }

    private static bool SystemPrefersDark()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(PersonalizeKey);
            object? value = key?.GetValue("AppsUseLightTheme");
            if (value is int appsUseLight)
            {
                return appsUseLight == 0;
            }
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            // Fall back to the light palette when the setting cannot be read.
        }

        return false;
    }

    private static void Apply(bool force)
    {
        bool dark = Mode switch
        {
            ThemeMode.Light => false,
            ThemeMode.Dark => true,
            _ => SystemPrefersDark(),
        };

        string palette = dark ? "Dark" : "Light";
        bool changed = palette != _appliedPalette;

        if (!force && !changed)
        {
            return;
        }

        IsDark = dark;
        _appliedPalette = palette;

        ResourceDictionary dictionary = LoadPalette(palette);
        Application application = Application.Current;
        if (application is not null)
        {
            IList<ResourceDictionary> merged = application.Resources.MergedDictionaries;
            int index = -1;
            for (int i = 0; i < merged.Count; i++)
            {
                string? source = merged[i].Source?.OriginalString;
                if (source is not null && source.Contains("Palette.", StringComparison.Ordinal))
                {
                    index = i;
                    break;
                }
            }

            if (index >= 0)
            {
                merged[index] = dictionary;
            }
            else if (merged.Count > 0)
            {
                merged.Insert(0, dictionary);
            }
            else
            {
                merged.Add(dictionary);
            }
        }

        foreach (Window window in Windows.ToList())
        {
            ApplyTitleBar(window);
        }

        ThemeChanged?.Invoke(null, EventArgs.Empty);
    }

    private static ResourceDictionary LoadPalette(string name)
    {
        var dictionary = new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/Theme/Palette.{name}.xaml", UriKind.Absolute),
        };

        // Touching a key forces the dictionary to load now rather than on first use,
        // so a broken palette fails at startup instead of in a binding.
        _ = dictionary["WindowBackgroundBrush"];
        return dictionary;
    }

    private static void ApplyTitleBar(Window window)
    {
        IntPtr handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
        {
            return;
        }

        int enabled = IsDark ? 1 : 0;
        try
        {
            if (DwmSetWindowAttribute(handle, DwmUseImmersiveDarkMode, ref enabled, sizeof(int)) != 0)
            {
                DwmSetWindowAttribute(handle, DwmUseImmersiveDarkModeBefore20H1, ref enabled, sizeof(int));
            }
        }
        catch (DllNotFoundException)
        {
            // Older systems without DWM support keep the default title bar.
        }
        catch (EntryPointNotFoundException)
        {
            // Same as above.
        }
    }

    public static Brush? Brush(string key) =>
        Application.Current?.TryFindResource(key) as Brush;

    [DllImport("dwmapi.dll", SetLastError = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}

internal static class ThemeModeText
{
    public static string ToSetting(ThemeMode mode) => mode switch
    {
        ThemeMode.Light => "light",
        ThemeMode.Dark => "dark",
        _ => "auto",
    };

    public static ThemeMode Parse(string? value) => value?.ToLowerInvariant() switch
    {
        "light" => ThemeMode.Light,
        "dark" => ThemeMode.Dark,
        _ => ThemeMode.Auto,
    };
}
