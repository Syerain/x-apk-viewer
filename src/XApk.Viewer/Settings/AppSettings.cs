using System.Text.Json;
using XApkViewer.Theming;

namespace XApkViewer.Settings;

/// <summary>Per user preferences stored in %LOCALAPPDATA%\x-apk-viewer\settings.json.</summary>
public sealed class AppSettings
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
    };

    public string Language { get; set; } = "auto";

    public string Theme { get; set; } = "auto";

    public static string Directory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "x-apk-viewer");

    private static string FilePath => Path.Combine(Directory, "settings.json");

    [System.Text.Json.Serialization.JsonIgnore]
    public ThemeMode ThemeMode => ThemeModeText.Parse(Theme);

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                string json = File.ReadAllText(FilePath);
                AppSettings? settings = JsonSerializer.Deserialize<AppSettings>(json, SerializerOptions);
                if (settings is not null)
                {
                    return settings;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // A damaged settings file falls back to the defaults.
        }

        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            System.IO.Directory.CreateDirectory(Directory);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, SerializerOptions));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Preferences are best effort and must never break the application.
        }
    }
}
