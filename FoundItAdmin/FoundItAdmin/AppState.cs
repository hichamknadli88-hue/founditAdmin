using FoundItAdmin.Api;
using FoundItAdmin.Models;

namespace FoundItAdmin;

/// <summary>Shared runtime state: API client, logged-in user, settings.</summary>
public static class AppState
{
    public static FoundItApiClient Api { get; } = new();
    public static UserDto? CurrentUser { get; set; }
    public static string ApiBaseUrl { get; set; } = "http://localhost:8000/api";

    // Persisted settings file path
    private static readonly string SettingsFile =
        System.IO.Path.Combine(
            System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData),
            "FoundItAdmin", "settings.txt");

    public static void SaveSettings()
    {
        try
        {
            var dir = System.IO.Path.GetDirectoryName(SettingsFile)!;
            System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllText(SettingsFile, ApiBaseUrl);
        }
        catch { /* ignore */ }
    }

    public static void LoadSettings()
    {
        try
        {
            if (System.IO.File.Exists(SettingsFile))
            {
                var url = System.IO.File.ReadAllText(SettingsFile).Trim();
                if (!string.IsNullOrEmpty(url))
                    ApiBaseUrl = url;
            }
        }
        catch { /* ignore */ }
        Api.SetBaseUrl(ApiBaseUrl);
    }
}
