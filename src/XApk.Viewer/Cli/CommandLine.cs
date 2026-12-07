namespace XApkViewer.Cli;

public sealed class CommandLineOptions
{
    public string? FilePath { get; private set; }

    public bool Json { get; private set; }

    public bool Text { get; private set; }

    public bool Help { get; private set; }

    public bool Version { get; private set; }

    public bool Register { get; private set; }

    public bool Unregister { get; private set; }

    public bool IncludeFiles { get; private set; }

    public bool Silent { get; private set; }

    public bool GuiInstance { get; private set; }

    public string? OutputPath { get; private set; }

    public string? Error { get; private set; }

    public bool ConsoleMode => Json || Text || Help || Version || Register || Unregister
                               || OutputPath is not null || Error is not null;

    public static CommandLineOptions Parse(string[] args)
    {
        var options = new CommandLineOptions();
        var files = new List<string>();

        for (int i = 0; i < args.Length; i++)
        {
            string argument = args[i];
            string lowered = argument.ToLowerInvariant();

            switch (lowered)
            {
                case "--json":
                case "-j":
                    options.Json = true;
                    break;
                case "--text":
                case "-t":
                    options.Text = true;
                    break;
                case "--files":
                    options.IncludeFiles = true;
                    options.Json = true;
                    break;
                case "--help":
                case "-h":
                case "-?":
                case "/?":
                    options.Help = true;
                    break;
                case "--version":
                case "-v":
                    options.Version = true;
                    break;
                case "--register":
                    options.Register = true;
                    break;
                case "--unregister":
                    options.Unregister = true;
                    break;
                case "--silent":
                case "-s":
                    options.Silent = true;
                    break;
                case "--gui":
                    break;
                case "--gui-instance":
                    options.GuiInstance = true;
                    break;
                case "--output":
                case "-o":
                    if (i + 1 >= args.Length)
                    {
                        options.Error = "option --output requires a file path";
                        break;
                    }

                    options.OutputPath = args[++i];
                    break;
                default:
                    if (argument.StartsWith("--", StringComparison.Ordinal))
                    {
                        options.Error ??= $"unknown option '{argument}'";
                    }
                    else if (argument.Length > 1 && argument[0] == '-' && !File.Exists(argument))
                    {
                        options.Error ??= $"unknown option '{argument}'";
                    }
                    else
                    {
                        files.Add(argument);
                    }

                    break;
            }
        }

        if (files.Count > 1)
        {
            options.Error ??= "only one APK file can be analyzed per invocation";
        }

        options.FilePath = files.Count > 0 ? files[0] : null;

        if (options.Json && options.Text)
        {
            options.Error ??= "options --json and --text cannot be combined";
        }

        if ((options.Register || options.Unregister) && options.OutputPath is not null)
        {
            options.Error ??= "options --register and --output cannot be combined";
        }

        if (options.Register && options.Unregister)
        {
            options.Error ??= "options --register and --unregister cannot be combined";
        }

        return options;
    }

    public static string Usage(string executable)
    {
        return $"""
            {AppInfo.Name} {AppInfo.VersionText}
            {AppInfo.Tagline}

            Usage:
              {executable} [<apk-file>]                     Open the graphical viewer
              {executable} <apk-file> --text                Print the full report to standard output
              {executable} <apk-file> --json [--files]      Print a JSON report; --files adds the ZIP entry list
              {executable} <apk-file> --output <path>       Write the report to a .json or .txt file
              {executable} --register [--silent]            Add the viewer to the Open with menu for .apk files
              {executable} --unregister                     Remove the Open with registration
              {executable} --help | --version

            The registration is written under HKEY_CURRENT_USER and requires no administrator rights.
            Drag and drop an APK onto the window, pass a path on the command line, or use
            Explorer's Open with command; all three routes open the same viewer.

            Exit codes:
              0  success
              1  the file could not be analyzed
              2  invalid command line

            """;
    }
}
