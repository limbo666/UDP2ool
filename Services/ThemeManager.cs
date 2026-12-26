using System.Runtime.InteropServices;
using Microsoft.Win32;
using UDP2ool.Models;

namespace UDP2ool.Services;

public sealed record PaletteTokens(
    string DisplayName,
    bool IsDark,
    Color WindowBg,
    Color PanelBg,
    Color HeaderBg,
    Color HeaderText,
    Color InputBg,
    Color Border,
    Color Text,
    Color MutedText,
    Color Accent,
    Color AccentText,
    Color Ok,
    Color OkText,
    Color OkSoft,
    Color TxBg,
    Color TxText,
    Color Warn,
    Color WarnBg,
    Color WarnText,
    Color Err,
    Color ErrBg,
    Color HeartbeatPulse
);

public static class ThemeManager
{
    public static ThemePreset CurrentPreset { get; private set; } = ThemePreset.CombinedSignature;
    public static ThemeMode CurrentMode { get; private set; } = ThemeMode.Light;
    public static PaletteTokens Tokens { get; private set; } = BuildTokens(ThemePreset.CombinedSignature, false);

    public static event EventHandler? ThemeChanged;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    public static void ApplyTheme(ThemePreset preset, ThemeMode mode)
    {
        CurrentPreset = preset;
        CurrentMode = mode;
        var isDark = mode switch
        {
            ThemeMode.Dark => true,
            ThemeMode.Light => false,
            _ => IsWindowsDarkMode()
        };
        Tokens = BuildTokens(preset, isDark);
        ThemeChanged?.Invoke(null, EventArgs.Empty);
    }

    public static string GetPresetDisplayName(ThemePreset preset) => preset switch
    {
        ThemePreset.CombinedSignature => "Combined Signature (All 4)",
        ThemePreset.NavyAndOchre => "Palette 1: Navy & Ochre",
        ThemePreset.MossAndBrick => "Palette 2: Moss & Brick",
        ThemePreset.SageAndStone => "Palette 3: Sage & Stone",
        ThemePreset.OliveAndTaupe => "Palette 4: Olive & Taupe",
        _ => preset.ToString()
    };

    public static bool IsWindowsDarkMode()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var val = key?.GetValue("AppsUseLightTheme");
            return val is int i && i == 0;
        }
        catch
        {
            return false;
        }
    }

    public static void ApplyWindowChrome(Form form)
    {
        if (!form.IsHandleCreated) return;
        try
        {
            var dark = Tokens.IsDark ? 1 : 0;
            // DWMWA_USE_IMMERSIVE_DARK_MODE = 20
            _ = DwmSetWindowAttribute(form.Handle, 20, ref dark, sizeof(int));
        }
        catch { /* ignore on older Windows */ }
    }

    public static Color GetSemanticColor(string key) => key.ToLowerInvariant() switch
    {
        "ok" => Tokens.Ok,
        "warn" => Tokens.Warn,
        "err" => Tokens.Err,
        "neutral" => Tokens.MutedText,
        _ => Tokens.Accent
    };

    public static (Color Back, Color Fore) GetRowColors(string highlightKey, PacketDirection dir)
    {
        if (highlightKey == "warn") return (Tokens.WarnBg, Tokens.WarnText);
        if (highlightKey == "err") return (Tokens.ErrBg, Tokens.Err);
        if (highlightKey == "ok") return (Tokens.OkSoft, Tokens.IsDark ? Tokens.Text : Tokens.Ok);
        if (highlightKey == "accent") return (Tokens.TxBg, Tokens.TxText);
        if (dir == PacketDirection.Tx) return (Tokens.TxBg, Tokens.TxText);
        return (Tokens.PanelBg, Tokens.Text);
    }

    public static void StylePrimaryButton(Button btn)
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.BackColor = Tokens.Accent;
        btn.ForeColor = Tokens.AccentText;
        // Same BorderSize=1 as secondary so toggling Primary <-> Secondary NEVER shifts width or height!
        btn.FlatAppearance.BorderSize = 1;
        btn.FlatAppearance.BorderColor = Tokens.Accent;
        btn.FlatAppearance.MouseOverBackColor = ControlPaint.Light(Tokens.Accent, 0.12f);
        btn.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(Tokens.Accent, 0.1f);
        btn.Cursor = Cursors.Hand;
    }

    public static void StyleSecondaryButton(Button btn)
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.BackColor = Tokens.PanelBg;
        btn.ForeColor = Tokens.Text;
        btn.FlatAppearance.BorderSize = 1;
        btn.FlatAppearance.BorderColor = Tokens.Border;
        btn.FlatAppearance.MouseOverBackColor = Tokens.OkSoft;
        btn.Cursor = Cursors.Hand;
    }

    public static void StyleInput(Control ctrl)
    {
        ctrl.BackColor = Tokens.InputBg;
        ctrl.ForeColor = Tokens.Text;
        if (ctrl is TextBox tb && tb.BorderStyle == BorderStyle.Fixed3D)
            tb.BorderStyle = BorderStyle.FixedSingle;
        if (ctrl is NumericUpDown nud && nud.BorderStyle == BorderStyle.Fixed3D)
            nud.BorderStyle = BorderStyle.FixedSingle;
        if (ctrl is ComboBox cb)
            cb.FlatStyle = FlatStyle.Flat;
    }

    public static Panel WrapFlatInput(TextBox inner, int height = 30)
    {
        inner.BorderStyle = BorderStyle.None;
        inner.Dock = DockStyle.Fill;
        inner.Margin = new Padding(0);

        var outer = new Panel
        {
            Height = height,
            Padding = new Padding(7, 5, 7, 4),
            Margin = new Padding(0),
            Tag = "flat-input"
        };
        outer.Paint += (_, e) =>
        {
            using var pen = new Pen(Tokens.Border, 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, outer.Width - 1, outer.Height - 1);
        };
        outer.Controls.Add(inner);
        outer.BackColor = Tokens.InputBg;
        inner.BackColor = Tokens.InputBg;
        inner.ForeColor = Tokens.Text;
        outer.Click += (_, _) => inner.Focus();
        return outer;
    }

    public static void RefreshFlatInput(Panel wrapper)
    {
        wrapper.BackColor = Tokens.InputBg;
        foreach (Control c in wrapper.Controls)
        {
            c.BackColor = Tokens.InputBg;
            c.ForeColor = Tokens.Text;
        }
        wrapper.Invalidate();
    }

    public static PaletteTokens BuildTokens(ThemePreset preset, bool dark)
    {
        static Color C(string hex) => ColorTranslator.FromHtml(hex);

        // Exact hex colors sampled from user's uploaded ColorHunt palettes:
        // P1: #133458 (Navy), #838921 (Olive), #D99B21 (Ochre), #FAF7BB (Cream)
        // P2: #8A8635 (Moss), #AA2B1D (Brick), #CC561E (Terracotta), #F3CF7A (Sand)
        // P3: #748873 (Sage), #D1A980 (Tan), #E5E0D8 (Stone), #F8F8F8 (Off-White)
        // P4: #706D54 (Drab Olive), #A08963 (Khaki), #C9B194 (Taupe), #DBDBDB (Gray)

        return (preset, dark) switch
        {
            (ThemePreset.CombinedSignature, false) => new PaletteTokens(
                "Combined Signature", false,
                WindowBg: C("#E5E0D8"),
                PanelBg: C("#F8F8F8"),
                HeaderBg: C("#133458"),
                HeaderText: C("#FAF7BB"),
                InputBg: C("#FFFFFF"),
                Border: C("#C9B194"),
                Text: C("#1F2421"),
                MutedText: C("#706D54"),
                Accent: C("#133458"),
                AccentText: C("#F8F8F8"),
                Ok: C("#748873"),
                OkText: C("#FFFFFF"),
                OkSoft: C("#E3EBE2"),
                TxBg: C("#FAF7BB"),
                TxText: C("#133458"),
                Warn: C("#CC561E"),
                WarnBg: C("#F3CF7A"),
                WarnText: C("#3B2808"),
                Err: C("#AA2B1D"),
                ErrBg: C("#F5DDD9"),
                HeartbeatPulse: C("#FAF7BB")),

            (ThemePreset.CombinedSignature, true) => new PaletteTokens(
                "Combined Signature", true,
                WindowBg: C("#1C2228"),
                PanelBg: C("#252B31"),
                HeaderBg: C("#133458"),
                HeaderText: C("#FAF7BB"),
                InputBg: C("#151B20"),
                Border: C("#4A4839"),
                Text: C("#E5E0D8"),
                MutedText: C("#C9B194"),
                Accent: C("#D99B21"),
                AccentText: C("#133458"),
                Ok: C("#838921"),
                OkText: C("#FAF7BB"),
                OkSoft: C("#2B2E16"),
                TxBg: C("#1A2D42"),
                TxText: C("#FAF7BB"),
                Warn: C("#F3CF7A"),
                WarnBg: C("#4A2B15"),
                WarnText: C("#F3CF7A"),
                Err: C("#F29F95"),
                ErrBg: C("#471914"),
                HeartbeatPulse: C("#F3CF7A")),

            (ThemePreset.NavyAndOchre, false) => new PaletteTokens(
                "Navy & Ochre", false,
                WindowBg: C("#F3F2E8"),
                PanelBg: C("#FFFFFF"),
                HeaderBg: C("#133458"),
                HeaderText: C("#FAF7BB"),
                InputBg: C("#FFFFFF"),
                Border: C("#C5C7B6"),
                Text: C("#133458"),
                MutedText: C("#5A6244"),
                Accent: C("#133458"),
                AccentText: C("#FAF7BB"),
                Ok: C("#838921"),
                OkText: C("#FFFFFF"),
                OkSoft: C("#ECEED3"),
                TxBg: C("#E6ECF2"),
                TxText: C("#133458"),
                Warn: C("#D99B21"),
                WarnBg: C("#FAF7BB"),
                WarnText: C("#4A3800"),
                Err: C("#AA2B1D"),
                ErrBg: C("#F5E1DD"),
                HeartbeatPulse: C("#D99B21")),

            (ThemePreset.NavyAndOchre, true) => new PaletteTokens(
                "Navy & Ochre", true,
                WindowBg: C("#133458"),
                PanelBg: C("#1B416B"),
                HeaderBg: C("#0E2642"),
                HeaderText: C("#FAF7BB"),
                InputBg: C("#0F2A47"),
                Border: C("#345B85"),
                Text: C("#FAF7BB"),
                MutedText: C("#C8CFA3"),
                Accent: C("#D99B21"),
                AccentText: C("#133458"),
                Ok: C("#838921"),
                OkText: C("#FAF7BB"),
                OkSoft: C("#2D3A1A"),
                TxBg: C("#12304F"),
                TxText: C("#FAF7BB"),
                Warn: C("#F3CF7A"),
                WarnBg: C("#4A3A10"),
                WarnText: C("#F3CF7A"),
                Err: C("#F2A39A"),
                ErrBg: C("#4F1E18"),
                HeartbeatPulse: C("#FAF7BB")),

            (ThemePreset.MossAndBrick, false) => new PaletteTokens(
                "Moss & Brick", false,
                WindowBg: C("#F5F0E1"),
                PanelBg: C("#FFFDF7"),
                HeaderBg: C("#8A8635"),
                HeaderText: C("#FFFFFF"),
                InputBg: C("#FFFFFF"),
                Border: C("#D5C7A3"),
                Text: C("#3A321F"),
                MutedText: C("#6E6939"),
                Accent: C("#CC561E"),
                AccentText: C("#FFFFFF"),
                Ok: C("#8A8635"),
                OkText: C("#FFFFFF"),
                OkSoft: C("#EBEAD1"),
                TxBg: C("#FAF1D6"),
                TxText: C("#5C4D16"),
                Warn: C("#CC561E"),
                WarnBg: C("#F3CF7A"),
                WarnText: C("#4A2608"),
                Err: C("#AA2B1D"),
                ErrBg: C("#F6DDD9"),
                HeartbeatPulse: C("#F3CF7A")),

            (ThemePreset.MossAndBrick, true) => new PaletteTokens(
                "Moss & Brick", true,
                WindowBg: C("#231F18"),
                PanelBg: C("#2E2920"),
                HeaderBg: C("#3D3B1A"),
                HeaderText: C("#F3CF7A"),
                InputBg: C("#1B1813"),
                Border: C("#544B34"),
                Text: C("#F5EFE0"),
                MutedText: C("#C7BE8A"),
                Accent: C("#CC561E"),
                AccentText: C("#FFFFFF"),
                Ok: C("#8A8635"),
                OkText: C("#F5EFE0"),
                OkSoft: C("#2E2E14"),
                TxBg: C("#352D18"),
                TxText: C("#F3CF7A"),
                Warn: C("#F3CF7A"),
                WarnBg: C("#522610"),
                WarnText: C("#F3CF7A"),
                Err: C("#F29B91"),
                ErrBg: C("#4A1812"),
                HeartbeatPulse: C("#F3CF7A")),

            (ThemePreset.SageAndStone, false) => new PaletteTokens(
                "Sage & Stone", false,
                WindowBg: C("#E5E0D8"),
                PanelBg: C("#F8F8F8"),
                HeaderBg: C("#748873"),
                HeaderText: C("#F8F8F8"),
                InputBg: C("#FFFFFF"),
                Border: C("#D1A980"),
                Text: C("#2B312A"),
                MutedText: C("#5D6B5C"),
                Accent: C("#748873"),
                AccentText: C("#FFFFFF"),
                Ok: C("#748873"),
                OkText: C("#FFFFFF"),
                OkSoft: C("#E2E9E1"),
                TxBg: C("#EFE7DC"),
                TxText: C("#4F4233"),
                Warn: C("#A8733B"),
                WarnBg: C("#EBD4BA"),
                WarnText: C("#4A341B"),
                Err: C("#AA2B1D"),
                ErrBg: C("#F2DDD9"),
                HeartbeatPulse: C("#F8F8F8")),

            (ThemePreset.SageAndStone, true) => new PaletteTokens(
                "Sage & Stone", true,
                WindowBg: C("#1F241F"),
                PanelBg: C("#293029"),
                HeaderBg: C("#384438"),
                HeaderText: C("#E5E0D8"),
                InputBg: C("#181C18"),
                Border: C("#4D5C4C"),
                Text: C("#E5E0D8"),
                MutedText: C("#B6C2B5"),
                Accent: C("#D1A980"),
                AccentText: C("#1F241F"),
                Ok: C("#748873"),
                OkText: C("#F8F8F8"),
                OkSoft: C("#243023"),
                TxBg: C("#342C24"),
                TxText: C("#D1A980"),
                Warn: C("#D1A980"),
                WarnBg: C("#3E3022"),
                WarnText: C("#E8C8A5"),
                Err: C("#E5968D"),
                ErrBg: C("#42201C"),
                HeartbeatPulse: C("#D1A980")),

            (ThemePreset.OliveAndTaupe, false) => new PaletteTokens(
                "Olive & Taupe", false,
                WindowBg: C("#DBDBDB"),
                PanelBg: C("#F4F2EE"),
                HeaderBg: C("#706D54"),
                HeaderText: C("#F4F2EE"),
                InputBg: C("#FFFFFF"),
                Border: C("#C9B194"),
                Text: C("#2B2920"),
                MutedText: C("#706D54"),
                Accent: C("#706D54"),
                AccentText: C("#FFFFFF"),
                Ok: C("#706D54"),
                OkText: C("#FFFFFF"),
                OkSoft: C("#E3E2D8"),
                TxBg: C("#E6DEC8"),
                TxText: C("#473D2B"),
                Warn: C("#8F6E3E"),
                WarnBg: C("#DFCEB6"),
                WarnText: C("#42331C"),
                Err: C("#AA2B1D"),
                ErrBg: C("#F0DAD6"),
                HeartbeatPulse: C("#F4F2EE")),

            _ => new PaletteTokens(
                "Olive & Taupe", true,
                WindowBg: C("#22211C"),
                PanelBg: C("#2C2B24"),
                HeaderBg: C("#3F3D2F"),
                HeaderText: C("#DBDBDB"),
                InputBg: C("#191814"),
                Border: C("#5A5542"),
                Text: C("#DBDBDB"),
                MutedText: C("#C9B194"),
                Accent: C("#A08963"),
                AccentText: C("#1A1812"),
                Ok: C("#8A8635"),
                OkText: C("#F4F2EE"),
                OkSoft: C("#2E2E1D"),
                TxBg: C("#363022"),
                TxText: C("#C9B194"),
                Warn: C("#C9B194"),
                WarnBg: C("#423725"),
                WarnText: C("#E3CEB3"),
                Err: C("#E5968D"),
                ErrBg: C("#42201C"),
                HeartbeatPulse: C("#C9B194"))
        };
    }
}
