using System.Media;
using UDP2ool.Forms;

namespace UDP2ool.Services;

public sealed class AlertService
{
    private readonly List<ToastForm> _activeToasts = [];

    public void PlaySound(string? customWavPath)
    {
        Task.Run(() =>
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(customWavPath) && File.Exists(customWavPath))
                {
                    using var player = new SoundPlayer(customWavPath);
                    player.Play();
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
            var index = _activeToasts.Count;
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
