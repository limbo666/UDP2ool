using System.Collections.Concurrent;
using System.Media;
using UDP2ool.Forms;

namespace UDP2ool.Services;

public sealed record SoundOption(string Key, string DisplayName, string? ResourceName);

public sealed class AlertService
{
    public const string BuiltInPrefix = "builtin:";
    public const string CustomKey = "custom";

    public static readonly IReadOnlyList<SoundOption> BuiltInSounds =
    [
        new("", "System Default Beep", null),
        new("builtin:chime", "Chime (Pixabay)", "UDP2ool.Assets.Sounds.chime.wav"),
        new("builtin:soft-pop", "Soft Pop (Pixabay)", "UDP2ool.Assets.Sounds.soft-pop.wav"),
        new("builtin:ping", "Ping (Pixabay)", "UDP2ool.Assets.Sounds.ping.wav"),
        new("builtin:two-tone", "Two-Tone Alert (Pixabay)", "UDP2ool.Assets.Sounds.two-tone.wav"),
    ];

    private static readonly ConcurrentDictionary<string, byte[]> ResourceCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<ToastForm> _activeToasts = [];

    public static bool IsBuiltInKey(string? value)
        => !string.IsNullOrWhiteSpace(value) && value.StartsWith(BuiltInPrefix, StringComparison.OrdinalIgnoreCase);

    public static byte[]? LoadBuiltInWav(string soundKey)
    {
        var opt = BuiltInSounds.FirstOrDefault(s => s.Key.Equals(soundKey, StringComparison.OrdinalIgnoreCase));
        if (opt?.ResourceName is null) return null;

        return ResourceCache.GetOrAdd(opt.ResourceName, resName =>
        {
            using var stream = typeof(AlertService).Assembly.GetManifestResourceStream(resName);
            if (stream is null) return [];
            using var ms = new MemoryStream();
            stream.CopyTo(ms);
            return ms.ToArray();
        });
    }

    public void PlaySound(string? soundSpec)
    {
        Task.Run(() =>
        {
            try
            {
                var spec = (soundSpec ?? string.Empty).Trim();

                if (IsBuiltInKey(spec))
                {
                    var wav = LoadBuiltInWav(spec);
                    if (wav is { Length: > 0 })
                    {
                        using var ms = new MemoryStream(wav, writable: false);
                        using var player = new SoundPlayer(ms);
                        player.PlaySync();
                        return;
                    }
                }
                else if (spec.Length > 0 && File.Exists(spec))
                {
                    using var player = new SoundPlayer(spec);
                    player.PlaySync();
                    return;
                }

                SystemSounds.Exclamation.Play();
            }
            catch
            {
                try { SystemSounds.Beep.Play(); } catch { /* ignore */ }
            }
        });
    }

    public void ShowToast(Control owner, string title, string message, string highlightKey, int autoCloseSeconds)
    {
        if (owner.IsDisposed) return;

        void Display()
        {
            if (owner.IsDisposed) return;

            var workArea = Screen.FromControl(owner).WorkingArea;
            var toast = new ToastForm(title, message, highlightKey, Math.Clamp(autoCloseSeconds, 1, 60));

            toast.FormClosed += (_, _) =>
            {
                _activeToasts.Remove(toast);
                RepositionToasts(workArea);
            };

            _activeToasts.Add(toast);
            RepositionToasts(workArea);
            toast.Show();
        }

        if (owner.InvokeRequired)
        {
            if (!owner.IsHandleCreated) return;
            try { owner.BeginInvoke((Action)Display); } catch { /* ignore shutdown */ }
        }
        else
        {
            Display();
        }
    }

    private void RepositionToasts(Rectangle workArea)
    {
        const int margin = 12;
        const int gap = 8;
        var y = workArea.Bottom - margin;

        for (var i = _activeToasts.Count - 1; i >= 0; i--)
        {
            var t = _activeToasts[i];
            if (t.IsDisposed) continue;
            y -= t.Height;
            t.Location = new Point(workArea.Right - t.Width - margin, Math.Max(workArea.Top + margin, y));
            y -= gap;
        }
    }
}
