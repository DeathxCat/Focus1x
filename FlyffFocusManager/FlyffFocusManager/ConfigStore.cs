using System.Text.Json;

namespace FlyffFocusManager;

public static class ConfigStore
{
    public static string AppDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "FlyffFocusManager");

    public static string ProfilesDirectory => Path.Combine(AppDirectory, "Profiles");

    public static string ConfigPath => Path.Combine(AppDirectory, "config.json");

    public static AppConfig Load()
    {
        Directory.CreateDirectory(AppDirectory);
        Directory.CreateDirectory(ProfilesDirectory);

        if (!File.Exists(ConfigPath))
        {
            var config = CreateDefault();
            Save(config);
            return config;
        }

        try
        {
            var json = File.ReadAllText(ConfigPath);
            var config = JsonSerializer.Deserialize<AppConfig>(json, JsonOptions()) ?? CreateDefault();
            EnsureValid(config);
            return config;
        }
        catch
        {
            var backup = ConfigPath + ".broken-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
            try { File.Copy(ConfigPath, backup, overwrite: true); } catch { }
            var config = CreateDefault();
            Save(config);
            return config;
        }
    }

    public static void Save(AppConfig config)
    {
        Directory.CreateDirectory(AppDirectory);
        Directory.CreateDirectory(ProfilesDirectory);
        EnsureValid(config);
        var json = JsonSerializer.Serialize(config, JsonOptions());
        File.WriteAllText(ConfigPath, json);
    }

    private static AppConfig CreateDefault()
    {
        return new AppConfig
        {
            Browser = "Chrome",
            HoverDelayMs = 250,
            EnableHoverFocus = false,
            Sessions = new List<SessionDefinition>
            {
                new() { Name = "RM", ProfileName = "RM", Url = "https://universe.flyff.com/play" },
                new() { Name = "Elementor", ProfileName = "Elementor", Url = "https://universe.flyff.com/play" },
                new() { Name = "Shop", ProfileName = "Shop", Url = "https://universe.flyff.com/play" }
            }
        };
    }

    private static void EnsureValid(AppConfig config)
    {
        config.Browser = string.IsNullOrWhiteSpace(config.Browser) ? "Chrome" : config.Browser.Trim();
        config.CustomBrowserPath ??= "";
        config.HoverDelayMs = Math.Clamp(config.HoverDelayMs, 100, 2000);
        config.Sessions ??= new List<SessionDefinition>();

        if (config.Sessions.Count == 0)
        {
            config.Sessions.Add(new SessionDefinition { Name = "RM", ProfileName = "RM" });
            config.Sessions.Add(new SessionDefinition { Name = "Elementor", ProfileName = "Elementor" });
        }

        foreach (var session in config.Sessions)
        {
            session.Name = string.IsNullOrWhiteSpace(session.Name) ? "Session" : session.Name.Trim();
            session.ProfileName = SanitizeProfileName(string.IsNullOrWhiteSpace(session.ProfileName) ? session.Name : session.ProfileName);
            session.Url = string.IsNullOrWhiteSpace(session.Url) ? "https://universe.flyff.com/play" : session.Url.Trim();
        }
    }

    public static string SanitizeProfileName(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(value.Trim().Select(c => invalid.Contains(c) ? '_' : c).ToArray());
        cleaned = cleaned.Replace(' ', '_');
        return string.IsNullOrWhiteSpace(cleaned) ? "Session" : cleaned;
    }

    private static JsonSerializerOptions JsonOptions() => new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };
}
