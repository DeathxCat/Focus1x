using System.Diagnostics;

namespace FlyffFocusManager;

public static class BrowserLauncher
{
    public static string ResolveBrowserPath(string browser, string customPath)
    {
        if (!string.IsNullOrWhiteSpace(customPath) && File.Exists(customPath))
        {
            return customPath;
        }

        var candidates = new List<string>();
        var pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var pfx86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        if (browser.Equals("Edge", StringComparison.OrdinalIgnoreCase))
        {
            candidates.Add(Path.Combine(pfx86, "Microsoft", "Edge", "Application", "msedge.exe"));
            candidates.Add(Path.Combine(pf, "Microsoft", "Edge", "Application", "msedge.exe"));
            candidates.Add(Path.Combine(local, "Microsoft", "Edge", "Application", "msedge.exe"));
            candidates.Add("msedge.exe");
        }
        else
        {
            candidates.Add(Path.Combine(pf, "Google", "Chrome", "Application", "chrome.exe"));
            candidates.Add(Path.Combine(pfx86, "Google", "Chrome", "Application", "chrome.exe"));
            candidates.Add(Path.Combine(local, "Google", "Chrome", "Application", "chrome.exe"));
            candidates.Add("chrome.exe");
        }

        return candidates.FirstOrDefault(File.Exists) ?? candidates.Last();
    }

    public static void LaunchSession(SessionDefinition session, AppConfig config)
    {
        var browserPath = ResolveBrowserPath(config.Browser, config.CustomBrowserPath);
        var profilePath = Path.Combine(ConfigStore.ProfilesDirectory, session.ProfileName);
        Directory.CreateDirectory(profilePath);

        var psi = new ProcessStartInfo
        {
            FileName = browserPath,
            UseShellExecute = false
        };

        psi.ArgumentList.Add($"--user-data-dir={profilePath}");
        psi.ArgumentList.Add("--profile-directory=Default");
        psi.ArgumentList.Add("--new-window");
        psi.ArgumentList.Add(session.Url);

        Process.Start(psi);
    }
}
