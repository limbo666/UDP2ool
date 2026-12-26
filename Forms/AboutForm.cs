using System.Diagnostics;
using UDP2ool.Services;

namespace UDP2ool.Forms;

public sealed class AboutForm : Form
{
    public AboutForm()
    {
        var t = ThemeManager.Tokens;

        Text = $"About {AppInfo.ProductName}";
        AppInfo.ApplyIcon(this);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(620, 696);
        BackColor = t.WindowBg;
        ForeColor = t.Text;
        Font = new Font("Segoe UI", 9.5f);

        // ---- Hero Banner with Real Logo ----
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 148,
            BackColor = Color.FromArgb(0x13, 0x34, 0x57), // Matches logo background seamlessly!
            Padding = new Padding(26, 20, 26, 20)
        };

        var logoBox = new PictureBox
        {
            Size = new Size(108, 108),
            Location = new Point(26, 20),
            SizeMode = PictureBoxSizeMode.Zoom,
            Image = AppInfo.LogoImage,
            BackColor = Color.FromArgb(0x13, 0x34, 0x57)
        };

        var lblName = new Label
        {
            Text = AppInfo.ProductName,
            AutoSize = true,
            Font = new Font("Segoe UI", 22f, FontStyle.Bold),
            ForeColor = ColorTranslator.FromHtml("#FAF7BB"),
            Location = new Point(154, 24)
        };

        var lblVer = new Label
        {
            Text = $"Version {AppInfo.Version}",
            AutoSize = true,
            Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
            ForeColor = ColorTranslator.FromHtml("#D99B21"),
            Location = new Point(157, 68)
        };

        var lblTag = new Label
        {
            Text = AppInfo.Tagline,
            Size = new Size(432, 46),
            Font = new Font("Segoe UI", 9.25f),
            ForeColor = Color.FromArgb(230, 0xFA, 0xF7, 0xBB),
            Location = new Point(157, 94)
        };

        header.Controls.AddRange([logoBox, lblName, lblVer, lblTag]);

        // ---- Warm, Friendly, Less-Technical Body ----
        var body = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(26, 20, 26, 16),
            BackColor = t.WindowBg
        };

        var lblDesc = new Label
        {
            Text = AppInfo.Description,
            Dock = DockStyle.Top,
            AutoSize = true,
            MaximumSize = new Size(564, 0),
            ForeColor = t.Text,
            Font = new Font("Segoe UI", 9.5f),
            Padding = new Padding(0, 0, 0, 14)
        };

        // Friendly highlights card (AutoSize so zero text ever clips!)
        var highlightsCard = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = t.PanelBg,
            Padding = new Padding(16, 12, 16, 14)
        };
        highlightsCard.Paint += (_, e) =>
        {
            using var pen = new Pen(t.Border, 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, highlightsCard.Width - 1, highlightsCard.Height - 1);
        };

        var lblHighTitle = new Label
        {
            Text = "What makes it handy",
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = t.Text,
            Padding = new Padding(0, 0, 0, 6)
        };

        var lblHigh = new Label
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            MaximumSize = new Size(530, 0),
            ForeColor = t.MutedText,
            Font = new Font("Segoe UI", 9f),
            Text =
                "• Send messages to a single device or broadcast to the whole network\n" +
                "• Save one-click buttons and separate setups for each device you work with\n" +
                "• Watch replies live with timestamps, sounds, popups, and automatic replies\n" +
                "• Keep the log docked beside the controls or floating and snapped to the edge"
        };
        highlightsCard.Controls.Add(lblHigh);
        highlightsCard.Controls.Add(lblHighTitle);

        // Credits & Links card (AutoSize + escaped && so link is 100% visible!)
        var creditsCard = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = t.PanelBg,
            Padding = new Padding(16, 12, 16, 14)
        };
        creditsCard.Paint += (_, e) =>
        {
            using var pen = new Pen(t.Border, 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, creditsCard.Width - 1, creditsCard.Height - 1);
        };

        var lblCredTitle = new Label
        {
            Text = "Credits && Project",
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = t.Text,
            Padding = new Padding(0, 0, 0, 6)
        };

        var lblCred = new Label
        {
            Text = $"Created by {AppInfo.Author}  ·  {AppInfo.Organization}",
            Dock = DockStyle.Top,
            AutoSize = true,
            ForeColor = t.Text,
            Font = new Font("Segoe UI", 9.25f),
            Padding = new Padding(0, 0, 0, 6)
        };

        var lblSoundCred = new Label
        {
            Text = "Alert sounds: free notification sounds from Pixabay (pixabay.com)",
            Dock = DockStyle.Top,
            AutoSize = true,
            ForeColor = t.MutedText,
            Font = new Font("Segoe UI", 8.5f),
            Padding = new Padding(0, 0, 0, 6)
        };

        var linkRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        var lblGit = new Label
        {
            Text = "Source && updates: ",
            AutoSize = true,
            ForeColor = t.MutedText,
            Font = new Font("Segoe UI", 9f),
            Margin = new Padding(0, 1, 0, 0)
        };
        var lnkRepo = new LinkLabel
        {
            Text = AppInfo.RepoUrl,
            AutoSize = true,
            Font = new Font("Segoe UI", 9f),
            LinkColor = t.IsDark ? ColorTranslator.FromHtml("#D99B21") : ColorTranslator.FromHtml("#133458"),
            ActiveLinkColor = t.Warn,
            VisitedLinkColor = t.IsDark ? ColorTranslator.FromHtml("#F3CF7A") : ColorTranslator.FromHtml("#133458"),
            Margin = new Padding(0, 1, 0, 0)
        };
        lnkRepo.LinkClicked += (_, _) =>
        {
            try { Process.Start(new ProcessStartInfo { FileName = AppInfo.RepoUrl, UseShellExecute = true }); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, AppInfo.ProductName); }
        };
        linkRow.Controls.AddRange([lblGit, lnkRepo]);

        creditsCard.Controls.Add(linkRow);
        creditsCard.Controls.Add(lblSoundCred);
        creditsCard.Controls.Add(lblCred);
        creditsCard.Controls.Add(lblCredTitle);

        var lblFootNote = new Label
        {
            Text = $"{AppInfo.RuntimeSummary}   ·   Portable settings beside executable",
            Dock = DockStyle.Bottom,
            Height = 24,
            ForeColor = t.MutedText,
            Font = new Font("Segoe UI", 8.25f),
            TextAlign = ContentAlignment.BottomLeft
        };

        body.Controls.Add(lblFootNote);
        body.Controls.Add(creditsCard);
        body.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 12 });
        body.Controls.Add(highlightsCard);
        body.Controls.Add(lblDesc);

        // ---- Footer ----
        var topBorder = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = t.Border };
        var footer = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 60,
            BackColor = t.PanelBg,
            Padding = new Padding(26, 13, 26, 13)
        };

        var btnOpen = UiMetrics.CreateButton("Open Folder", ButtonTier.Medium, primary: false, minWidth: 118);
        btnOpen.Dock = DockStyle.Left;
        btnOpen.Click += (_, _) =>
        {
            try { Process.Start(new ProcessStartInfo { FileName = AppInfo.ConfigDirectory, UseShellExecute = true }); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, AppInfo.ProductName); }
        };

        var btnClose = UiMetrics.CreateButton("Close", ButtonTier.Medium, primary: true, minWidth: 100);
        btnClose.Dock = DockStyle.Right;
        btnClose.DialogResult = DialogResult.OK;

        footer.Controls.Add(btnOpen);
        footer.Controls.Add(btnClose);

        Controls.Add(body);
        Controls.Add(header);
        Controls.Add(topBorder);
        Controls.Add(footer);

        AcceptButton = btnClose;
        CancelButton = btnClose;
        Shown += (_, _) => ThemeManager.ApplyWindowChrome(this);
    }
}
