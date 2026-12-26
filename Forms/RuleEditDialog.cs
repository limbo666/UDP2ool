using UDP2ool.Models;
using UDP2ool.Services;

namespace UDP2ool.Forms;

public sealed class RuleEditDialog : Form
{
    public MatchRule ResultRule { get; private set; }

    private readonly TextBox _txtName;
    private readonly CheckBox _chkEnabled;
    private readonly ComboBox _cmbMode;
    private readonly TextBox _txtPattern;
    private readonly CheckBox _chkCase;
    private readonly CheckBox _chkSound;
    private readonly TextBox _txtWav;
    private readonly CheckBox _chkPopup;
    private readonly CheckBox _chkAutoReply;
    private readonly TextBox _txtReply;
    private readonly ComboBox _cmbReplyFmt;
    private readonly ComboBox _cmbHighlight;

    private static readonly string[] HighlightKeys = ["none", "ok", "warn", "err", "accent"];

    public RuleEditDialog(MatchRule existing)
    {
        ResultRule = existing.Clone();
        var t = ThemeManager.Tokens;

        Text = "Edit RX Match Rule";
        AppInfo.ApplyIcon(this);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(460, 415);
        BackColor = t.WindowBg;
        ForeColor = t.Text;
        Font = new Font("Segoe UI", 9f);

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14),
            ColumnCount = 2,
            RowCount = 11,
            BackColor = t.WindowBg
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _txtName = new TextBox { Dock = DockStyle.Fill, Text = ResultRule.Name, MaxLength = 40 };
        _chkEnabled = new CheckBox { Text = "Rule enabled", Checked = ResultRule.Enabled, AutoSize = true };

        _cmbMode = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbMode.Items.AddRange(["Contains Text", "Starts With", "Ends With", "Exact Match", "HEX Contains", "Regex"]);
        _cmbMode.SelectedIndex = (int)ResultRule.MatchMode;

        _txtPattern = new TextBox { Dock = DockStyle.Fill, Text = ResultRule.Pattern, Font = new Font("Consolas", 9.5f), MaxLength = 512 };
        _chkCase = new CheckBox { Text = "Case sensitive", Checked = ResultRule.CaseSensitive, AutoSize = true };
        _chkSound = new CheckBox { Text = "Play alert sound", Checked = ResultRule.PlaySound, AutoSize = true };

        var wavPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = new Padding(0) };
        wavPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        wavPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 74));
        _txtWav = new TextBox { Dock = DockStyle.Fill, Text = ResultRule.CustomWavPath, PlaceholderText = "Default system sound" };
        var btnBrowse = UiMetrics.CreateButton("Browse...", ButtonTier.Medium, primary: false, minWidth: 86);
        btnBrowse.Margin = new Padding(6, 0, 0, 0);
        btnBrowse.Click += (_, _) =>
        {
            using var ofd = new OpenFileDialog { Filter = "WAV Audio (*.wav)|*.wav", Title = "Select Alert Sound" };
            if (ofd.ShowDialog(this) == DialogResult.OK) _txtWav.Text = ofd.FileName;
        };
        wavPanel.Controls.Add(_txtWav, 0, 0);
        wavPanel.Controls.Add(btnBrowse, 1, 0);

        _chkPopup = new CheckBox { Text = "Show auto-closing popup toast", Checked = ResultRule.ShowPopup, AutoSize = true };
        _chkAutoReply = new CheckBox { Text = "Send auto-reply back to sender", Checked = ResultRule.AutoReply, AutoSize = true };

        var replyPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = new Padding(0) };
        replyPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 72));
        replyPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
        _txtReply = new TextBox { Dock = DockStyle.Fill, Text = ResultRule.AutoReplyPayload, Font = new Font("Consolas", 9f) };
        _cmbReplyFmt = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbReplyFmt.Items.AddRange(["Text", "HEX"]);
        _cmbReplyFmt.SelectedIndex = ResultRule.AutoReplyFormat == PayloadFormat.Hex ? 1 : 0;
        replyPanel.Controls.Add(_txtReply, 0, 0);
        replyPanel.Controls.Add(_cmbReplyFmt, 1, 0);

        _cmbHighlight = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbHighlight.Items.AddRange(["None", "OK / Active", "Warning / Amber", "Error / Brick", "Accent"]);
        _cmbHighlight.SelectedIndex = Math.Max(0, Array.IndexOf(HighlightKeys, ResultRule.HighlightKey));

        foreach (Control c in new Control[] { _txtName, _cmbMode, _txtPattern, _txtWav, _txtReply, _cmbReplyFmt, _cmbHighlight })
            ThemeManager.StyleInput(c);

        AddRow(table, 0, "Rule Name:", _txtName);
        AddRow(table, 1, "", _chkEnabled);
        AddRow(table, 2, "Match Mode:", _cmbMode);
        AddRow(table, 3, "Pattern:", _txtPattern);
        AddRow(table, 4, "", _chkCase);
        AddRow(table, 5, "", _chkSound);
        AddRow(table, 6, "Custom .wav:", wavPanel);
        AddRow(table, 7, "", _chkPopup);
        AddRow(table, 8, "", _chkAutoReply);
        AddRow(table, 9, "Auto-Reply:", replyPanel);
        AddRow(table, 10, "Row Highlight:", _cmbHighlight);

        var btnBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 46,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(14, 8, 14, 8),
            BackColor = t.PanelBg
        };
        var btnOk = UiMetrics.CreateButton("Save", ButtonTier.Medium, primary: true, minWidth: 88);
        var btnCancel = UiMetrics.CreateButton("Cancel", ButtonTier.Medium, primary: false, minWidth: 88);
        btnCancel.Margin = new Padding(0, 0, 8, 0);
        btnCancel.DialogResult = DialogResult.Cancel;
        btnBar.Controls.Add(btnOk);
        btnBar.Controls.Add(btnCancel);

        Controls.Add(table);
        Controls.Add(btnBar);
        AcceptButton = btnOk;
        CancelButton = btnCancel;

        void UpdateEnabled()
        {
            _txtWav.Enabled = _chkSound.Checked;
            btnBrowse.Enabled = _chkSound.Checked;
            _txtReply.Enabled = _chkAutoReply.Checked;
            _cmbReplyFmt.Enabled = _chkAutoReply.Checked;
        }
        _chkSound.CheckedChanged += (_, _) => UpdateEnabled();
        _chkAutoReply.CheckedChanged += (_, _) => UpdateEnabled();
        btnOk.Click += OnSave;

        UpdateEnabled();
        Shown += (_, _) => ThemeManager.ApplyWindowChrome(this);
    }

    private static void AddRow(TableLayoutPanel t, int row, string label, Control ctrl)
    {
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 31));
        if (!string.IsNullOrEmpty(label))
        {
            t.Controls.Add(new Label
            {
                Text = label,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, row);
        }
        t.Controls.Add(ctrl, 1, row);
    }

    private void OnSave(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_txtName.Text))
        {
            MessageBox.Show(this, "Please enter a rule name.", "UDP 2ool", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (string.IsNullOrEmpty(_txtPattern.Text))
        {
            MessageBox.Show(this, "Please enter a match pattern.", "UDP 2ool", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_chkAutoReply.Checked)
        {
            var fmt = _cmbReplyFmt.SelectedIndex == 1 ? PayloadFormat.Hex : PayloadFormat.TextEscaped;
            var (_, err) = PayloadCodec.Parse(_txtReply.Text, fmt);
            if (err is not null)
            {
                MessageBox.Show(this, $"Invalid auto-reply payload: {err}", "UDP 2ool", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
        }

        ResultRule.Name = _txtName.Text.Trim();
        ResultRule.Enabled = _chkEnabled.Checked;
        ResultRule.MatchMode = (RuleMatchMode)_cmbMode.SelectedIndex;
        ResultRule.Pattern = _txtPattern.Text;
        ResultRule.CaseSensitive = _chkCase.Checked;
        ResultRule.PlaySound = _chkSound.Checked;
        ResultRule.CustomWavPath = _txtWav.Text.Trim();
        ResultRule.ShowPopup = _chkPopup.Checked;
        ResultRule.AutoReply = _chkAutoReply.Checked;
        ResultRule.AutoReplyPayload = _txtReply.Text;
        ResultRule.AutoReplyFormat = _cmbReplyFmt.SelectedIndex == 1 ? PayloadFormat.Hex : PayloadFormat.TextEscaped;
        ResultRule.HighlightKey = HighlightKeys[Math.Clamp(_cmbHighlight.SelectedIndex, 0, HighlightKeys.Length - 1)];

        DialogResult = DialogResult.OK;
        Close();
    }
}
