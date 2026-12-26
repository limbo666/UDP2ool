using System.Runtime.InteropServices;

namespace UDP2ool.Services;

public static class WindowSnapHelper
{
    public const int WM_MOVING = 0x0216;
    private const int SnapDistance = 18;

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    public static void HandleMoving(Form movingForm, ref Message m, params Form?[] snapTargets)
    {
        if (m.Msg != WM_MOVING || m.LParam == IntPtr.Zero) return;
        if ((Control.ModifierKeys & Keys.Alt) == Keys.Alt) return; // Hold Alt to bypass snap

        var rect = Marshal.PtrToStructure<RECT>(m.LParam);
        var w = rect.Right - rect.Left;
        var h = rect.Bottom - rect.Top;

        var left = rect.Left;
        var top = rect.Top;
        var bestDx = SnapDistance + 1;
        var bestDy = SnapDistance + 1;

        void TrySnapX(int candidateLeft)
        {
            var d = Math.Abs(candidateLeft - rect.Left);
            if (d < bestDx)
            {
                bestDx = d;
                left = candidateLeft;
            }
        }

        void TrySnapY(int candidateTop)
        {
            var d = Math.Abs(candidateTop - rect.Top);
            if (d < bestDy)
            {
                bestDy = d;
                top = candidateTop;
            }
        }

        // Snap to partner windows
        foreach (var target in snapTargets)
        {
            if (target is null || target.IsDisposed || !target.Visible || target == movingForm)
                continue;

            var tb = target.Bounds;
            var overlapsY = rect.Bottom >= tb.Top - SnapDistance && rect.Top <= tb.Bottom + SnapDistance;
            var overlapsX = rect.Right >= tb.Left - SnapDistance && rect.Left <= tb.Right + SnapDistance;

            if (overlapsY)
            {
                TrySnapX(tb.Right);          // left edge to target right edge
                TrySnapX(tb.Left - w);       // right edge to target left edge
                TrySnapX(tb.Left);           // align left edges
                TrySnapX(tb.Right - w);      // align right edges
            }

            if (overlapsX)
            {
                TrySnapY(tb.Bottom);         // top edge to target bottom edge
                TrySnapY(tb.Top - h);        // bottom edge to target top edge
                TrySnapY(tb.Top);            // align top edges
                TrySnapY(tb.Bottom - h);     // align bottom edges
            }
        }

        // Snap to current screen working area edges
        var center = new Point(rect.Left + w / 2, rect.Top + h / 2);
        var work = Screen.FromPoint(center).WorkingArea;
        TrySnapX(work.Left);
        TrySnapX(work.Right - w);
        TrySnapY(work.Top);
        TrySnapY(work.Bottom - h);

        if (bestDx <= SnapDistance || bestDy <= SnapDistance)
        {
            rect.Left = left;
            rect.Top = top;
            rect.Right = left + w;
            rect.Bottom = top + h;
            Marshal.StructureToPtr(rect, m.LParam, false);
        }
    }
}
