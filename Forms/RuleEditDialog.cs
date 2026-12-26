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
    private readonly ComboBox _cmbSound;
    private readonly Button _btnTestSound;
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
        ClientSize = new Size(490, 456);
        BackColor = t.WindowBg;
        ForeColor = t.Text;
        Font = new Font("Segoe UI", 9f);

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14),
            ColumnCount = 2,
            RowCount = 12,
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

        var soundPreviewRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = new Padding(0) };
        soundPreviewRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        soundPreviewRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 78));
        _cmbSound = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbSound.Items.Add("Use Global Default Sound");
        foreach (var opt in AlertService.BuiltInSounds)
            _cmbSound.Items.Add(opt.DisplayName);
        _cmbSound.Items.Add("Custom .wav File...");

        _btnTestSound = UiMetrics.CreateButton("Test", ButtonTier.Small, primary: false, minWidth: 72);
        _btnTestSound.Margin = new Padding(6, 0, 0, 0);
        soundPreviewRow.Controls.Add(_cmbSound, 0, 0);
        soundPreviewRow.Controls.Add(_btnTestSound, 1, 0);

        var wavPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = new Padding(0) };
        wavPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        wavPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
        _txtWav = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "Select a custom .wav file..." };

        var saved = (ResultRule.CustomWavPath ?? string.Empty).Trim();
        if (saved.Length == 0)
        {
            _cmbSound.SelectedIndex = 0; // Use Global Default
        }
        else
        {
            var idx = -1;
            for (var i = 0; i < AlertService.BuiltInSounds.Count; i++)
            {
                if (AlertService.BuiltInSounds[i].Key.Equals(saved, StringComparison.OrdinalIgnoreCase))
                {
                    idx = i;
                    break;
                }
            }
            if (idx >= 0) _cmbSound.SelectedIndex = idx + 1;
            else
            {
                _cmbSound.SelectedIndex = AlertService.BuiltInSounds.Count + 1; // Custom
                _txtWav.Text = saved;
            }
        }

        string GetRuleSoundSpec()
        {
            var si = _cmbSound.SelectedIndex;
            if (si == 0) return string.Empty;
            if (si >= 1 && si <= AlertService.BuiltInSounds.Count)
                return AlertService.BuiltInSounds[si - 1].Key;
            return _txtWav.Text.Trim();
        }
        var previewAlerts = new AlertService();
        _btnTestSound.Click += (_, _) => previewAlerts.PlaySound(GetRuleSoundSpec());

        var btnBrowse = UiMetrics.CreateButton("Browse...", ButtonTier.Small, primary: false, minWidth: 86);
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

        foreach (Control c in new Control[] { _txtName, _cmbMode, _txtPattern, _cmbSound, _txtWav, _txtReply, _cmbReplyFmt, _cmbHighlight })
            ThemeManager.StyleInput(c);

        AddRow(table, 0, "Rule Name:", _txtName);
        AddRow(table, 1, "", _chkEnabled);
        AddRow(table, 2, "Match Mode:", _cmbMode);
        AddRow(table, 3, "Pattern:", _txtPattern);
        AddRow(table, 4, "", _chkCase);
        AddRow(table, 5, "", _chkSound);
        AddRow(table, 6, "Alert Sound:", soundPreviewRow);
        AddRow(table, 7, "Custom .wav:", wavPanel);
        AddRow(table, 8, "", _chkPopup);
        AddRow(table, 9, "", _chkAutoReply);
        AddRow(table, 10, "Auto-Reply:", replyPanel);
        AddRow(table, 11, "Row Highlight:", _cmbHighlight);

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
            var isCustom = _cmbSound.SelectedIndex == AlertService.BuiltInSounds.Count + 1;
            _cmbSound.Enabled = _chkSound.Checked;
            _btnTestSound.Enabled = _chkSound.Checked;
            _txtWav.Enabled = _chkSound.Checked && isCustom;
            btnBrowse.Enabled = _chkSound.Checked && isCustom;
            _txtReply.Enabled = _chkAutoReply.Checked;
            _cmbReplyFmt.Enabled = _chkAutoReply.Checked;
        }
        _chkSound.CheckedChanged += (_, _) => UpdateEnabled();
        _cmbSound.SelectedIndexChanged += (_, _) => UpdateEnabled();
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
        var soundIdx = _cmbSound.SelectedIndex;
        ResultRule.CustomWavPath = soundIdx == 0
            ? string.Empty
            : soundIdx <= AlertService.BuiltInSounds.Count
                ? AlertService.BuiltInSounds[soundIdx - 1].Key
                : _txtWav.Text.Trim();
        ResultRule.ShowPopup = _chkPopup.Checked;
        ResultRule.AutoReply = _chkAutoReply.Checked;
        ResultRule.AutoReplyPayload = _txtReply.Text;
        ResultRule.AutoReplyFormat = _cmbReplyFmt.SelectedIndex == 1 ? PayloadFormat.Hex : PayloadFormat.TextEscaped;
        ResultRule.HighlightKey = HighlightKeys[Math.Clamp(_cmbHighlight.SelectedIndex, 0, HighlightKeys.Length - 1)];

        DialogResult = DialogResult.OK;
        Close();
    }
}
