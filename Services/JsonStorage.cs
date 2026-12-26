using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using UDP2ool.Models;

namespace UDP2ool.Services;

public sealed class JsonStorage
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
    };

    public string BaseDirectory { get; }
    public string SettingsPath { get; }
    public string ProfilesDirectory { get; }

    public JsonStorage(string? baseDirectory = null)
    {
        BaseDirectory = string.IsNullOrWhiteSpace(baseDirectory)
            ? AppContext.BaseDirectory
            : Path.GetFullPath(baseDirectory);

        SettingsPath = Path.Combine(BaseDirectory, "settings.json");
        ProfilesDirectory = Path.Combine(BaseDirectory, "profiles");
        Directory.CreateDirectory(ProfilesDirectory);
    }

    public AppSettings LoadSettings()
    {
        if (!File.Exists(SettingsPath))
        {
            var fresh = new AppSettings();
            SaveSettings(fresh);
            return fresh;
        }

        try
        {
            var json = File.ReadAllText(SettingsPath, Encoding.UTF8);
            var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
            return SanitizeSettings(loaded ?? new AppSettings());
        }
        catch
        {
            BackupCorruptFile(SettingsPath);
            var fresh = new AppSettings();
            SaveSettings(fresh);
            return fresh;
        }
    }

    public void SaveSettings(AppSettings settings)
    {
        var clean = SanitizeSettings(settings);
        var json = JsonSerializer.Serialize(clean, JsonOptions);
        WriteAtomic(SettingsPath, json);
    }

    public List<DeviceProfile> LoadAllProfiles()
    {
        Directory.CreateDirectory(ProfilesDirectory);
        var profiles = new List<DeviceProfile>();

        foreach (var file in Directory.EnumerateFiles(ProfilesDirectory, "*.json").OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                var json = File.ReadAllText(file, Encoding.UTF8);
                var profile = JsonSerializer.Deserialize<DeviceProfile>(json, JsonOptions);
                if (profile is not null)
                {
                    var expectedId = SanitizeFileId(Path.GetFileNameWithoutExtension(file));
                    if (string.IsNullOrWhiteSpace(profile.Id))
                        profile.Id = expectedId;

                    profiles.Add(SanitizeProfile(profile));
                }
            }
            catch
            {
                BackupCorruptFile(file);
            }
        }

        if (profiles.Count == 0)
        {
            var def = DeviceProfile.CreateDefault();
            SaveProfile(def);
            profiles.Add(def);
        }

        return profiles.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public void SaveProfile(DeviceProfile profile)
    {
        Directory.CreateDirectory(ProfilesDirectory);
        var clean = SanitizeProfile(profile);
        var path = ResolveSafeProfilePath(clean.Id);
        var json = JsonSerializer.Serialize(clean, JsonOptions);
        WriteAtomic(path, json);
    }

    public void DeleteProfile(string profileId)
    {
        var path = ResolveSafeProfilePath(profileId);
        if (File.Exists(path))
            File.Delete(path);
    }

    public string ExportProfileJson(DeviceProfile profile)
        => JsonSerializer.Serialize(SanitizeProfile(profile), JsonOptions);

    public string GetSanitizedSettingsJson(AppSettings settings)
        => JsonSerializer.Serialize(SanitizeSettings(settings), JsonOptions);

    public DeviceProfile ImportProfile(string filePath)
    {
        var json = File.ReadAllText(filePath, Encoding.UTF8);
        var imported = JsonSerializer.Deserialize<DeviceProfile>(json, JsonOptions)
            ?? throw new InvalidDataException("File does not contain a valid UDP 2ool profile.");

        imported.Id = SanitizeFileId(imported.Name);
        if (File.Exists(ResolveSafeProfilePath(imported.Id)))
            imported.Id = SanitizeFileId($"{imported.Name}-{Guid.NewGuid().ToString("N")[..4]}");

        var clean = SanitizeProfile(imported);
        SaveProfile(clean);
        return clean;
    }

    public string ResolveSafeProfilePath(string id)
    {
        var safeId = SanitizeFileId(id);
        var combined = Path.GetFullPath(Path.Combine(ProfilesDirectory, $"{safeId}.json"));
        var root = Path.GetFullPath(ProfilesDirectory) + Path.DirectorySeparatorChar;
        if (!combined.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Refused unsafe profile path.");
        return combined;
    }

    public static string SanitizeFileId(string? raw)
    {
        var value = (raw ?? string.Empty).Trim().ToLowerInvariant();
        value = Regex.Replace(value, @"[^a-z0-9\-_]+", "-").Trim('-', '_');
        if (value.Length == 0)
            value = "profile";
        if (value.Length > 48)
            value = value[..48].TrimEnd('-', '_');
        if (ReservedNames.Contains(value))
            value = $"p-{value}";
        return value;
    }

    public static AppSettings SanitizeSettings(AppSettings s)
    {
        s.SchemaVersion = 1;
        s.LastProfileId = SanitizeFileId(s.LastProfileId);
        s.PopupAutoCloseSeconds = Math.Clamp(s.PopupAutoCloseSeconds, 1, 60);
        s.LastRxHoldSeconds = Math.Clamp(s.LastRxHoldSeconds, 1, 60);
        s.MaxLogEntries = Math.Clamp(s.MaxLogEntries, 50, 5000);
        s.DefaultSoundPath = SanitizeOptionalPath(s.DefaultSoundPath);
        if (!Enum.IsDefined(s.ThemePreset)) s.ThemePreset = ThemePreset.CombinedSignature;
        if (!Enum.IsDefined(s.ThemeMode)) s.ThemeMode = ThemeMode.Light;
        if (!Enum.IsDefined(s.RxViewMode)) s.RxViewMode = RxViewMode.TextAndHex;
        s.MainWindow ??= new WindowPlacement();
        s.RxWindow ??= new WindowPlacement();
        s.ButtonsWindow ??= new WindowPlacement();
        return s;
    }

    public static DeviceProfile SanitizeProfile(DeviceProfile p)
    {
        p.SchemaVersion = 1;
        p.Name = SanitizeLabel(p.Name, "Device Profile", 60);
        p.Id = SanitizeFileId(string.IsNullOrWhiteSpace(p.Id) ? p.Name : p.Id);
        p.TxPort = Math.Clamp(p.TxPort, 1, 65535);
        p.RxPort = Math.Clamp(p.RxPort, 1, 65535);
        if (p.LinkPorts) p.RxPort = p.TxPort;

        if (!Enum.IsDefined(p.TargetMode)) p.TargetMode = TargetMode.SpecificIp;
        if (!Enum.IsDefined(p.TxFormat)) p.TxFormat = PayloadFormat.TextEscaped;

        p.TargetIp = SanitizeIp(p.TargetIp, p.TargetMode == TargetMode.GlobalBroadcast ? "255.255.255.255" : "127.0.0.1");
        p.HeadText = Truncate(p.HeadText, 256);
        p.TailText = Truncate(p.TailText, 256);
        p.LastSendText = Truncate(p.LastSendText, 4096);
        p.SendHistory = (p.SendHistory ?? [])
            .Where(x => !string.IsNullOrEmpty(x))
            .Select(x => Truncate(x, 4096))
            .Distinct(StringComparer.Ordinal)
            .Take(30)
            .ToList();

        p.Buttons = (p.Buttons ?? [])
            .Take(64)
            .Select(b => new MacroButton
            {
                Id = SanitizeFileId(string.IsNullOrWhiteSpace(b.Id) ? Guid.NewGuid().ToString("N")[..8] : b.Id),
                Label = SanitizeLabel(b.Label, "Button", 40),
                Payload = Truncate(b.Payload, 4096),
                Format = Enum.IsDefined(b.Format) ? b.Format : PayloadFormat.TextEscaped,
                UseHeadTail = b.UseHeadTail,
                UseGlobalTarget = b.UseGlobalTarget,
                TargetIp = SanitizeIp(b.TargetIp, "127.0.0.1"),
                TargetPort = Math.Clamp(b.TargetPort, 1, 65535),
                ColorKey = SanitizeColorKey(b.ColorKey, "accent")
            })
            .ToList();

        p.Rules = (p.Rules ?? [])
            .Take(64)
            .Select(r => new MatchRule
            {
                Id = SanitizeFileId(string.IsNullOrWhiteSpace(r.Id) ? Guid.NewGuid().ToString("N")[..8] : r.Id),
                Name = SanitizeLabel(r.Name, "Rule", 40),
                Enabled = r.Enabled,
                Pattern = Truncate(r.Pattern, 512),
                MatchMode = Enum.IsDefined(r.MatchMode) ? r.MatchMode : RuleMatchMode.Contains,
                CaseSensitive = r.CaseSensitive,
                PlaySound = r.PlaySound,
                CustomWavPath = SanitizeOptionalPath(r.CustomWavPath),
                ShowPopup = r.ShowPopup,
                AutoReply = r.AutoReply,
                AutoReplyPayload = Truncate(r.AutoReplyPayload, 4096),
                AutoReplyFormat = Enum.IsDefined(r.AutoReplyFormat) ? r.AutoReplyFormat : PayloadFormat.TextEscaped,
                HighlightKey = SanitizeColorKey(r.HighlightKey, "warn", allowNone: true)
            })
            .ToList();

        return p;
    }

    private static string SanitizeLabel(string? s, string fallback, int maxLen)
    {
        var clean = Regex.Replace(s ?? string.Empty, @"[\x00-\x1F\x7F]+", " ").Trim();
        if (clean.Length == 0) return fallback;
        return clean.Length > maxLen ? clean[..maxLen] : clean;
    }

    private static string Truncate(string? s, int maxLen)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;
        return s.Length > maxLen ? s[..maxLen] : s;
    }

    private static string SanitizeIp(string? ip, string fallback)
    {
        var trimmed = (ip ?? string.Empty).Trim();
        if (IPAddress.TryParse(trimmed, out var parsed) && parsed.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
            return parsed.ToString();
        return fallback;
    }

    private static string SanitizeOptionalPath(string? path)
    {
        var trimmed = (path ?? string.Empty).Trim();
        if (trimmed.Length == 0 || trimmed.Length > 260) return string.Empty;
        if (AlertService.IsBuiltInKey(trimmed))
            return AlertService.BuiltInSounds.Any(s => s.Key.Equals(trimmed, StringComparison.OrdinalIgnoreCase))
                ? trimmed.ToLowerInvariant()
                : string.Empty;
        if (trimmed.IndexOfAny(Path.GetInvalidPathChars()) >= 0) return string.Empty;
        return trimmed;
    }

    private static string SanitizeColorKey(string? key, string fallback, bool allowNone = false)
    {
        var v = (key ?? string.Empty).Trim().ToLowerInvariant();
        return v switch
        {
            "accent" or "ok" or "warn" or "err" or "neutral" => v,
            "none" when allowNone => "none",
            _ => fallback
        };
    }

    private static void WriteAtomic(string targetPath, string content)
    {
        var dir = Path.GetDirectoryName(targetPath)!;
        Directory.CreateDirectory(dir);
        var tempPath = Path.Combine(dir, $".{Path.GetFileName(targetPath)}.{Guid.NewGuid():N}.tmp");
        try
        {
            using (var fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var sw = new StreamWriter(fs, new UTF8Encoding(false)))
            {
                sw.Write(content);
                sw.Flush();
                fs.Flush(true);
            }
            File.Move(tempPath, targetPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                try { File.Delete(tempPath); } catch { /* best effort */ }
            }
        }
    }

    private static void BackupCorruptFile(string path)
    {
        try
        {
            var bak = $"{path}.corrupt.{DateTime.Now:yyyyMMddHHmmss}.bak";
            File.Copy(path, bak, overwrite: true);
        }
        catch { /* ignore backup error */ }
    }
}
