using System.Reflection;
using System.Runtime.InteropServices;

namespace UDP2ool.Services;

public static class AppInfo
{
    public const string ProductName = "UDP 2ool";
    public const string Author = "Nikos Georgousis";
    public const string Organization = "Hand Water Pump";
    public const string RepoUrl = "https://github.com/limbo666/UDP2ool";

    private static Icon? _cachedIcon;
    private static bool _iconLoaded;
    private static Image? _cachedLogo;
    private static bool _logoLoaded;

    public static string Version
    {
        get
        {
            var info = typeof(AppInfo).Assembly
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            if (!string.IsNullOrWhiteSpace(info))
            {
                var plusIdx = info.IndexOf('+');
                return plusIdx > 0 ? info[..plusIdx] : info;
            }
            return typeof(AppInfo).Assembly.GetName().Version?.ToString(4) ?? "2.0.0.1";
        }
    }

    public static string DisplayVersion => $"v{Version}";

    public static string Tagline =>
        "A lightweight, friendly Windows tool for talking to network devices and software over UDP.";

    public static string Description =>
        "UDP 2ool helps you send, watch, and automate custom UDP messages — whether you are testing a controller on your desk, triggering relays on your local network, or diagnosing stubborn hardware. Keep everything organized in device profiles stored cleanly beside the app, with no installation required.";

    public static string RuntimeSummary =>
        $"Windows Desktop  ·  .NET {Environment.Version.Major}.{Environment.Version.Minor} ({RuntimeInformation.ProcessArchitecture})";

    public static string ConfigDirectory => AppContext.BaseDirectory;

    public static Icon? AppIcon
    {
        get
        {
            if (!_iconLoaded)
            {
                _iconLoaded = true;
                try
                {
                    using var stream = typeof(AppInfo).Assembly.GetManifestResourceStream("UDP2ool.Assets.udp2ool.ico");
                    if (stream is not null)
                        _cachedIcon = new Icon(stream);
                }
                catch { /* fallback to default window icon */ }
            }
            return _cachedIcon;
        }
    }

    public static Image? LogoImage
    {
        get
        {
            if (!_logoLoaded)
            {
                _logoLoaded = true;
                try
                {
                    using var stream = typeof(AppInfo).Assembly.GetManifestResourceStream("UDP2ool.Assets.logo.png");
                    if (stream is not null)
                    {
                        using var temp = Image.FromStream(stream);
                        _cachedLogo = new Bitmap(temp);
                    }
                }
                catch { /* fallback cleanly */ }
            }
            return _cachedLogo;
        }
    }

    public static void ApplyIcon(Form form)
    {
        var icon = AppIcon;
        if (icon is not null)
            form.Icon = icon;
    }
}
