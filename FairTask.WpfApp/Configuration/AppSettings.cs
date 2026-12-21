using System.IO;
using System.Text.Json;

namespace FairTask.WpfApp.Configuration;

public sealed class AppSettings
{
    public GeminiSettings Gemini { get; set; } = new();

    public sealed class GeminiSettings
    {
        public string ApiKey { get; set; } = string.Empty;
        public string Model { get; set; } = "gemini-3.5-flash-lite";
    }

    public static AppSettings Load()
    {
        var directory = AppContext.BaseDirectory;
        var settingsPath = Path.Combine(directory, "appsettings.json");
        var examplePath = Path.Combine(directory, "appsettings.example.json");

        if (!File.Exists(settingsPath) && File.Exists(examplePath))
        {
            File.Copy(examplePath, settingsPath);
        }

        if (!File.Exists(settingsPath))
        {
            return new AppSettings();
        }

        using var stream = File.OpenRead(settingsPath);
        return JsonSerializer.Deserialize<AppSettings>(stream) ?? new AppSettings();
    }

    public bool HasApiKey =>
        !string.IsNullOrWhiteSpace(Gemini.ApiKey) &&
        !Gemini.ApiKey.Contains("PASTE", StringComparison.OrdinalIgnoreCase);
}