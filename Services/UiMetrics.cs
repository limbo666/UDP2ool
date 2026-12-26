namespace UDP2ool.Services;

public enum ButtonTier
{
    Small,    // Segmented mode/format toggles — fixed 92 x 30
    Medium,   // Standard toolbar, header, and secondary dialog actions — fixed 96 x 34
    Large     // Primary calls to action (Send, Listen, Save & Close) — fixed 144 x 38
}

public static class UiMetrics
{
    public const int InputHeight = 34;
    public const int HeaderHeight = 62;
    public const int MacroTileHeight = 58;

    public const int BtnSmWidth = 108;
    public const int BtnSmHeight = 32;
    public const int BtnMdWidth = 100;
    public const int BtnMdHeight = 34;
    public const int BtnLgWidth = 148;
    public const int BtnLgHeight = 38;

    public static ToolTip CreateToolTip() => new()
    {
        InitialDelay = 450,
        AutoPopDelay = 12000,
        ReshowDelay = 150,
        ShowAlways = true
    };

    public static void SetTip(ToolTip tip, Control ctrl, string text)
    {
        tip.SetToolTip(ctrl, text);
        if (ctrl is Panel wrap && wrap.Tag as string == "flat-input")
        {
            foreach (Control child in wrap.Controls)
                tip.SetToolTip(child, text);
        }
    }

    public static Button CreateButton(string text, ButtonTier tier, bool primary = false, int? minWidth = null)
    {
        var (w, h, fontSize) = tier switch
        {
            ButtonTier.Small => (Math.Max(BtnSmWidth, minWidth ?? BtnSmWidth), BtnSmHeight, 8.75f),
            ButtonTier.Large => (Math.Max(BtnLgWidth, minWidth ?? BtnLgWidth), BtnLgHeight, 9.25f),
            _ => (Math.Max(BtnMdWidth, minWidth ?? BtnMdWidth), BtnMdHeight, 9f)
        };

        // Fixed deterministic size (AutoSize = false) so buttons NEVER jump or push neighbors on click!
        var btn = new Button
        {
            Text = text,
            AutoSize = false,
            Size = new Size(w, h),
            Padding = new Padding(6, 0, 6, 0),
            Font = new Font("Segoe UI", fontSize, primary && tier == ButtonTier.Large ? FontStyle.Bold : FontStyle.Regular),
            UseCompatibleTextRendering = false,
            TextAlign = ContentAlignment.MiddleCenter
        };

        if (primary) ThemeManager.StylePrimaryButton(btn);
        else ThemeManager.StyleSecondaryButton(btn);

        return btn;
    }

    public static Panel WrapFlatTextBox(TextBox inner, int height = InputHeight)
    {
        inner.BorderStyle = BorderStyle.None;
        inner.Dock = DockStyle.Fill;
        inner.Margin = new Padding(0);

        var outer = new Panel
        {
            Height = height,
            MinimumSize = new Size(48, height),
            Padding = new Padding(10, 7, 10, 5),
            Margin = new Padding(0),
            Tag = "flat-input"
        };
        outer.Paint += (_, e) =>
        {
            using var pen = new Pen(ThemeManager.Tokens.Border, 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, outer.Width - 1, outer.Height - 1);
        };
        outer.Controls.Add(inner);
        outer.Click += (_, _) => inner.Focus();
        RefreshFlatWrapper(outer);
        return outer;
    }

    public static Panel WrapFlatNumeric(NumericUpDown inner, int height = InputHeight)
    {
        inner.BorderStyle = BorderStyle.None;
        inner.Dock = DockStyle.None;
        inner.Margin = new Padding(0);

        var outer = new Panel
        {
            Height = height,
            MinimumSize = new Size(84, height),
            Margin = new Padding(0),
            Tag = "flat-input"
        };
        void LayoutInner()
        {
            inner.Location = new Point(8, Math.Max(4, (outer.Height - inner.Height) / 2));
            inner.Width = Math.Max(40, outer.Width - 18);
        }
        outer.Resize += (_, _) => LayoutInner();
        outer.Paint += (_, e) =>
        {
            using var pen = new Pen(ThemeManager.Tokens.Border, 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, outer.Width - 1, outer.Height - 1);
        };
        outer.Controls.Add(inner);
        outer.Click += (_, _) => inner.Focus();
        LayoutInner();
        RefreshFlatWrapper(outer);
        return outer;
    }

    public static Panel WrapFlatCombo(ComboBox inner, int height = InputHeight)
    {
        inner.DropDownStyle = ComboBoxStyle.DropDownList;
        inner.FlatStyle = FlatStyle.Flat;
        inner.Dock = DockStyle.Fill;
        inner.Margin = new Padding(0);

        var outer = new Panel
        {
            Height = height,
            MinimumSize = new Size(70, height),
            Padding = new Padding(6, 4, 6, 3),
            Margin = new Padding(0),
            Tag = "flat-input"
        };
        outer.Paint += (_, e) =>
        {
            using var pen = new Pen(ThemeManager.Tokens.Border, 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, outer.Width - 1, outer.Height - 1);
        };
        outer.Controls.Add(inner);
        RefreshFlatWrapper(outer);
        return outer;
    }

    public static void RefreshFlatWrapper(Panel wrapper)
    {
        var t = ThemeManager.Tokens;
        wrapper.BackColor = t.InputBg;
        foreach (Control c in wrapper.Controls)
        {
            c.BackColor = t.InputBg;
            c.ForeColor = t.Text;
        }
        wrapper.Invalidate();
    }
}
