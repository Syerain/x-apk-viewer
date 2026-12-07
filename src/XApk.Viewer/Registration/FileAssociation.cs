using Microsoft.Win32;

namespace XApkViewer.Registration;

/// <summary>
/// Registers the viewer in the per-user Open with menu and as an application for
/// .apk files. Everything is written under HKEY_CURRENT_USER, so no elevation is
/// required and the machine-wide file association remains untouched.
/// </summary>
internal static class FileAssociation
{
    private const string ProgId = "xapk.apk";
    private const string ExtensionsKey = @"Software\Classes\.apk";
    private const string OpenWithKey = @"Software\Classes\.apk\OpenWithProgids";
    private const string ProgIdKey = @"Software\Classes\xapk.apk";
    private const string ApplicationsKey = @"Software\Classes\Applications";

    public static (bool Ok, string Message) Register()
    {
        string? executable = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(executable) || !File.Exists(executable))
        {
            return (false, "the executable path could not be determined");
        }

        string exeName = Path.GetFileName(executable);
        string command = $"\"{executable}\" \"%1\"";

        try
        {
            using (RegistryKey progId = Registry.CurrentUser.CreateSubKey(ProgIdKey))
            {
                progId.SetValue(null, "APK package");
                progId.SetValue("FriendlyTypeName", "APK package");
                progId.SetValue("AlwaysShowExt", string.Empty);
            }

            using (RegistryKey icon = Registry.CurrentUser.CreateSubKey(ProgIdKey + @"\DefaultIcon"))
            {
                icon.SetValue(null, $"\"{executable}\",0");
            }

            using (RegistryKey commandKey = Registry.CurrentUser.CreateSubKey(ProgIdKey + @"\shell\open\command"))
            {
                commandKey.SetValue(null, command);
            }

            using (RegistryKey application = Registry.CurrentUser.CreateSubKey($@"{ApplicationsKey}\{exeName}"))
            {
                application.SetValue(null, AppInfo.Name);
                application.SetValue("FriendlyAppName", AppInfo.Name);
            }

            using (RegistryKey applicationIcon = Registry.CurrentUser.CreateSubKey($@"{ApplicationsKey}\{exeName}\DefaultIcon"))
            {
                applicationIcon.SetValue(null, $"\"{executable}\",0");
            }

            using (RegistryKey applicationCommand = Registry.CurrentUser.CreateSubKey($@"{ApplicationsKey}\{exeName}\shell\open\command"))
            {
                applicationCommand.SetValue(null, command);
            }

            using (RegistryKey supported = Registry.CurrentUser.CreateSubKey($@"{ApplicationsKey}\{exeName}\SupportedTypes"))
            {
                supported.SetValue(".apk", string.Empty);
            }

            using (RegistryKey extension = Registry.CurrentUser.CreateSubKey(ExtensionsKey))
            {
                extension.SetValue("Content Type", "application/vnd.android.package-archive");
            }

            using (RegistryKey openWith = Registry.CurrentUser.CreateSubKey(OpenWithKey))
            {
                try
                {
                    openWith.SetValue(ProgId, Array.Empty<byte>(), RegistryValueKind.None);
                }
                catch (ArgumentException)
                {
                    openWith.SetValue(ProgId, string.Empty, RegistryValueKind.String);
                }
            }

            ShellNotification.NotifyAssociationsChanged();
            return (true, $"registered {AppInfo.Name} for .apk files (current user):\n  {executable}\nThe viewer now appears in Explorer's Open with menu. Use --unregister to remove it.");
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            return (false, "registry access was denied: " + ex.Message);
        }
    }

    public static (bool Ok, string Message) Unregister()
    {
        try
        {
            Registry.CurrentUser.DeleteSubKeyTree(ProgIdKey, throwOnMissingSubKey: false);
            Registry.CurrentUser.DeleteSubKeyTree($@"{ApplicationsKey}\xapk.exe", throwOnMissingSubKey: false);
            Registry.CurrentUser.DeleteSubKeyTree($@"{ApplicationsKey}\{Path.GetFileName(Environment.ProcessPath ?? "xapk.exe")}", throwOnMissingSubKey: false);

            using (RegistryKey? openWith = Registry.CurrentUser.OpenSubKey(OpenWithKey, writable: true))
            {
                openWith?.DeleteValue(ProgId, throwOnMissingValue: false);
            }

            ShellNotification.NotifyAssociationsChanged();
            return (true, $"removed the {AppInfo.Name} Open with registration for the current user.");
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            return (false, "registry access was denied: " + ex.Message);
        }
    }
}

internal static class ShellNotification
{
    private const int ShcneAssocChanged = 0x08000000;

    [System.Runtime.InteropServices.DllImport("shell32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern void SHChangeNotify(int eventId, uint flags, IntPtr item1, IntPtr item2);

    public static void NotifyAssociationsChanged() => SHChangeNotify(ShcneAssocChanged, 0, IntPtr.Zero, IntPtr.Zero);
}
