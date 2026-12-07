using System.Windows;
using XApkViewer.Cli;
using XApkViewer.Interop;

namespace XApkViewer;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        CommandLineOptions options = CommandLineOptions.Parse(args);

        if (options.ConsoleMode)
        {
            ConsoleHost.PrepareOutput();
            return ConsoleRunner.Run(options);
        }

        // The executable uses the console subsystem so that standard output,
        // redirection and pipelines behave correctly in command line use. A
        // graphical launch must therefore release the console before WPF starts.
        if (!options.GuiInstance && ConsoleHost.HasConsole)
        {
            if (!ConsoleHost.IsOwnConsole)
            {
                var childArguments = new List<string> { "--gui-instance" };
                if (!string.IsNullOrWhiteSpace(options.FilePath))
                {
                    childArguments.Add(options.FilePath!);
                }

                if (ConsoleHost.LaunchDetachedGui(childArguments))
                {
                    return 0;
                }
            }

            ConsoleHost.HideOwnConsole();
        }

        var app = new App { InitialFilePath = options.FilePath };

        // The generated entry point normally calls InitializeComponent, which loads
        // App.xaml. A custom entry point must do it explicitly so that the merged
        // theme resource dictionary is available to the first window.
        app.InitializeComponent();
        return app.Run();
    }
}
