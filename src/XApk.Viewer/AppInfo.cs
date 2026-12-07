using System.Globalization;
using System.Reflection;

namespace XApkViewer;

/// <summary>
/// Build identity. The version scheme follows prompt_when-dev.md: versionCode is
/// the positive integer magicnum and versionName is dev&lt;magicnum&gt;; a
/// temporary test build uses magicnum 0 and the version name dev.
/// </summary>
internal static class AppInfo
{
    public const string Name = "x-apk-viewer";

    public const string ExecutableName = "xapk";

    public const string Tagline = "APK information viewer";

    private static readonly Assembly Assembly = typeof(AppInfo).Assembly;

    /// <summary>Version name, for example dev1, or dev for a temporary test build.</summary>
    public static readonly string VersionName = ReadVersionName();

    /// <summary>Version code, equal to the magicnum of the build.</summary>
    public static readonly int VersionCode = ReadVersionCode();

    public static readonly string Version = VersionName;

    public static string VersionText => $"{VersionName} ({VersionCode})";

    private static string ReadVersionName()
    {
        string? informational = Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;

        if (!string.IsNullOrWhiteSpace(informational))
        {
            int metadataSeparator = informational.IndexOf('+', StringComparison.Ordinal);
            return metadataSeparator > 0 ? informational[..metadataSeparator] : informational;
        }

        return "dev0";
    }

    private static int ReadVersionCode()
    {
        Version? assemblyVersion = Assembly.GetName().Version;
        if (assemblyVersion is not null)
        {
            return assemblyVersion.Major;
        }

        string? fileVersion = Assembly
            .GetCustomAttribute<AssemblyFileVersionAttribute>()?
            .Version;

        if (!string.IsNullOrWhiteSpace(fileVersion))
        {
            string major = fileVersion.Split('.')[0];
            if (int.TryParse(major, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
            {
                return value;
            }
        }

        return 0;
    }
}
