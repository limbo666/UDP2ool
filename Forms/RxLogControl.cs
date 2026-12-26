using System.Reflection;
using UDP2ool.Models;
using UDP2ool.Services;

namespace UDP2ool.Forms;

public sealed class RxLogControl : UserControl
{
    private const int ColDir = 0;
    private const int ColTime = 1;
    private const int ColFrom = 2;
    private const int ColPayload = 3;
    private const int ColRule = 4;

    private readonly AppSettings _settings;
    private readonly List<PacketEntry> _entries = [];

    private readonly Panel _toolbar;
    private readonly CheckBox _chkTimestamps;
    private readonly CheckBox _chkShowSent;
    private readonly CheckBox _chkIgnoreEmpty;
    private readonly CheckBox _chkSound;
    private readonly CheckBox _chkPopup;
    private readonly Panel _formatWrap;
    private readonly ComboBox _cmbFormat;
    private readonly Button _btnClear;
    private readonly Button _btnDockToggle;
    private readonly DataGridView _grid;
    private readonly Panel _footer;
    private readonly Panel _filterWrap;
    private readonly TextBox _txtFilter;
    private readonly Label _lblCount;

    public event EventHandler? DockToggleRequested;
    public event EventHandler? SettingsQuickChanged;

    public RxLogControl(AppSettings settings)
    {
        _settings = settings;
        Font = new Font("Segoe UI", 9.5f);
        DoubleBuffered = true;

        _toolbar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 58,
            Padding = new Padding(14, 12, 14, 12)
        };

        var toolbarLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0)
        };
        toolbarLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        toolbarLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var leftFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            AutoScroll = false,
            Margin = new Padding(0),
            Padding = new Padding(0, 2, 0, 0)
        };
        _chkTimestamps = new CheckBox { Text = "Timestamps", Checked = settings.ShowTimestamps, AutoSize = true, Margin = new Padding(0, 4, 14, 0) };
        _chkSound = new CheckBox { Text = "Sound", Checked = settings.SoundOnReceive, AutoSize = true, Margin = new Padding(0, 4, 14, 0) };
        _chkPopup = new CheckBox { Text = "Popup", Checked = settings.PopupOnReceive, AutoSize = true, Margin = new Padding(0, 4, 0, 0) };
        leftFlow.Controls.AddRange([_chkTimestamps, _chkSound, _chkPopup]);

        var rightFlow = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Margin = new Padding(0),
            Anchor = AnchorStyles.Right | AnchorStyles.Top
        };
        _cmbFormat = new ComboBox();
        _cmbFormat.Items.AddRange(["Text + HEX", "Text Only", "HEX Only"]);
        _cmbFormat.SelectedIndex = (int)settings.RxViewMode;
        _formatWrap = UiMetrics.WrapFlatCombo(_cmbFormat);
        _formatWrap.Width = 122;
        _formatWrap.Margin = new Padding(0, 0, 8, 0);

        _btnClear = UiMetrics.CreateButton("Clear", ButtonTier.Medium, primary: false);
        _btnClear.Margin = new Padding(0, 0, 8, 0);

        _btnDockToggle = UiMetrics.CreateButton(settings.DetachRxWindow ? "Dock" : "Detach", ButtonTier.Medium, primary: true);
        _btnDockToggle.Margin = new Padding(0);
        _btnDockToggle.Click += (_, _) => DockToggleRequested?.Invoke(this, EventArgs.Empty);

        rightFlow.Controls.AddRange([_formatWrap, _btnClear, _btnDockToggle]);
        toolbarLayout.Controls.Add(leftFlow, 0, 0);
        toolbarLayout.Controls.Add(rightFlow, 1, 0);
        _toolbar.Controls.Add(toolbarLayout);

        var sep = new Panel { Dock = DockStyle.Top, Height = 1, Tag = "sep" };

        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            EnableHeadersVisualStyles = false,
            Font = new Font("Consolas", 9f),
            ColumnHeadersHeight = 34,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        };

        typeof(DataGridView).InvokeMember(
            "DoubleBuffered",
            BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.SetProperty,
            null, _grid, [true]);

        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "colDir",
            HeaderText = "Dir",
            Width = 56,
            SortMode = DataGridViewColumnSortMode.NotSortable,
            DefaultCellStyle = new DataGridViewCellStyle
            {
                Alignment = DataGridViewContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
                Padding = new Padding(4, 6, 4, 6)
            }
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "colTime",
            HeaderText = "Time",
            Width = 138,
            SortMode = DataGridViewColumnSortMode.NotSortable
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "colFrom",
            HeaderText = "Endpoint",
            Width = 158,
            SortMode = DataGridViewColumnSortMode.NotSortable
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "colPayload",
            HeaderText = "Payload",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            SortMode = DataGridViewColumnSortMode.NotSortable,
            DefaultCellStyle = new DataGridViewCellStyle { WrapMode = DataGridViewTriState.True }
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "colRule",
            HeaderText = "Rule",
            Width = 142,
            SortMode = DataGridViewColumnSortMode.NotSortable
        });

        if (_grid.Columns.Count > ColDir)
            _grid.Columns[ColDir].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;

        var ctx = new ContextMenuStrip();
        ctx.Items.Add("Copy Payload Text", null, (_, _) => CopySelected(p => p.TextDisplay));
        ctx.Items.Add("Copy Payload HEX", null, (_, _) => CopySelected(p => p.HexDisplay));
        ctx.Items.Add("Copy Full Row", null, (_, _) => CopySelected(p => $"{p.Direction}\t{p.Timestamp:HH:mm:ss.fff}\t{p.Endpoint}\t{p.TextDisplay}\t{p.HexDisplay}"));
        _grid.ContextMenuStrip = ctx;

        var sepBottom = new Panel { Dock = DockStyle.Bottom, Height = 1, Tag = "sep" };

        _footer = new Panel { Dock = DockStyle.Bottom, Height = 54, Padding = new Padding(14, 10, 14, 10) };
        var footerLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Margin = new Padding(0)
        };
        footerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 236));
        footerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footerLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _txtFilter = new TextBox
        {
            PlaceholderText = "Filter messages, IP, or rule...",
            Font = new Font("Segoe UI", 9f)
        };
        _filterWrap = UiMetrics.WrapFlatTextBox(_txtFilter);
        _filterWrap.Dock = DockStyle.Fill;
        _filterWrap.Margin = new Padding(0, 0, 14, 0);

        var filterChecks = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            AutoScroll = false,
            Margin = new Padding(0),
            Padding = new Padding(0, 5, 0, 0)
        };
        _chkShowSent = new CheckBox { Text = "Show Sent (TX)", Checked = settings.ShowSentMessages, AutoSize = true, Margin = new Padding(0, 0, 14, 0) };
        _chkIgnoreEmpty = new CheckBox { Text = "Hide Empty", Checked = settings.IgnoreEmptyPackets, AutoSize = true, Margin = new Padding(0) };
        filterChecks.Controls.AddRange([_chkShowSent, _chkIgnoreEmpty]);

        _lblCount = new Label
        {
            AutoSize = true,
            Anchor = AnchorStyles.Right,
            TextAlign = ContentAlignment.MiddleRight,
            Text = "0 packets",
            Margin = new Padding(12, 0, 0, 0)
        };
        footerLayout.Controls.Add(_filterWrap, 0, 0);
        footerLayout.Controls.Add(filterChecks, 1, 0);
        footerLayout.Controls.Add(_lblCount, 2, 0);
        _footer.Controls.Add(footerLayout);

        Controls.Add(_grid);
        Controls.Add(sepBottom);
        Controls.Add(_footer);
        Controls.Add(sep);
        Controls.Add(_toolbar);

        _chkTimestamps.CheckedChanged += (_, _) =>
        {
            _settings.ShowTimestamps = _chkTimestamps.Checked;
            SetColumnVisible(ColTime, _chkTimestamps.Checked);
            SettingsQuickChanged?.Invoke(this, EventArgs.Empty);
        };
        _chkShowSent.CheckedChanged += (_, _) =>
        {
            _settings.ShowSentMessages = _chkShowSent.Checked;
            RefreshGrid();
            SettingsQuickChanged?.Invoke(this, EventArgs.Empty);
        };
        _chkIgnoreEmpty.CheckedChanged += (_, _) =>
        {
            _settings.IgnoreEmptyPackets = _chkIgnoreEmpty.Checked;
            RefreshGrid();
            SettingsQuickChanged?.Invoke(this, EventArgs.Empty);
        };
        _chkSound.CheckedChanged += (_, _) =>
        {
            _settings.SoundOnReceive = _chkSound.Checked;
            SettingsQuickChanged?.Invoke(this, EventArgs.Empty);
        };
        _chkPopup.CheckedChanged += (_, _) =>
        {
            _settings.PopupOnReceive = _chkPopup.Checked;
            SettingsQuickChanged?.Invoke(this, EventArgs.Empty);
        };
        _cmbFormat.SelectedIndexChanged += (_, _) =>
        {
            _settings.RxViewMode = (RxViewMode)Math.Clamp(_cmbFormat.SelectedIndex, 0, 2);
            RefreshGrid();
            SettingsQuickChanged?.Invoke(this, EventArgs.Empty);
        };
        _txtFilter.TextChanged += (_, _) => RefreshGrid();
        _btnClear.Click += (_, _) => ClearLog();

        SetColumnVisible(ColTime, _settings.ShowTimestamps);

        var tip = UiMetrics.CreateToolTip();
        UiMetrics.SetTip(tip, _chkTimestamps, "Show or hide the millisecond timestamp column.");
        UiMetrics.SetTip(tip, _chkShowSent, "Show or hide outgoing (TX) packets. Uncheck to focus only on received (RX) messages.");
        UiMetrics.SetTip(tip, _chkIgnoreEmpty, "Hide empty 0-byte UDP packets so only packets containing data appear.");
        UiMetrics.SetTip(tip, _chkSound, "Play the default alert sound for every incoming packet (even if no rule matches).");
        UiMetrics.SetTip(tip, _chkPopup, "Show an auto-closing popup notification for every incoming packet (even if no rule matches).");
        UiMetrics.SetTip(tip, _formatWrap, "Choose how packet payloads are displayed: Text + HEX, Text Only, or HEX Only.");
        UiMetrics.SetTip(tip, _btnClear, "Clear all packets currently shown in the log view.");
        UiMetrics.SetTip(tip, _btnDockToggle, "Switch between a single combined window (Docked) and a separate snap-to-edge window (Detached).");
        UiMetrics.SetTip(tip, _txtFilter, "Filter visible packets by text, HEX bytes, endpoint IP/port, direction (RX/TX), or matched rule name.");

        ApplyTheme();
    }

    public void UpdateDockState(bool isDetached)
    {
        _btnDockToggle.Text = isDetached ? "Dock" : "Detach";
    }

    public void SyncQuickSettings()
    {
        _chkTimestamps.Checked = _settings.ShowTimestamps;
        _chkShowSent.Checked = _settings.ShowSentMessages;
        _chkIgnoreEmpty.Checked = _settings.IgnoreEmptyPackets;
        _chkSound.Checked = _settings.SoundOnReceive;
        _chkPopup.Checked = _settings.PopupOnReceive;
        _cmbFormat.SelectedIndex = (int)_settings.RxViewMode;
        SetColumnVisible(ColTime, _settings.ShowTimestamps);
        RefreshGrid();
    }

    public void AddEntry(PacketEntry entry)
    {
        _entries.Insert(0, entry);
        while (_entries.Count > _settings.MaxLogEntries)
            _entries.RemoveAt(_entries.Count - 1);

        if (MatchesFilter(entry))
        {
            var row = BuildRow(entry);
            _grid.Rows.Insert(0, row);
            ApplyRowStyle(row, entry); // Apply AFTER adding to _grid.Rows!

            while (_grid.Rows.Count > _settings.MaxLogEntries)
                _grid.Rows.RemoveAt(_grid.Rows.Count - 1);
        }

        UpdateCountLabel();
    }

    public void ClearLog()
    {
        _entries.Clear();
        _grid.Rows.Clear();
        UpdateCountLabel();
    }

    public void ApplyTheme()
    {
        var t = ThemeManager.Tokens;
        BackColor = t.WindowBg;
        ForeColor = t.Text;

        _toolbar.BackColor = t.PanelBg;
        foreach (var chk in new[] { _chkTimestamps, _chkShowSent, _chkIgnoreEmpty, _chkSound, _chkPopup })
            chk.ForeColor = t.Text;

        UiMetrics.RefreshFlatWrapper(_formatWrap);
        ThemeManager.StyleSecondaryButton(_btnClear);
        ThemeManager.StylePrimaryButton(_btnDockToggle);

        foreach (Control c in Controls)
        {
            if (c.Tag as string == "sep")
                c.BackColor = t.Border;
        }

        _footer.BackColor = t.PanelBg;
        _lblCount.ForeColor = t.MutedText;
        UiMetrics.RefreshFlatWrapper(_filterWrap);

        _grid.BackgroundColor = t.PanelBg;
        _grid.GridColor = Color.FromArgb(
            (t.Border.R + t.PanelBg.R * 2) / 3,
            (t.Border.G + t.PanelBg.G * 2) / 3,
            (t.Border.B + t.PanelBg.B * 2) / 3);

        _grid.ColumnHeadersDefaultCellStyle.BackColor = t.WindowBg;
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = t.Text;
        _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
        _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = t.WindowBg;
        _grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = t.Text;
        _grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(10, 0, 10, 0);

        _grid.DefaultCellStyle.BackColor = t.PanelBg;
        _grid.DefaultCellStyle.ForeColor = t.Text;
        _grid.DefaultCellStyle.SelectionBackColor = t.Accent;
        _grid.DefaultCellStyle.SelectionForeColor = t.AccentText;
        _grid.DefaultCellStyle.Padding = new Padding(10, 6, 10, 6);

        foreach (DataGridViewColumn col in _grid.Columns)
        {
            col.DefaultCellStyle.SelectionBackColor = t.Accent;
            col.DefaultCellStyle.SelectionForeColor = t.AccentText;
            if (col.Name != "colDir")
                col.DefaultCellStyle.Padding = new Padding(10, 6, 10, 6);
        }

        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (row.Tag is PacketEntry entry)
                ApplyRowStyle(row, entry);
        }
    }

    private DataGridViewRow BuildRow(PacketEntry entry)
    {
        var row = new DataGridViewRow();
        row.CreateCells(_grid,
            entry.Direction == PacketDirection.Tx ? "TX" : "RX",
            entry.Timestamp.ToString("HH:mm:ss.fff"),
            entry.Endpoint,
            FormatPayload(entry),
            entry.MatchedRuleName);
        row.Tag = entry;
        return row;
    }

    private void RefreshGrid()
    {
        _grid.SuspendLayout();
        _grid.Rows.Clear();
        foreach (var entry in _entries)
        {
            if (!MatchesFilter(entry)) continue;
            var row = BuildRow(entry);
            _grid.Rows.Add(row);
            ApplyRowStyle(row, entry); // Apply AFTER adding to _grid.Rows!
        }
        _grid.ResumeLayout();
        UpdateCountLabel();
    }

    private void ApplyRowStyle(DataGridViewRow row, PacketEntry entry)
    {
        var t = ThemeManager.Tokens;
        var (back, fore) = ThemeManager.GetRowColors(entry.HighlightKey, entry.Direction);
        row.DefaultCellStyle.BackColor = back;
        row.DefaultCellStyle.ForeColor = fore;
        row.DefaultCellStyle.SelectionBackColor = t.Accent;
        row.DefaultCellStyle.SelectionForeColor = t.AccentText;

        if (row.Cells.Count > ColDir)
        {
            row.Cells[ColDir].Style.ForeColor = entry.Direction == PacketDirection.Tx
                ? t.TxText
                : (entry.HighlightKey != "none" ? ThemeManager.GetSemanticColor(entry.HighlightKey) : t.Ok);
        }
    }

    private void SetColumnVisible(int index, bool visible)
    {
        if (index >= 0 && index < _grid.Columns.Count)
            _grid.Columns[index].Visible = visible;
    }

    private bool MatchesFilter(PacketEntry entry)
    {
        if (!_settings.ShowSentMessages && entry.Direction == PacketDirection.Tx)
            return false;

        if (_settings.IgnoreEmptyPackets && entry.RawBytes.Length == 0)
            return false;

        var filter = _txtFilter.Text.Trim();
        if (filter.Length == 0) return true;
        return entry.TextDisplay.Contains(filter, StringComparison.OrdinalIgnoreCase)
            || entry.HexDisplay.Contains(filter, StringComparison.OrdinalIgnoreCase)
            || entry.Endpoint.Contains(filter, StringComparison.OrdinalIgnoreCase)
            || entry.MatchedRuleName.Contains(filter, StringComparison.OrdinalIgnoreCase)
            || (entry.Direction == PacketDirection.Tx ? "TX" : "RX").Contains(filter, StringComparison.OrdinalIgnoreCase);
    }

    private string FormatPayload(PacketEntry entry) => _settings.RxViewMode switch
    {
        RxViewMode.TextOnly => entry.TextDisplay,
        RxViewMode.HexOnly => entry.HexDisplay,
        _ => $"{entry.TextDisplay}{Environment.NewLine}{entry.HexDisplay}"
    };

    private void CopySelected(Func<PacketEntry, string> selector)
    {
        if (_grid.SelectedRows.Count == 0) return;
        if (_grid.SelectedRows[0].Tag is PacketEntry entry)
        {
            var text = selector(entry);
            if (!string.IsNullOrEmpty(text))
            {
                try { Clipboard.SetText(text); } catch { /* clipboard temporarily locked */ }
            }
        }
    }

    private void UpdateCountLabel()
    {
        _lblCount.Text = _grid.Rows.Count == _entries.Count
            ? $"{_entries.Count} packets"
            : $"{_grid.Rows.Count} / {_entries.Count}";
    }
}
