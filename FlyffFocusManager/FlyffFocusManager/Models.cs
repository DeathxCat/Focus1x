using System.Text.Json.Serialization;

namespace FlyffFocusManager;

public sealed class AppConfig
{
    public string Browser { get; set; } = "Chrome";
    public string CustomBrowserPath { get; set; } = "";
    public bool EnableHoverFocus { get; set; } = false;
    public int HoverDelayMs { get; set; } = 250;
    public List<SessionDefinition> Sessions { get; set; } = new();
}

public sealed class SessionDefinition
{
    public string Name { get; set; } = "New Session";
    public string ProfileName { get; set; } = "NewSession";
    public string Url { get; set; } = "https://universe.flyff.com/play";

    [JsonIgnore]
    public IntPtr BoundWindowHandle { get; set; } = IntPtr.Zero;

    [JsonIgnore]
    public string BoundWindowTitle { get; set; } = "Not bound";

    [JsonIgnore]
    public bool IsBound => BoundWindowHandle != IntPtr.Zero;
}
