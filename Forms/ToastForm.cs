using UDP2ool.Services;

namespace UDP2ool.Forms;

public sealed class ToastForm : Form
{
    private readonly System.Windows.Forms.Timer _countdownTimer;
    private readonly Label _timerLabel;
    private readonly Panel _progressBar;
    private readonly int _totalTicks;
    private int _remainingTicks;

    protected override bool ShowWithoutActivation => true;

    public ToastForm(string title, string message, string highlightKey, int autoCloseSeconds)
    {
        var t = ThemeManager.Tokens;
        var accent = ThemeManager.GetSemanticColor(highlightKey == "none" ? "accent" : highlightKey);

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        Size = new Size(320, 86);
        BackColor = t.PanelBg;
        DoubleBuffered = true;
        Cursor = Cursors.Hand;

        var borderPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0),
            BackColor = t.Border
        };

        var inner = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = t.PanelBg,
            Margin = new Padding(1)
        };
        borderPanel.Padding = new Padding(1);

        var strip = new Panel
        {
            Dock = DockStyle.Left,
            Width = 5,
            BackColor = accent
        };

        var progressTrack = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 3,
            BackColor = t.WindowBg
        };
        _progressBar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 313,
            BackColor = accent
        };
        progressTrack.Controls.Add(_progressBar);

        var content = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10, 8, 8, 6),
            BackColor = t.PanelBg
        };

        var lblTitle = new Label
        {
            Text = title,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            ForeColor = t.Text,
            AutoSize = false,
            Height = 19,
            Dock = DockStyle.Top,
            AutoEllipsis = true
        };

        var lblMsg = new Label
        {
            Text = message,
            Font = new Font("Consolas", 8.5f, FontStyle.Regular),
            ForeColor = t.MutedText,
            AutoSize = false,
            Height = 30,
            Dock = DockStyle.Top,
            AutoEllipsis = true
        };

        _timerLabel = new Label
        {
            Text = $"Auto-closes in {autoCloseSeconds}s (click to close)",
            Font = new Font("Segoe UI", 7.5f),
            ForeColor = t.MutedText,
            AutoSize = false,
            Height = 16,
            Dock = DockStyle.Bottom
        };

        content.Controls.Add(_timerLabel);
        content.Controls.Add(lblMsg);
        content.Controls.Add(lblTitle);

        inner.Controls.Add(content);
        inner.Controls.Add(progressTrack);
        inner.Controls.Add(strip);
        borderPanel.Controls.Add(inner);
        Controls.Add(borderPanel);

        foreach (Control c in new Control[] { this, borderPanel, inner, content, lblTitle, lblMsg, _timerLabel, strip })
            c.Click += (_, _) => Close();

        _totalTicks = Math.Max(1, autoCloseSeconds * 10);
        _remainingTicks = _totalTicks;
        _countdownTimer = new System.Windows.Forms.Timer { Interval = 100 };
        _countdownTimer.Tick += (_, _) =>
        {
            _remainingTicks--;
            var ratio = Math.Max(0f, (float)_remainingTicks / _totalTicks);
            _progressBar.Width = (int)(inner.ClientSize.Width * ratio);
            var secsLeft = (int)Math.Ceiling(_remainingTicks / 10.0);
            _timerLabel.Text = $"Auto-closes in {secsLeft}s (click to close)";
            if (_remainingTicks <= 0)
            {
                _countdownTimer.Stop();
                Close();
            }
        };
        _countdownTimer.Start();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _countdownTimer.Stop();
            _countdownTimer.Dispose();
        }
        base.Dispose(disposing);
    }
}
