using System.ComponentModel;
using UDP2ool.Models;
using UDP2ool.Services;

namespace UDP2ool.Forms;

public sealed class RxLogForm : Form
{
    private readonly RxLogControl _logControl;
    private Form? _snapPartner;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool AllowRealClose { get; set; }

    public RxLogForm(RxLogControl logControl, WindowPlacement placement, Form? snapPartner = null)
    {
        _logControl = logControl;
        _snapPartner = snapPartner;

        Text = "UDP 2ool — Incoming Messages";
        AppInfo.ApplyIcon(this);
        MinimumSize = new Size(780, 360);
        Size = placement.Width >= 780 && placement.Height >= 360
            ? new Size(placement.Width, placement.Height)
            : new Size(860, 680);

        if (placement.X >= 0 && placement.Y >= 0 && IsVisibleOnScreen(placement.X, placement.Y))
        {
            StartPosition = FormStartPosition.Manual;
            Location = new Point(placement.X, placement.Y);
        }
        else
        {
            StartPosition = FormStartPosition.Manual;
        }

        AttachControl();
        ApplyTheme();
        Shown += (_, _) => ThemeManager.ApplyWindowChrome(this);
    }

    public void SetSnapPartner(Form partner) => _snapPartner = partner;

    public void AttachControl()
    {
        if (_logControl.Parent != this)
        {
            _logControl.Parent?.Controls.Remove(_logControl);
            _logControl.Dock = DockStyle.Fill;
            Controls.Add(_logControl);
        }
        _logControl.UpdateDockState(isDetached: true);
    }

    public void ApplyTheme()
    {
        BackColor = ThemeManager.Tokens.WindowBg;
        ForeColor = ThemeManager.Tokens.Text;
        ThemeManager.ApplyWindowChrome(this);
    }

    protected override void WndProc(ref Message m)
    {
        WindowSnapHelper.HandleMoving(this, ref m, _snapPartner);
        base.WndProc(ref m);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!AllowRealClose && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            return;
        }
        base.OnFormClosing(e);
    }

    private static bool IsVisibleOnScreen(int x, int y)
        => Screen.AllScreens.Any(s => s.WorkingArea.Contains(x + 40, y + 20));
}
