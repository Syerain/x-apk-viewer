using System.Windows;
using System.Windows.Threading;
using XApkViewer.Localization;
using XApkViewer.Settings;
using XApkViewer.Theming;

namespace XApkViewer;

public partial class App : Application
{
    public App()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
    }

    public string? InitialFilePath { get; set; }

    public AppSettings Settings { get; private set; } = new();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        Settings = AppSettings.Load();
        S.Apply(Settings.Language);
        ThemeManager.Initialize(Settings.ThemeMode);

        var window = new MainWindow(InitialFilePath, Settings);
        MainWindow = window;
        window.Show();
    }

    /// <summary>
    /// Recreates the main window. A language change needs this because translated
    /// text is resolved while the XAML is loaded.
    /// </summary>
    public void RestartWindow(string? filePath)
    {
        Window? previous = MainWindow;
        var window = new MainWindow(filePath, Settings);

        if (previous is not null && previous.WindowState == WindowState.Normal)
        {
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Left = previous.Left;
            window.Top = previous.Top;
            window.Width = previous.Width;
            window.Height = previous.Height;
        }
        else if (previous is not null)
        {
            window.WindowState = previous.WindowState;
        }

        MainWindow = window;
        window.Show();
        previous?.Close();
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        ShowFailure(e.Exception);
    }

    private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception exception)
        {
            ShowFailure(exception);
        }
    }

    private static void ShowFailure(Exception exception)
    {
        string logPath = WriteLog(exception);
        MessageBox.Show(
            S.F("S.Dialog.Unexpected", exception.Message, logPath),
            AppInfo.Name,
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }

    private static string WriteLog(Exception exception)
    {
        string directory = AppSettings.Directory;
        string path = Path.Combine(directory, "error.log");

        try
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(
                path,
                $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}{Environment.NewLine}{exception}{Environment.NewLine}{Environment.NewLine}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return "(the log file could not be written)";
        }

        return path;
    }
}
