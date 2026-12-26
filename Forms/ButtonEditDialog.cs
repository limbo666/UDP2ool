using System.Net;
using UDP2ool.Models;
using UDP2ool.Services;

namespace UDP2ool.Forms;

public sealed class ButtonEditDialog : Form
{
    public MacroButton ResultButton { get; private set; }

    private readonly TextBox _txtLabel;
    private readonly TextBox _txtPayload;
    private readonly ComboBox _cmbFormat;
    private readonly CheckBox _chkHeadTail;
    private readonly CheckBox _chkGlobal;
    private readonly TextBox _txtIp;
    private readonly NumericUpDown _numPort;
    private readonly ComboBox _cmbColor;
    private readonly Panel _colorSwatch;

    private static readonly string[] ColorKeys = ["accent", "ok", "warn", "err", "neutral"];

    public ButtonEditDialog(MacroButton existing, string defaultIp, int defaultPort)
    {
        ResultButton = existing.Clone();
        var t = ThemeManager.Tokens;

        Text = "Edit Programmable Button";
        AppInfo.ApplyIcon(this);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(420, 320);
        BackColor = t.WindowBg;
        ForeColor = t.Text;
        Font = new Font("Segoe UI", 9f);

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14),
            ColumnCount = 2,
            RowCount = 8,
            BackColor = t.WindowBg
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _txtLabel = new TextBox { Dock = DockStyle.Fill, Text = ResultButton.Label, MaxLength = 40 };
        _txtPayload = new TextBox { Dock = DockStyle.Fill, Text = ResultButton.Payload, Font = new Font("Consolas", 9.5f), MaxLength = 4096 };
        _cmbFormat = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbFormat.Items.AddRange(["Text / Escape (\\r, \\n, \\xNN)", "HEX Bytes (e.g. AA 55 01)"]);
        _cmbFormat.SelectedIndex = ResultButton.Format == PayloadFormat.Hex ? 1 : 0;

        _chkHeadTail = new CheckBox { Text = "Attach active Head / Tail when sending", Checked = ResultButton.UseHeadTail, AutoSize = true };
        _chkGlobal = new CheckBox { Text = "Use main window target IP & TX port", Checked = ResultButton.UseGlobalTarget, AutoSize = true };

        _txtIp = new TextBox
        {
            Dock = DockStyle.Fill,
            Text = string.IsNullOrWhiteSpace(ResultButton.TargetIp) ? defaultIp : ResultButton.TargetIp,
            Font = new Font("Consolas", 9f)
        };
        _numPort = new NumericUpDown
        {
            Dock = DockStyle.Fill,
            Minimum = 1,
            Maximum = 65535,
            Value = Math.Clamp(ResultButton.TargetPort <= 0 ? defaultPort : ResultButton.TargetPort, 1, 65535)
        };

        var targetPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = new Padding(0) };
        targetPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));
        targetPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
        targetPanel.Controls.Add(_txtIp, 0, 0);
        targetPanel.Controls.Add(_numPort, 1, 0);

        var colorRow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0) };
        _cmbColor = new ComboBox { Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbColor.Items.AddRange(["Accent (Primary)", "OK / Active", "Warning / Amber", "Error / Brick", "Neutral"]);
        _cmbColor.SelectedIndex = Math.Max(0, Array.IndexOf(ColorKeys, ResultButton.ColorKey));
        _colorSwatch = new Panel { Size = new Size(28, 23), Margin = new Padding(6, 1, 0, 0), BorderStyle = BorderStyle.FixedSingle };
        colorRow.Controls.Add(_cmbColor);
        colorRow.Controls.Add(_colorSwatch);

        foreach (Control c in new Control[] { _txtLabel, _txtPayload, _cmbFormat, _txtIp, _numPort, _cmbColor })
            ThemeManager.StyleInput(c);

        AddRow(table, 0, "Label:", _txtLabel);
        AddRow(table, 1, "Message:", _txtPayload);
        AddRow(table, 2, "Format:", _cmbFormat);
        AddRow(table, 3, "", _chkHeadTail);
        AddRow(table, 4, "", _chkGlobal);
        AddRow(table, 5, "Custom IP:Port:", targetPanel);
        AddRow(table, 6, "Button Color:", colorRow);

        var btnPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            Margin = new Padding(0, 8, 0, 0)
        };
        var btnOk = UiMetrics.CreateButton("Save", ButtonTier.Medium, primary: true, minWidth: 88);
        btnOk.DialogResult = DialogResult.None;
        var btnCancel = UiMetrics.CreateButton("Cancel", ButtonTier.Medium, primary: false, minWidth: 88);
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Margin = new Padding(0, 0, 8, 0);
        btnPanel.Controls.Add(btnOk);
        btnPanel.Controls.Add(btnCancel);
        table.Controls.Add(btnPanel, 0, 7);
        table.SetColumnSpan(btnPanel, 2);

        Controls.Add(table);
        AcceptButton = btnOk;
        CancelButton = btnCancel;

        void UpdateEnabled()
        {
            _txtIp.Enabled = !_chkGlobal.Checked;
            _numPort.Enabled = !_chkGlobal.Checked;
        }
        void UpdateSwatch()
        {
            var idx = Math.Clamp(_cmbColor.SelectedIndex, 0, ColorKeys.Length - 1);
            _colorSwatch.BackColor = ThemeManager.GetSemanticColor(ColorKeys[idx]);
        }

        _chkGlobal.CheckedChanged += (_, _) => UpdateEnabled();
        _cmbColor.SelectedIndexChanged += (_, _) => UpdateSwatch();
        btnOk.Click += OnSaveClick;

        UpdateEnabled();
        UpdateSwatch();
        Shown += (_, _) => ThemeManager.ApplyWindowChrome(this);
    }

    private static void AddRow(TableLayoutPanel t, int row, string label, Control ctrl)
    {
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, row == 7 ? 44 : 33));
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

    private void OnSaveClick(object? sender, EventArgs e)
    {
        var label = _txtLabel.Text.Trim();
        if (string.IsNullOrEmpty(label))
        {
            MessageBox.Show(this, "Please enter a button label.", "UDP 2ool", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var fmt = _cmbFormat.SelectedIndex == 1 ? PayloadFormat.Hex : PayloadFormat.TextEscaped;
        var (_, err) = PayloadCodec.Parse(_txtPayload.Text, fmt);
        if (err is not null)
        {
            MessageBox.Show(this, err, "Invalid Payload", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var ip = _txtIp.Text.Trim();
        if (!_chkGlobal.Checked && (!IPAddress.TryParse(ip, out var parsed) || parsed.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork))
        {
            MessageBox.Show(this, "Please enter a valid custom IPv4 address.", "Invalid IP", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        ResultButton.Label = label;
        ResultButton.Payload = _txtPayload.Text;
        ResultButton.Format = fmt;
        ResultButton.UseHeadTail = _chkHeadTail.Checked;
        ResultButton.UseGlobalTarget = _chkGlobal.Checked;
        ResultButton.TargetIp = _chkGlobal.Checked ? ResultButton.TargetIp : ip;
        ResultButton.TargetPort = (int)_numPort.Value;
        ResultButton.ColorKey = ColorKeys[Math.Clamp(_cmbColor.SelectedIndex, 0, ColorKeys.Length - 1)];

        DialogResult = DialogResult.OK;
        Close();
    }
}
