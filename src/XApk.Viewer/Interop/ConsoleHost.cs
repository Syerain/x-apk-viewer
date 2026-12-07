using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace XApkViewer.Interop;

/// <summary>
/// Console subsystem support. The executable is a console application so that
/// standard output and redirection work from shells; GUI launches hide or detach
/// the console so no window is left behind.
/// </summary>
internal static class ConsoleHost
{
    private const int SwHide = 0;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AttachConsole(int processId);

    [DllImport("kernel32.dll")]
    private static extern bool FreeConsole();

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetConsoleWindow();

    [DllImport("kernel32.dll")]
    private static extern uint GetConsoleProcessList(uint[] processList, uint processCount);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int cmdShow);

    public static IntPtr Window => GetConsoleWindow();

    public static bool HasConsole => Window != IntPtr.Zero;

    public static int ProcessCount
    {
        get
        {
            var list = new uint[8];
            return (int)GetConsoleProcessList(list, (uint)list.Length);
        }
    }

    /// <summary>True when this process created the console window (started from the shell).</summary>
    public static bool IsOwnConsole => ProcessCount <= 1;

    public static void HideOwnConsole()
    {
        IntPtr window = Window;
        if (window == IntPtr.Zero)
        {
            return;
        }

        ShowWindow(window, SwHide);
        FreeConsole();
    }

    public static void PrepareOutput()
    {
        try
        {
            if (!Console.IsOutputRedirected)
            {
                Console.OutputEncoding = Encoding.UTF8;
            }
        }
        catch (IOException)
        {
            // No console or invalid handle; default writer is still usable.
        }
        catch (PlatformNotSupportedException)
        {
            // Ignore on hosts without a console.
        }
    }

    public static bool LaunchDetachedGui(IEnumerable<string> arguments)
    {
        string? executable = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(executable))
        {
            return false;
        }

        var startInfo = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Environment.CurrentDirectory,
        };

        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        try
        {
            return Process.Start(startInfo) is not null;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            return false;
        }
    }

    public static void WaitForKeyIfOwnConsole()
    {
        if (!HasConsole || Console.IsOutputRedirected || Console.IsInputRedirected)
        {
            return;
        }

        Console.WriteLine();
        Console.WriteLine("Press any key to close this window.");
        try
        {
            Console.ReadKey(true);
        }
        catch (InvalidOperationException)
        {
            // No input device available.
        }
    }
}
