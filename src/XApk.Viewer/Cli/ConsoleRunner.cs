using XApkViewer.Apk;
using XApkViewer.Interop;
using XApkViewer.Models;
using XApkViewer.Registration;

namespace XApkViewer.Cli;

internal static class ConsoleRunner
{
    public static int Run(CommandLineOptions options)
    {
        // Command line output is always English so scripts can rely on it.
        Localization.S.Apply("en");

        if (options.Error is not null)
        {
            Console.Error.WriteLine("error: " + options.Error);
            Console.Error.WriteLine();
            Console.Error.Write(CommandLineOptions.Usage(AppInfo.ExecutableName));
            return 2;
        }

        if (options.Help)
        {
            Console.Out.Write(CommandLineOptions.Usage(AppInfo.ExecutableName));
            ConsoleHost.WaitForKeyIfOwnConsole();
            return 0;
        }

        if (options.Version)
        {
            Console.Out.WriteLine($"{AppInfo.Name} {AppInfo.VersionText}");
            return 0;
        }

        if (options.Register || options.Unregister)
        {
            (bool ok, string message) = options.Register
                ? FileAssociation.Register()
                : FileAssociation.Unregister();

            if (ok)
            {
                Console.Out.WriteLine(message);
            }
            else
            {
                Console.Error.WriteLine("error: " + message);
            }

            ConsoleHost.WaitForKeyIfOwnConsole();
            return ok ? 0 : 1;
        }

        if (options.FilePath is null)
        {
            Console.Error.WriteLine("error: no APK file was specified");
            Console.Error.WriteLine();
            Console.Error.Write(CommandLineOptions.Usage(AppInfo.ExecutableName));
            return 2;
        }

        ApkReport report;
        try
        {
            report = ApkAnalyzer.Analyze(options.FilePath);
        }
        catch (Exception ex) when (ex is FileNotFoundException or InvalidDataException or IOException
                                       or UnauthorizedAccessException or NotSupportedException)
        {
            Console.Error.WriteLine($"error: {ex.Message}");
            return 1;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"error: analysis failed: {ex.Message}");
            return 1;
        }

        bool jsonOutput = options.Json
                          || (options.OutputPath is not null
                              && options.OutputPath.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                              && !options.Text);

        string content = jsonOutput
            ? ReportFormatter.ToJson(report, options.IncludeFiles)
            : ReportFormatter.ToText(report);

        if (options.OutputPath is not null)
        {
            try
            {
                string outputPath = Path.GetFullPath(options.OutputPath);
                string? directory = Path.GetDirectoryName(outputPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(outputPath, content, new System.Text.UTF8Encoding(false));
                if (!options.Silent)
                {
                    Console.Out.WriteLine($"report written to {outputPath} ({(jsonOutput ? "JSON" : "text")}, {report.FileName})");
                }

                return 0;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
            {
                Console.Error.WriteLine("error: could not write the report: " + ex.Message);
                return 1;
            }
        }

        if (!options.Silent)
        {
            Console.Out.Write(content);
            if (!content.EndsWith(Environment.NewLine, StringComparison.Ordinal))
            {
                Console.Out.WriteLine();
            }
        }

        ConsoleHost.WaitForKeyIfOwnConsole();
        return 0;
    }
}
