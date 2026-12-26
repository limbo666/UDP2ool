using System.Diagnostics;
using UDP2ool.Models;
using UDP2ool.Services;

namespace UDP2ool.Forms;

public sealed class OptionsForm : Form
{
    private readonly JsonStorage _storage;
    private readonly AppSettings _settings;
    private readonly List<DeviceProfile> _profiles;
    private DeviceProfile _activeProfile;
    private readonly AlertService _alertService;
    private readonly Action _onStateChanged;

    private readonly TabControl _tabs;
    private readonly ComboBox _cmbThemePreset;
    private readonly ComboBox _cmbThemeMode;
    private readonly Panel _swatchStrip;
    private readonly CheckBox _chkRememberWindows;
    private readonly CheckBox _chkAutoStart;
    private readonly NumericUpDown _numMaxLog;

    private readonly CheckBox _chkSoundOnRx;
    private readonly Panel _soundChoiceWrap;
    private readonly ComboBox _cmbDefaultSound;
    private readonly Panel _defaultWavWrap;
    private readonly TextBox _txtDefaultWav;
    private readonly Button _btnBrowseWav;
    private readonly CheckBox _chkPopupOnRx;
    private readonly NumericUpDown _numPopupSec;
    private readonly NumericUpDown _numLastRxHold;

    private readonly ListBox _lstButtons;
    private readonly ListBox _lstRules;
    private readonly ComboBox _cmbProfileMgmt;
    private readonly TextBox _txtJsonPreview;
    private readonly ComboBox _cmbJsonWhich;
    private readonly Panel _footer;
    private readonly Button _btnAbout;
    private readonly Button _btnSave;
    private readonly Button _btnClose;

    public DeviceProfile ActiveProfile => _activeProfile;
    public bool ActiveProfileChanged { get; private set; }

    public OptionsForm(
        JsonStorage storage,
        AppSettings settings,
        List<DeviceProfile> profiles,
        DeviceProfile activeProfile,
        AlertService alertService,
        Action onStateChanged,
        int initialTab = 0)
    {
        _storage = storage;
        _settings = settings;
        _profiles = profiles;
        _activeProfile = activeProfile;
        _alertService = alertService;
        _onStateChanged = onStateChanged;

        Text = "UDP 2ool — Options & Settings";
        AppInfo.ApplyIcon(this);
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(760, 540);
        Size = new Size(820, 580);
        Font = new Font("Segoe UI", 9.5f);

        _tabs = new TabControl
        {
            Dock = DockStyle.Fill,
            DrawMode = TabDrawMode.OwnerDrawFixed,
            ItemSize = new Size(144, 38),
            SizeMode = TabSizeMode.Fixed,
            Padding = new Point(14, 6)
        };
        _tabs.DrawItem += DrawTabItem;

        // ---- Tab 1: General & Theme ----
        var tabGeneral = new TabPage("General & Theme") { Padding = new Padding(18) };
        var genTable = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2 };
        genTable.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        genTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _cmbThemePreset = new ComboBox { Width = 290, DropDownStyle = ComboBoxStyle.DropDownList };
        foreach (ThemePreset preset in Enum.GetValues<ThemePreset>())
            _cmbThemePreset.Items.Add(ThemeManager.GetPresetDisplayName(preset));
        _cmbThemePreset.SelectedIndex = (int)_settings.ThemePreset;

        _cmbThemeMode = new ComboBox { Width = 190, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbThemeMode.Items.AddRange(["Light", "Dark", "Follow Windows"]);
        _cmbThemeMode.SelectedIndex = (int)_settings.ThemeMode;

        _swatchStrip = new Panel { Width = 290, Height = 26, BorderStyle = BorderStyle.FixedSingle };
        _swatchStrip.Paint += PaintSwatchStrip;

        _chkRememberWindows = new CheckBox { Text = "Remember main & RX log window positions", Checked = _settings.RememberWindowPositions, AutoSize = true };
        _chkAutoStart = new CheckBox { Text = "Auto-start UDP listener on launch", Checked = _settings.AutoStartListening, AutoSize = true };
        _numMaxLog = new NumericUpDown { Width = 110, Minimum = 50, Maximum = 5000, Increment = 50, Value = Math.Clamp(_settings.MaxLogEntries, 50, 5000) };

        AddFormRow(genTable, 0, "Theme Palette:", _cmbThemePreset);
        AddFormRow(genTable, 1, "Appearance Mode:", _cmbThemeMode);
        AddFormRow(genTable, 2, "Palette Preview:", _swatchStrip);
        AddFormRow(genTable, 3, "Max RX Log Entries:", _numMaxLog);
        AddFormRow(genTable, 4, "", _chkRememberWindows);
        AddFormRow(genTable, 5, "", _chkAutoStart);

        var lblThemeTip = new Label
        {
            Text = "All 5 themes use your selected color palettes in both Light and Dark modes. Theme changes preview live immediately.",
            Dock = DockStyle.Bottom,
            AutoSize = true,
            MaximumSize = new Size(700, 0)
        };
        tabGeneral.Controls.Add(genTable);
        tabGeneral.Controls.Add(lblThemeTip);

        // ---- Tab 2: Alerts & Sound ----
        var tabAlerts = new TabPage("Alerts & Sound") { Padding = new Padding(18) };
        var alertTable = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2 };
        alertTable.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        alertTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _chkSoundOnRx = new CheckBox { Text = "Play sound for every incoming packet", Checked = _settings.SoundOnReceive, AutoSize = true };

        var soundChoiceRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
        _cmbDefaultSound = new ComboBox();
        foreach (var opt in AlertService.BuiltInSounds)
            _cmbDefaultSound.Items.Add(opt.DisplayName);
        _cmbDefaultSound.Items.Add("Custom .wav File...");
        _soundChoiceWrap = UiMetrics.WrapFlatCombo(_cmbDefaultSound);
        _soundChoiceWrap.Width = 240;

        var btnTestSound = MakeBtn("Test", 76);
        btnTestSound.Margin = new Padding(8, 0, 0, 0);
        soundChoiceRow.Controls.AddRange([_soundChoiceWrap, btnTestSound]);

        var wavRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
        _txtDefaultWav = new TextBox { PlaceholderText = "Select a custom .wav file..." };
        _defaultWavWrap = UiMetrics.WrapFlatTextBox(_txtDefaultWav);
        _defaultWavWrap.Width = 280;
        _btnBrowseWav = MakeBtn("Browse...", 96);
        _btnBrowseWav.Margin = new Padding(8, 0, 0, 0);
        _btnBrowseWav.Click += (_, _) =>
        {
            using var ofd = new OpenFileDialog { Filter = "WAV Audio (*.wav)|*.wav", Title = "Select Default Alert Sound" };
            if (ofd.ShowDialog(this) == DialogResult.OK) _txtDefaultWav.Text = ofd.FileName;
        };
        wavRow.Controls.AddRange([_defaultWavWrap, _btnBrowseWav]);

        // Set initial dropdown selection from saved DefaultSoundPath
        var savedSound = (_settings.DefaultSoundPath ?? string.Empty).Trim();
        var matchIdx = -1;
        for (var i = 0; i < AlertService.BuiltInSounds.Count; i++)
        {
            if (AlertService.BuiltInSounds[i].Key.Equals(savedSound, StringComparison.OrdinalIgnoreCase))
            {
                matchIdx = i;
                break;
            }
        }
        if (matchIdx >= 0)
        {
            _cmbDefaultSound.SelectedIndex = matchIdx;
            _txtDefaultWav.Text = string.Empty;
        }
        else
        {
            _cmbDefaultSound.SelectedIndex = AlertService.BuiltInSounds.Count; // Custom .wav File...
            _txtDefaultWav.Text = savedSound;
        }

        string GetSelectedDefaultSoundSpec()
        {
            var idx = _cmbDefaultSound.SelectedIndex;
            if (idx >= 0 && idx < AlertService.BuiltInSounds.Count)
                return AlertService.BuiltInSounds[idx].Key;
            return _txtDefaultWav.Text.Trim();
        }

        void UpdateCustomWavEnabled()
        {
            var isCustom = _cmbDefaultSound.SelectedIndex == AlertService.BuiltInSounds.Count;
            _defaultWavWrap.Enabled = isCustom;
            _btnBrowseWav.Enabled = isCustom;
            _defaultWavWrap.BackColor = isCustom ? ThemeManager.Tokens.InputBg : ThemeManager.Tokens.WindowBg;
            _txtDefaultWav.BackColor = _defaultWavWrap.BackColor;
        }
        _cmbDefaultSound.SelectedIndexChanged += (_, _) => UpdateCustomWavEnabled();
        btnTestSound.Click += (_, _) => _alertService.PlaySound(GetSelectedDefaultSoundSpec());
        UpdateCustomWavEnabled();

        _chkPopupOnRx = new CheckBox { Text = "Show popup toast for every incoming packet", Checked = _settings.PopupOnReceive, AutoSize = true };

        var popupRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
        _numPopupSec = new NumericUpDown { Width = 78, Height = 30, Minimum = 1, Maximum = 60, Value = Math.Clamp(_settings.PopupAutoCloseSeconds, 1, 60), Margin = new Padding(0, 2, 10, 0) };
        var btnTestToast = MakeBtn("Preview Popup", 130);
        btnTestToast.Click += (_, _) => _alertService.ShowToast(this, "UDP 2ool — Preview Alert", "FROM 192.168.1.50:5000 → ALARM:HIGH", "warn", (int)_numPopupSec.Value);
        popupRow.Controls.AddRange([_numPopupSec, btnTestToast]);

        _numLastRxHold = new NumericUpDown { Width = 78, Height = 30, Minimum = 1, Maximum = 60, Value = Math.Clamp(_settings.LastRxHoldSeconds, 1, 60), Margin = new Padding(0, 2, 0, 0) };

        AddFormRow(alertTable, 0, "", _chkSoundOnRx);
        AddFormRow(alertTable, 1, "Alert Sound:", soundChoiceRow);
        AddFormRow(alertTable, 2, "Custom .wav File:", wavRow);
        AddFormRow(alertTable, 3, "", _chkPopupOnRx);
        AddFormRow(alertTable, 4, "Auto-Close (seconds):", popupRow);
        AddFormRow(alertTable, 5, "Last RX Strip Hold (sec):", _numLastRxHold);

        var lblAlertNote = new Label
        {
            Text = "Tip: Leave the global toggles off to alert only on RX Match Rules. Built-in sounds use free sounds from Pixabay.",
            Dock = DockStyle.Bottom,
            AutoSize = true
        };
        tabAlerts.Controls.Add(alertTable);
        tabAlerts.Controls.Add(lblAlertNote);

        // ---- Tab 3: Programmable Buttons ----
        var tabButtons = new TabPage("Buttons") { Padding = new Padding(14) };
        _lstButtons = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false, Font = new Font("Consolas", 9f), BorderStyle = BorderStyle.FixedSingle };
        var btnOps = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 128, FlowDirection = FlowDirection.TopDown, Padding = new Padding(10, 0, 0, 0) };
        var bAdd = MakeSideBtn("Add...");
        var bEdit = MakeSideBtn("Edit...");
        var bDel = MakeSideBtn("Delete");
        var bUp = MakeSideBtn("Move Up");
        var bDown = MakeSideBtn("Move Down");
        btnOps.Controls.AddRange([bAdd, bEdit, bDel, bUp, bDown]);
        tabButtons.Controls.Add(_lstButtons);
        tabButtons.Controls.Add(btnOps);

        bAdd.Click += (_, _) =>
        {
            using var dlg = new ButtonEditDialog(new MacroButton(), _activeProfile.TargetIp, _activeProfile.TxPort);
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                _activeProfile.Buttons.Add(dlg.ResultButton);
                SaveActiveProfileAndRefreshLists();
            }
        };
        bEdit.Click += (_, _) => EditSelectedButton();
        _lstButtons.DoubleClick += (_, _) => EditSelectedButton();
        bDel.Click += (_, _) =>
        {
            var idx = _lstButtons.SelectedIndex;
            if (idx < 0) return;
            _activeProfile.Buttons.RemoveAt(idx);
            SaveActiveProfileAndRefreshLists();
        };
        bUp.Click += (_, _) => MoveItem(_activeProfile.Buttons, _lstButtons, -1);
        bDown.Click += (_, _) => MoveItem(_activeProfile.Buttons, _lstButtons, +1);

        // ---- Tab 4: RX Match Rules ----
        var tabRules = new TabPage("RX Match Rules") { Padding = new Padding(14) };
        _lstRules = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false, Font = new Font("Consolas", 9f), BorderStyle = BorderStyle.FixedSingle };
        var ruleOps = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 128, FlowDirection = FlowDirection.TopDown, Padding = new Padding(10, 0, 0, 0) };
        var rAdd = MakeSideBtn("Add...");
        var rEdit = MakeSideBtn("Edit...");
        var rToggle = MakeSideBtn("Enable / Off");
        var rDel = MakeSideBtn("Delete");
        var rUp = MakeSideBtn("Move Up");
        var rDown = MakeSideBtn("Move Down");
        ruleOps.Controls.AddRange([rAdd, rEdit, rToggle, rDel, rUp, rDown]);
        tabRules.Controls.Add(_lstRules);
        tabRules.Controls.Add(ruleOps);

        rAdd.Click += (_, _) =>
        {
            using var dlg = new RuleEditDialog(new MatchRule());
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                _activeProfile.Rules.Add(dlg.ResultRule);
                SaveActiveProfileAndRefreshLists();
            }
        };
        rEdit.Click += (_, _) => EditSelectedRule();
        _lstRules.DoubleClick += (_, _) => EditSelectedRule();
        rToggle.Click += (_, _) =>
        {
            var idx = _lstRules.SelectedIndex;
            if (idx < 0) return;
            _activeProfile.Rules[idx].Enabled = !_activeProfile.Rules[idx].Enabled;
            SaveActiveProfileAndRefreshLists();
            _lstRules.SelectedIndex = idx;
        };
        rDel.Click += (_, _) =>
        {
            var idx = _lstRules.SelectedIndex;
            if (idx < 0) return;
            _activeProfile.Rules.RemoveAt(idx);
            SaveActiveProfileAndRefreshLists();
        };
        rUp.Click += (_, _) => MoveItem(_activeProfile.Rules, _lstRules, -1);
        rDown.Click += (_, _) => MoveItem(_activeProfile.Rules, _lstRules, +1);

        // ---- Tab 5: Profiles & JSON ----
        var tabJson = new TabPage("Profiles & JSON") { Padding = new Padding(14) };

        var topProfBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Padding = new Padding(0, 0, 0, 8)
        };
        _cmbProfileMgmt = new ComboBox { Width = 210, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, 2, 8, 4) };
        var pNew = MakeBtn("New", 66);
        var pRename = MakeBtn("Rename", 82);
        var pDup = MakeBtn("Duplicate", 88);
        var pDel = MakeBtn("Delete", 74);
        var pOpen = MakeBtn("Open Folder", 108);
        foreach (var b in new[] { pNew, pRename, pDup, pDel, pOpen })
            b.Margin = new Padding(0, 0, 6, 4);
        topProfBar.Controls.AddRange([_cmbProfileMgmt, pNew, pRename, pDup, pDel, pOpen]);

        var subJsonBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Padding = new Padding(0, 0, 0, 8)
        };
        _cmbJsonWhich = new ComboBox { Width = 270, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, 2, 8, 0) };
        _cmbJsonWhich.Items.AddRange(["settings.json (sanitized)", "Active Profile JSON (sanitized)"]);
        _cmbJsonWhich.SelectedIndex = 1;
        var btnExport = MakeBtn("Export...", 88);
        var btnImport = MakeBtn("Import...", 88);
        btnExport.Margin = new Padding(0, 0, 6, 0);
        btnImport.Margin = new Padding(0);
        subJsonBar.Controls.AddRange([_cmbJsonWhich, btnExport, btnImport]);

        _txtJsonPreview = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Both,
            WordWrap = false,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Consolas", 8.75f)
        };

        var lblPath = new Label
        {
            Text = $"Config folder beside executable: {_storage.BaseDirectory}",
            Dock = DockStyle.Bottom,
            Height = 26,
            AutoEllipsis = true,
            Padding = new Padding(0, 6, 0, 0)
        };

        tabJson.Controls.Add(_txtJsonPreview);
        tabJson.Controls.Add(subJsonBar);
        tabJson.Controls.Add(topProfBar);
        tabJson.Controls.Add(lblPath);

        _cmbProfileMgmt.SelectedIndexChanged += (_, _) =>
        {
            if (_cmbProfileMgmt.SelectedIndex >= 0 && _cmbProfileMgmt.SelectedIndex < _profiles.Count)
            {
                _activeProfile = _profiles[_cmbProfileMgmt.SelectedIndex];
                ActiveProfileChanged = true;
                RefreshLists();
                RefreshJsonPreview();
            }
        };
        _cmbJsonWhich.SelectedIndexChanged += (_, _) => RefreshJsonPreview();

        pNew.Click += (_, _) => CreateNewProfile();
        pRename.Click += (_, _) => RenameCurrentProfile();
        pDup.Click += (_, _) => DuplicateCurrentProfile();
        pDel.Click += (_, _) => DeleteCurrentProfile();
        pOpen.Click += (_, _) =>
        {
            try { Process.Start(new ProcessStartInfo { FileName = _storage.BaseDirectory, UseShellExecute = true }); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "UDP 2ool"); }
        };
        btnExport.Click += (_, _) =>
        {
            using var sfd = new SaveFileDialog
            {
                Filter = "JSON Profile (*.json)|*.json",
                FileName = $"{_activeProfile.Id}.json"
            };
            if (sfd.ShowDialog(this) == DialogResult.OK)
            {
                File.WriteAllText(sfd.FileName, _storage.ExportProfileJson(_activeProfile));
                MessageBox.Show(this, "Profile exported cleanly.", "UDP 2ool", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        };
        btnImport.Click += (_, _) =>
        {
            using var ofd = new OpenFileDialog { Filter = "JSON Profile (*.json)|*.json" };
            if (ofd.ShowDialog(this) == DialogResult.OK)
            {
                try
                {
                    var imported = _storage.ImportProfile(ofd.FileName);
                    _profiles.Add(imported);
                    _activeProfile = imported;
                    ActiveProfileChanged = true;
                    RefreshProfileCombo();
                    RefreshLists();
                    RefreshJsonPreview();
                    _onStateChanged();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, $"Import failed: {ex.Message}", "UDP 2ool", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        };

        _tabs.TabPages.AddRange([tabGeneral, tabAlerts, tabButtons, tabRules, tabJson]);
        _tabs.SelectedIndex = Math.Clamp(initialTab, 0, _tabs.TabCount - 1);

        // Footer with About button on left, Close + Save & Close on right
        _footer = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 60,
            Padding = new Padding(14, 11, 14, 11)
        };

        _btnAbout = UiMetrics.CreateButton("About...", ButtonTier.Medium, primary: false, minWidth: 94);
        _btnAbout.Dock = DockStyle.Left;
        _btnAbout.Click += (_, _) =>
        {
            using var about = new AboutForm();
            about.ShowDialog(this);
        };

        var rightFooter = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Margin = new Padding(0)
        };
        _btnSave = UiMetrics.CreateButton("Save && Close", ButtonTier.Large, primary: true, minWidth: 136);
        _btnSave.Margin = new Padding(8, 0, 0, 0);
        _btnClose = UiMetrics.CreateButton("Close", ButtonTier.Medium, primary: false, minWidth: 96);
        _btnClose.Margin = new Padding(0, 2, 0, 0);
        _btnClose.DialogResult = DialogResult.Cancel;
        rightFooter.Controls.Add(_btnSave);
        rightFooter.Controls.Add(_btnClose);

        _footer.Controls.Add(_btnAbout);
        _footer.Controls.Add(rightFooter);

        var tip = UiMetrics.CreateToolTip();
        UiMetrics.SetTip(tip, _cmbThemePreset, "Choose one of the 5 custom UDP 2ool color palettes.");
        UiMetrics.SetTip(tip, _cmbThemeMode, "Select Light, Dark, or follow the Windows system appearance.");
        UiMetrics.SetTip(tip, _numMaxLog, "Maximum number of packets kept in memory in the RX / TX log (50–5000).");
        UiMetrics.SetTip(tip, _chkRememberWindows, "Save and restore window positions and sizes between sessions.");
        UiMetrics.SetTip(tip, _chkAutoStart, "Automatically start listening on the active profile's RX port when UDP 2ool launches.");
        UiMetrics.SetTip(tip, _chkSoundOnRx, "Play the selected alert sound for every incoming packet.");
        UiMetrics.SetTip(tip, _soundChoiceWrap, "Choose from embedded notification sounds (courtesy of Pixabay), Windows default beep, or a custom .wav file.");
        UiMetrics.SetTip(tip, _defaultWavWrap, "Path to a custom .wav file (used when 'Custom .wav File...' is selected).");
        UiMetrics.SetTip(tip, _chkPopupOnRx, "Show an auto-closing popup toast for every incoming packet.");
        UiMetrics.SetTip(tip, _numPopupSec, "Seconds before popup toast notifications close automatically (1–60).");
        UiMetrics.SetTip(tip, _numLastRxHold, "Seconds to highlight the latest received packet in the main window strip when the RX Log is hidden (1–60).");
        UiMetrics.SetTip(tip, _cmbJsonWhich, "Preview the sanitized JSON written to disk beside UDP2ool.exe.");
        UiMetrics.SetTip(tip, _btnAbout, $"View version ({AppInfo.DisplayVersion}) and information about {AppInfo.ProductName}.");

        Controls.Add(_tabs);
        Controls.Add(_footer);

        _cmbThemePreset.SelectedIndexChanged += (_, _) => PreviewThemeSelection();
        _cmbThemeMode.SelectedIndexChanged += (_, _) => PreviewThemeSelection();

        _btnSave.Click += (_, _) =>
        {
            _settings.ThemePreset = (ThemePreset)Math.Clamp(_cmbThemePreset.SelectedIndex, 0, 4);
            _settings.ThemeMode = (ThemeMode)Math.Clamp(_cmbThemeMode.SelectedIndex, 0, 2);
            _settings.RememberWindowPositions = _chkRememberWindows.Checked;
            _settings.AutoStartListening = _chkAutoStart.Checked;
            _settings.MaxLogEntries = (int)_numMaxLog.Value;
            _settings.SoundOnReceive = _chkSoundOnRx.Checked;
            _settings.DefaultSoundPath = _cmbDefaultSound.SelectedIndex >= 0 && _cmbDefaultSound.SelectedIndex < AlertService.BuiltInSounds.Count
                ? AlertService.BuiltInSounds[_cmbDefaultSound.SelectedIndex].Key
                : _txtDefaultWav.Text.Trim();
            _settings.PopupOnReceive = _chkPopupOnRx.Checked;
            _settings.PopupAutoCloseSeconds = (int)_numPopupSec.Value;
            _settings.LastRxHoldSeconds = (int)_numLastRxHold.Value;
            _settings.LastProfileId = _activeProfile.Id;

            _storage.SaveSettings(_settings);
            _storage.SaveProfile(_activeProfile);
            ThemeManager.ApplyTheme(_settings.ThemePreset, _settings.ThemeMode);
            _onStateChanged();
            DialogResult = DialogResult.OK;
            Close();
        };

        RefreshProfileCombo();
        RefreshLists();
        RefreshJsonPreview();
        ApplyTheme();
        Shown += (_, _) => ThemeManager.ApplyWindowChrome(this);
    }

    private static Button MakeBtn(string text, int minWidth)
        => UiMetrics.CreateButton(text, ButtonTier.Medium, primary: false, minWidth: minWidth);

    private static Button MakeSideBtn(string text)
    {
        var b = UiMetrics.CreateButton(text, ButtonTier.Medium, primary: false, minWidth: 118);
        b.AutoSize = false;
        b.Width = 118;
        b.Height = UiMetrics.BtnMdHeight;
        b.Margin = new Padding(0, 0, 0, 8);
        return b;
    }

    private static void AddFormRow(TableLayoutPanel t, int row, string label, Control ctrl)
    {
        t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        if (!string.IsNullOrEmpty(label))
        {
            t.Controls.Add(new Label
            {
                Text = label,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 8, 16, 8)
            }, 0, row);
        }
        ctrl.Anchor = AnchorStyles.Left;
        ctrl.Margin = new Padding(0, 6, 0, 6);
        t.Controls.Add(ctrl, 1, row);
    }

    private void DrawTabItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= _tabs.TabPages.Count) return;
        var t = ThemeManager.Tokens;
        var selected = e.Index == _tabs.SelectedIndex;
        var page = _tabs.TabPages[e.Index];

        using (var bg = new SolidBrush(selected ? t.PanelBg : t.WindowBg))
            e.Graphics.FillRectangle(bg, e.Bounds);

        if (selected)
        {
            using var acc = new SolidBrush(t.Accent);
            e.Graphics.FillRectangle(acc, e.Bounds.Left, e.Bounds.Bottom - 3, e.Bounds.Width, 3);
        }

        TextRenderer.DrawText(
            e.Graphics,
            page.Text,
            new Font(Font, selected ? FontStyle.Bold : FontStyle.Regular),
            e.Bounds,
            selected ? t.Text : t.MutedText,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }

    private void PreviewThemeSelection()
    {
        var preset = (ThemePreset)Math.Clamp(_cmbThemePreset.SelectedIndex, 0, 4);
        var mode = (ThemeMode)Math.Clamp(_cmbThemeMode.SelectedIndex, 0, 2);
        _settings.ThemePreset = preset;
        _settings.ThemeMode = mode;
        ThemeManager.ApplyTheme(preset, mode);
        _swatchStrip.Invalidate();
        ApplyTheme();
        RefreshJsonPreview();
        _onStateChanged();
    }

    private void PaintSwatchStrip(object? sender, PaintEventArgs e)
    {
        var t = ThemeManager.Tokens;
        Color[] swatches = [t.HeaderBg, t.WindowBg, t.PanelBg, t.Accent, t.Ok, t.WarnBg, t.Err];
        var w = (float)_swatchStrip.ClientSize.Width / swatches.Length;
        for (var i = 0; i < swatches.Length; i++)
        {
            using var br = new SolidBrush(swatches[i]);
            e.Graphics.FillRectangle(br, i * w, 0, w + 1, _swatchStrip.ClientSize.Height);
        }
    }

    private void ApplyTheme()
    {
        var t = ThemeManager.Tokens;
        BackColor = t.WindowBg;
        ForeColor = t.Text;
        ThemeManager.ApplyWindowChrome(this);
        _tabs.Invalidate();

        foreach (TabPage page in _tabs.TabPages)
        {
            page.BackColor = t.WindowBg;
            page.ForeColor = t.Text;
            StyleRecursive(page, t);
        }

        UiMetrics.RefreshFlatWrapper(_soundChoiceWrap);
        UiMetrics.RefreshFlatWrapper(_defaultWavWrap);
        if (_cmbDefaultSound.SelectedIndex != AlertService.BuiltInSounds.Count)
        {
            _defaultWavWrap.BackColor = t.WindowBg;
            _txtDefaultWav.BackColor = t.WindowBg;
        }

        _footer.BackColor = t.PanelBg;
        ThemeManager.StyleSecondaryButton(_btnAbout);
        ThemeManager.StylePrimaryButton(_btnSave);
        ThemeManager.StyleSecondaryButton(_btnClose);
    }

    private static void StyleRecursive(Control root, PaletteTokens t)
    {
        foreach (Control c in root.Controls)
        {
            if (c.Tag as string == "flat-input" && c is Panel wrap)
            {
                ThemeManager.RefreshFlatInput(wrap);
                continue;
            }

            switch (c)
            {
                case TextBox tb:
                    ThemeManager.StyleInput(tb);
                    break;
                case ComboBox cb:
                    ThemeManager.StyleInput(cb);
                    break;
                case NumericUpDown nud:
                    ThemeManager.StyleInput(nud);
                    break;
                case ListBox lb:
                    lb.BackColor = t.PanelBg;
                    lb.ForeColor = t.Text;
                    break;
                case Button btn:
                    ThemeManager.StyleSecondaryButton(btn);
                    break;
                case CheckBox chk:
                    chk.ForeColor = t.Text;
                    break;
                case Label lbl:
                    lbl.ForeColor = t.Text;
                    break;
                default:
                    if (c.HasChildren) StyleRecursive(c, t);
                    break;
            }
        }
    }

    private void RefreshProfileCombo()
    {
        _cmbProfileMgmt.Items.Clear();
        var sel = 0;
        for (var i = 0; i < _profiles.Count; i++)
        {
            _cmbProfileMgmt.Items.Add(_profiles[i].Name);
            if (_profiles[i].Id == _activeProfile.Id) sel = i;
        }
        if (_cmbProfileMgmt.Items.Count > 0) _cmbProfileMgmt.SelectedIndex = sel;
    }

    private void RefreshLists()
    {
        _lstButtons.Items.Clear();
        foreach (var b in _activeProfile.Buttons)
        {
            var dest = b.UseGlobalTarget ? "Global" : $"{b.TargetIp}:{b.TargetPort}";
            _lstButtons.Items.Add($"{b.Label,-18} | {(b.Format == PayloadFormat.Hex ? "HEX" : "TXT")} | {b.Payload}  [{dest}]");
        }

        _lstRules.Items.Clear();
        foreach (var r in _activeProfile.Rules)
        {
            var state = r.Enabled ? "ON " : "OFF";
            var acts = new List<string>();
            if (r.PlaySound) acts.Add("Sound");
            if (r.ShowPopup) acts.Add("Popup");
            if (r.AutoReply) acts.Add($"Reply:{r.AutoReplyPayload}");
            if (r.HighlightKey != "none") acts.Add($"Row:{r.HighlightKey}");
            _lstRules.Items.Add($"[{state}] {r.Name,-16} | {r.MatchMode}: {r.Pattern}  → {string.Join(", ", acts)}");
        }
    }

    private void RefreshJsonPreview()
    {
        _txtJsonPreview.Text = _cmbJsonWhich.SelectedIndex == 0
            ? _storage.GetSanitizedSettingsJson(_settings)
            : _storage.ExportProfileJson(_activeProfile);
    }

    private void SaveActiveProfileAndRefreshLists()
    {
        _storage.SaveProfile(_activeProfile);
        RefreshLists();
        RefreshJsonPreview();
        _onStateChanged();
    }

    private void EditSelectedButton()
    {
        var idx = _lstButtons.SelectedIndex;
        if (idx < 0) return;
        using var dlg = new ButtonEditDialog(_activeProfile.Buttons[idx], _activeProfile.TargetIp, _activeProfile.TxPort);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            _activeProfile.Buttons[idx] = dlg.ResultButton;
            SaveActiveProfileAndRefreshLists();
            _lstButtons.SelectedIndex = idx;
        }
    }

    private void EditSelectedRule()
    {
        var idx = _lstRules.SelectedIndex;
        if (idx < 0) return;
        using var dlg = new RuleEditDialog(_activeProfile.Rules[idx]);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            _activeProfile.Rules[idx] = dlg.ResultRule;
            SaveActiveProfileAndRefreshLists();
            _lstRules.SelectedIndex = idx;
        }
    }

    private void MoveItem<T>(List<T> list, ListBox lb, int delta)
    {
        var idx = lb.SelectedIndex;
        if (idx < 0) return;
        var target = idx + delta;
        if (target < 0 || target >= list.Count) return;
        (list[idx], list[target]) = (list[target], list[idx]);
        SaveActiveProfileAndRefreshLists();
        lb.SelectedIndex = target;
    }

    private void CreateNewProfile()
    {
        var name = PromptText("New Profile", "Enter a name for the new device profile:", "New Device");
        if (string.IsNullOrWhiteSpace(name)) return;

        var id = JsonStorage.SanitizeFileId(name);
        if (_profiles.Any(p => p.Id == id))
            id = JsonStorage.SanitizeFileId($"{name}-{Guid.NewGuid().ToString("N")[..4]}");

        var prof = new DeviceProfile
        {
            Id = id,
            Name = name.Trim(),
            TargetIp = "127.0.0.1",
            TxPort = 5000,
            RxPort = 5000,
            LinkPorts = true
        };
        _storage.SaveProfile(prof);
        _profiles.Add(prof);
        _activeProfile = prof;
        ActiveProfileChanged = true;
        RefreshProfileCombo();
        RefreshLists();
        RefreshJsonPreview();
        _onStateChanged();
    }

    private void RenameCurrentProfile()
    {
        var name = PromptText("Rename Profile", "Enter the new profile name:", _activeProfile.Name);
        if (string.IsNullOrWhiteSpace(name)) return;
        _activeProfile.Name = name.Trim();
        _storage.SaveProfile(_activeProfile);
        RefreshProfileCombo();
        RefreshJsonPreview();
        _onStateChanged();
    }

    private void DuplicateCurrentProfile()
    {
        var name = PromptText("Duplicate Profile", "Name for the copied profile:", $"{_activeProfile.Name} Copy");
        if (string.IsNullOrWhiteSpace(name)) return;

        var json = _storage.ExportProfileJson(_activeProfile);
        var copy = System.Text.Json.JsonSerializer.Deserialize<DeviceProfile>(json, new System.Text.Json.JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        }) ?? new DeviceProfile();

        copy.Name = name.Trim();
        copy.Id = JsonStorage.SanitizeFileId($"{name}-{Guid.NewGuid().ToString("N")[..4]}");
        _storage.SaveProfile(copy);
        _profiles.Add(copy);
        _activeProfile = copy;
        ActiveProfileChanged = true;
        RefreshProfileCombo();
        RefreshLists();
        RefreshJsonPreview();
        _onStateChanged();
    }

    private void DeleteCurrentProfile()
    {
        if (_profiles.Count <= 1)
        {
            MessageBox.Show(this, "You must keep at least one profile.", "UDP 2ool", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (MessageBox.Show(this, $"Delete profile '{_activeProfile.Name}'?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        _storage.DeleteProfile(_activeProfile.Id);
        _profiles.Remove(_activeProfile);
        _activeProfile = _profiles[0];
        ActiveProfileChanged = true;
        RefreshProfileCombo();
        RefreshLists();
        RefreshJsonPreview();
        _onStateChanged();
    }

    private string? PromptText(string title, string prompt, string defaultValue)
    {
        using var f = new Form
        {
            Text = title,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(360, 134),
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = ThemeManager.Tokens.WindowBg,
            ForeColor = ThemeManager.Tokens.Text,
            Font = new Font("Segoe UI", 9.5f)
        };
        var lbl = new Label { Text = prompt, Location = new Point(16, 14), AutoSize = true };
        var tb = new TextBox { Text = defaultValue };
        var wrap = ThemeManager.WrapFlatInput(tb, 30);
        wrap.Location = new Point(16, 42);
        wrap.Width = 326;
        var ok = MakeBtn("OK", 84);
        ok.DialogResult = DialogResult.OK;
        ok.Location = new Point(172, 86);
        var cancel = MakeBtn("Cancel", 84);
        cancel.DialogResult = DialogResult.Cancel;
        cancel.Location = new Point(260, 86);
        ThemeManager.StylePrimaryButton(ok);
        ThemeManager.StyleSecondaryButton(cancel);
        f.Controls.AddRange([lbl, wrap, ok, cancel]);
        f.AcceptButton = ok;
        f.CancelButton = cancel;
        return f.ShowDialog(this) == DialogResult.OK ? tb.Text : null;
    }
}
