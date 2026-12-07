using System.Windows;
using System.Windows.Threading;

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

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var window = new MainWindow(InitialFilePath);
        MainWindow = window;
        window.Show();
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
            $"x-apk-viewer encountered an unexpected error.\n\n{exception.Message}\n\nDetails were written to:\n{logPath}",
            AppInfo.Name,
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }

    private static string WriteLog(Exception exception)
    {
        string directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "x-apk-viewer");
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
