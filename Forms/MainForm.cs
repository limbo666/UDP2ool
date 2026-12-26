using UDP2ool.Models;
using UDP2ool.Services;

namespace UDP2ool.Forms;

public sealed class MainForm : Form
{
    private const int CompactWidth = 640;
    private const int DockedLogWidth = 720;
    private const int DefaultHeight = 890;
    private const int ButtonsModeWidth = 440;

    private readonly JsonStorage _storage;
    private readonly AppSettings _settings;
    private readonly List<DeviceProfile> _profiles;
    private DeviceProfile _activeProfile;
    private readonly UdpEngine _udp;
    private readonly AlertService _alerts;

    private readonly RxLogControl _rxLogControl;
    private readonly RxLogForm _rxLogForm;

    // Header
    private readonly Panel _leftPane;
    private readonly Panel _dockedHost;
    private readonly Panel _headerBar;
    private readonly Panel _hbBadge;
    private readonly Label _lblButtonsProfile;
    private readonly Button _btnButtonsMode;
    private readonly Button _btnToggleLog;
    private readonly Button _btnOptions;
    private bool _buttonsMode;
    private Rectangle _savedMainBounds = Rectangle.Empty;

    private readonly Panel _bodyScroll;
    private readonly TableLayoutPanel _bodyStack;

    // Profile row
    private readonly Panel _profileRow;
    private readonly Panel _profileWrap;
    private readonly ComboBox _cmbProfiles;
    private readonly Button _btnQuickSave;
    private readonly Button _btnManageProfiles;

    // Network Target Card
    private readonly Panel _netCard;
    private readonly Button _btnModeIp;
    private readonly Button _btnModeBcast;
    private readonly Button _btnModeSubnet;
    private readonly TableLayoutPanel _netFields;
    private readonly Panel _targetHost; // Fixed 34px overlay host so switching mode moves NOTHING!
    private readonly Panel _targetIpTextWrap;
    private readonly TextBox _txtTargetIp;
    private readonly Panel _subnetComboWrap;
    private readonly ComboBox _cmbSubnetIp;
    private readonly Panel _broadcastFixedWrap;
    private readonly Label _lblBroadcastFixed;
    private readonly Label _lblTxPortHeader;
    private readonly Panel _txPortWrap;
    private readonly NumericUpDown _numTxPort;
    private readonly TableLayoutPanel _rxPortStack;
    private readonly Panel _rxPortWrap;
    private readonly NumericUpDown _numRxPort;
    private readonly CheckBox _chkSeparateRx;
    private readonly Button _btnListen;

    // Send Message Card
    private readonly Panel _sendCard;
    private readonly Button _btnFmtText;
    private readonly Button _btnFmtHex;
    private readonly CheckBox _chkHead;
    private readonly Panel _headWrap;
    private readonly TextBox _txtHead;
    private readonly CheckBox _chkTail;
    private readonly Panel _tailWrap;
    private readonly TextBox _txtTail;
    private readonly Panel _sendWrap;
    private readonly TextBox _txtSend;
    private readonly Button _btnSendHistory;
    private readonly ContextMenuStrip _historyMenu;
    private readonly AutoCompleteStringCollection _historySource = [];
    private int _historyIndex = -1;
    private string _historyDraft = string.Empty;
    private readonly Button _btnSend;
    private readonly TableLayoutPanel _wireRow;
    private readonly Label _lblWirePreview;
    private readonly Label _lblWireBytes;

    // Quick Buttons Card
    private readonly Panel _macroCard;
    private readonly TableLayoutPanel _macroGrid;

    private readonly StatusStrip _statusStrip;
    private readonly ToolStripStatusLabel _statusState;
    private readonly ToolStripStatusLabel _statusCounters;
    private readonly ToolStripStatusLabel _statusVersion;
    private readonly ToolTip _toolTip;

    // Last RX preview strip
    private readonly Panel _lastRxStrip;
    private readonly Panel _lastRxTopBorder;
    private readonly Panel _lastRxBar;
    private readonly Panel _lastRxBody;
    private readonly Label _lblLastRxMeta;
    private readonly Label _lblLastRxPayload;
    private readonly Panel _lastRxProgressTrack;
    private readonly Panel _lastRxProgress;
    private readonly ToolTip _lastRxTip;
    private readonly System.Windows.Forms.Timer _lastRxTimer;
    private int _lastRxTotalTicks;
    private int _lastRxRemainingTicks;
    private string _lastRxHighlightKey = "none";
    private bool _lastRxActive;

    private readonly System.Windows.Forms.Timer _heartbeatTimer;
    private bool _hbBright;
    private int _rxFlashTicks;
    private bool _suppressEvents;
    private bool _isReady;

    public MainForm(JsonStorage storage, AppSettings settings, bool startInButtonsMode = false, string? profileOverride = null)
    {
        _storage = storage;
        _settings = settings;
        _profiles = _storage.LoadAllProfiles();
        _activeProfile = ResolveInitialProfile(profileOverride);
        _buttonsMode = startInButtonsMode;
        _udp = new UdpEngine();
        _alerts = new AlertService();

        Text = "UDP 2ool";
        AppInfo.ApplyIcon(this);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 9.5f);
        DoubleBuffered = true;

        _rxLogControl = new RxLogControl(_settings);
        _rxLogForm = new RxLogForm(_rxLogControl, _settings.RxWindow, this);
        _rxLogControl.DockToggleRequested += (_, _) => ToggleDockMode();
        _rxLogControl.SettingsQuickChanged += (_, _) => _storage.SaveSettings(_settings);

        _leftPane = new Panel
        {
            Dock = DockStyle.Left,
            Width = CompactWidth - 16,
            Padding = new Padding(0)
        };

        _dockedHost = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(1, 0, 0, 0),
            Visible = false
        };

        // ---- Header Bar (62px fixed, buttons centered vertically, identical borders) ----
        _headerBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = UiMetrics.HeaderHeight,
            Padding = new Padding(18, 14, 18, 14)
        };
        var headerLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0)
        };
        headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var headerLeft = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Margin = new Padding(0),
            Anchor = AnchorStyles.Left
        };

        _hbBadge = new Panel
        {
            Width = 152,
            Height = UiMetrics.BtnMdHeight,
            Margin = new Padding(0)
        };
        _hbBadge.Paint += PaintStatusPill;

        _lblButtonsProfile = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(170, 0),
            AutoEllipsis = true,
            Visible = false,
            Font = new Font("Segoe UI", 8.75f),
            Margin = new Padding(10, 8, 0, 0)
        };
        headerLeft.Controls.AddRange([_hbBadge, _lblButtonsProfile]);

        var headerRight = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Margin = new Padding(0),
            Anchor = AnchorStyles.Right
        };
        _btnButtonsMode = new Button
        {
            Text = "⊞",
            AutoSize = false,
            Size = new Size(40, UiMetrics.BtnMdHeight),
            Font = new Font("Segoe UI Symbol", 11f),
            TextAlign = ContentAlignment.MiddleCenter,
            Margin = new Padding(0, 0, 8, 0),
            Cursor = Cursors.Hand
        };
        _btnToggleLog = UiMetrics.CreateButton("Show Log", ButtonTier.Medium, primary: false);
        _btnOptions = UiMetrics.CreateButton("Options", ButtonTier.Medium, primary: true);
        _btnToggleLog.Margin = new Padding(0, 0, 8, 0);
        _btnOptions.Margin = new Padding(0);
        headerRight.Controls.AddRange([_btnButtonsMode, _btnToggleLog, _btnOptions]);

        headerLayout.Controls.Add(headerLeft, 0, 0);
        headerLayout.Controls.Add(headerRight, 1, 0);
        _headerBar.Controls.Add(headerLayout);

        // ---- Body Container ----
        _bodyScroll = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(18, 12, 18, 8)
        };

        _bodyStack = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 4,
            Margin = new Padding(0)
        };
        _bodyStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        // ---- 1. Profile Row ----
        _profileRow = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, 0, 0, 14)
        };
        var profLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 4,
            Margin = new Padding(0)
        };
        profLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        profLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        profLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        profLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var lblProf = new Label
        {
            Text = "Profile",
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Margin = new Padding(2, 0, 12, 0)
        };
        _cmbProfiles = new ComboBox();
        _profileWrap = UiMetrics.WrapFlatCombo(_cmbProfiles);
        _profileWrap.Dock = DockStyle.Fill;
        _profileWrap.Margin = new Padding(0, 0, 10, 0);

        _btnQuickSave = UiMetrics.CreateButton("Save", ButtonTier.Medium, primary: false);
        _btnQuickSave.Margin = new Padding(0, 0, 8, 0);
        _btnManageProfiles = UiMetrics.CreateButton("Manage", ButtonTier.Medium, primary: false);
        _btnManageProfiles.Margin = new Padding(0);

        profLayout.Controls.Add(lblProf, 0, 0);
        profLayout.Controls.Add(_profileWrap, 1, 0);
        profLayout.Controls.Add(_btnQuickSave, 2, 0);
        profLayout.Controls.Add(_btnManageProfiles, 3, 0);
        _profileRow.Controls.Add(profLayout);

        // ---- 2. Network Target Card ----
        _netCard = MakeCard(new Padding(16, 14, 16, 14), new Padding(0, 0, 0, 12));
        var netLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 3,
            Margin = new Padding(0)
        };
        netLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var netTop = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Margin = new Padding(0, 0, 0, 12) };
        netTop.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        netTop.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var lblNet = new Label { Text = "Network Target", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Margin = new Padding(0) };

        var modeFlow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0), Anchor = AnchorStyles.Right };
        _btnModeIp = UiMetrics.CreateButton("Specific IP", ButtonTier.Small, primary: true);
        _btnModeBcast = UiMetrics.CreateButton("Broadcast", ButtonTier.Small, primary: false);
        _btnModeSubnet = UiMetrics.CreateButton("Subnet", ButtonTier.Small, primary: false);
        _btnModeIp.Margin = new Padding(0, 0, 6, 0);
        _btnModeBcast.Margin = new Padding(0, 0, 6, 0);
        _btnModeSubnet.Margin = new Padding(0);
        modeFlow.Controls.AddRange([_btnModeIp, _btnModeBcast, _btnModeSubnet]);
        netTop.Controls.Add(lblNet, 0, 0);
        netTop.Controls.Add(modeFlow, 1, 0);

        // Steady 3-column row: fixed 34px overlay host for Target IP | TX/Port | RX Port
        _netFields = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 3,
            Margin = new Padding(0, 0, 0, 14)
        };
        _netFields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _netFields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 124));
        _netFields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 124));

        var ipStack = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 2, Margin = new Padding(0, 0, 12, 0) };
        ipStack.Controls.Add(new Label { Text = "Target IP", AutoSize = true, Font = new Font("Segoe UI", 8.5f), Margin = new Padding(0, 0, 0, 5) }, 0, 0);

        // Single fixed 34px host holding all 3 mode controls overlapping at Dock=Fill -> 0px movement!
        _targetHost = new Panel { Dock = DockStyle.Top, Height = UiMetrics.InputHeight, Margin = new Padding(0) };

        _txtTargetIp = new TextBox { Font = new Font("Consolas", 9.5f), PlaceholderText = "e.g. 192.168.1.50" };
        _targetIpTextWrap = UiMetrics.WrapFlatTextBox(_txtTargetIp);
        _targetIpTextWrap.Dock = DockStyle.Fill;

        _cmbSubnetIp = new ComboBox { Font = new Font("Consolas", 9.5f) };
        _subnetComboWrap = UiMetrics.WrapFlatCombo(_cmbSubnetIp);
        _subnetComboWrap.Dock = DockStyle.Fill;
        _subnetComboWrap.Visible = false;

        _broadcastFixedWrap = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10, 2, 10, 2),
            Margin = new Padding(0),
            Visible = false,
            Tag = "fixed-bcast"
        };
        _broadcastFixedWrap.Paint += (_, e) =>
        {
            using var pen = new Pen(ThemeManager.Tokens.Border, 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, _broadcastFixedWrap.Width - 1, _broadcastFixedWrap.Height - 1);
        };
        _lblBroadcastFixed = new Label
        {
            Text = "255.255.255.255 (all)",
            Dock = DockStyle.Fill,
            Font = new Font("Consolas", 9f),
            TextAlign = ContentAlignment.MiddleLeft
        };
        _broadcastFixedWrap.Controls.Add(_lblBroadcastFixed);

        _targetHost.Controls.Add(_targetIpTextWrap);
        _targetHost.Controls.Add(_subnetComboWrap);
        _targetHost.Controls.Add(_broadcastFixedWrap);
        ipStack.Controls.Add(_targetHost, 0, 1);

        var txStack = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 2, Margin = new Padding(0, 0, 6, 0), Padding = new Padding(0, 0, 1, 0) };
        _lblTxPortHeader = new Label
        {
            Text = "Port",
            AutoSize = false,
            Dock = DockStyle.Top,
            Height = 20,
            Font = new Font("Segoe UI", 8.5f),
            Margin = new Padding(0, 0, 0, 4)
        };
        _numTxPort = new NumericUpDown { Minimum = 1, Maximum = 65535, Font = new Font("Consolas", 9.5f), Width = 88 };
        _txPortWrap = UiMetrics.WrapFlatNumeric(_numTxPort);
        _txPortWrap.Dock = DockStyle.Top;
        _txPortWrap.Width = 108;
        txStack.Controls.Add(_lblTxPortHeader, 0, 0);
        txStack.Controls.Add(_txPortWrap, 0, 1);

        _rxPortStack = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 2, Margin = new Padding(6, 0, 0, 0), Padding = new Padding(0, 0, 1, 0) };
        _rxPortStack.Controls.Add(new Label { Text = "RX Port", AutoSize = true, Font = new Font("Segoe UI", 8.5f), Margin = new Padding(0, 0, 0, 5) }, 0, 0);
        _numRxPort = new NumericUpDown { Minimum = 1, Maximum = 65535, Font = new Font("Consolas", 9.5f), Width = 88 };
        _rxPortWrap = UiMetrics.WrapFlatNumeric(_numRxPort);
        _rxPortWrap.Dock = DockStyle.Top;
        _rxPortWrap.Width = 108;
        _rxPortStack.Controls.Add(_rxPortWrap, 0, 1);

        _netFields.Controls.Add(ipStack, 0, 0);
        _netFields.Controls.Add(txStack, 1, 0);
        _netFields.Controls.Add(_rxPortStack, 2, 0);

        var netBottom = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Margin = new Padding(0) };
        netBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        netBottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _chkSeparateRx = new CheckBox
        {
            Text = "Use separate RX port",
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Font = new Font("Segoe UI", 8.75f),
            Margin = new Padding(0)
        };
        _btnListen = UiMetrics.CreateButton("Start Listening", ButtonTier.Large, primary: true);
        _btnListen.Anchor = AnchorStyles.Right;
        netBottom.Controls.Add(_chkSeparateRx, 0, 0);
        netBottom.Controls.Add(_btnListen, 1, 0);

        netLayout.Controls.Add(netTop, 0, 0);
        netLayout.Controls.Add(_netFields, 0, 1);
        netLayout.Controls.Add(netBottom, 0, 2);
        _netCard.Controls.Add(netLayout);

        // ---- 3. Send Message Card ----
        _sendCard = MakeCard(new Padding(16, 14, 16, 14), new Padding(0, 0, 0, 12));
        var sendLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 4,
            Margin = new Padding(0)
        };
        sendLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var sendTop = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Margin = new Padding(0, 0, 0, 12) };
        sendTop.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        sendTop.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var lblSend = new Label { Text = "Send Message", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Margin = new Padding(0) };
        var fmtFlow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0), Anchor = AnchorStyles.Right };
        _btnFmtText = UiMetrics.CreateButton("Text / Esc", ButtonTier.Small, primary: true);
        _btnFmtHex = UiMetrics.CreateButton("HEX", ButtonTier.Small, primary: false);
        _btnFmtText.Margin = new Padding(0, 0, 6, 0);
        _btnFmtHex.Margin = new Padding(0);
        fmtFlow.Controls.AddRange([_btnFmtText, _btnFmtHex]);
        sendTop.Controls.Add(lblSend, 0, 0);
        sendTop.Controls.Add(fmtFlow, 1, 0);

        var htGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            Margin = new Padding(0, 0, 0, 12)
        };
        htGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        htGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        var headStack = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 2, Margin = new Padding(0, 0, 8, 0) };
        _chkHead = new CheckBox { Text = "Head (prefix)", AutoSize = true, Font = new Font("Segoe UI", 8.5f), Margin = new Padding(0, 0, 0, 5) };
        _txtHead = new TextBox { Font = new Font("Consolas", 9.5f), PlaceholderText = "e.g. CMD: or AA 55" };
        _headWrap = UiMetrics.WrapFlatTextBox(_txtHead);
        _headWrap.Dock = DockStyle.Top;
        headStack.Controls.Add(_chkHead, 0, 0);
        headStack.Controls.Add(_headWrap, 0, 1);

        var tailStack = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 2, Margin = new Padding(8, 0, 0, 0) };
        _chkTail = new CheckBox { Text = "Tail (suffix)", AutoSize = true, Font = new Font("Segoe UI", 8.5f), Margin = new Padding(0, 0, 0, 5) };
        _txtTail = new TextBox { Font = new Font("Consolas", 9.5f), PlaceholderText = @"e.g. \r\n or 0D 0A" };
        _tailWrap = UiMetrics.WrapFlatTextBox(_txtTail);
        _tailWrap.Dock = DockStyle.Top;
        tailStack.Controls.Add(_chkTail, 0, 0);
        tailStack.Controls.Add(_tailWrap, 0, 1);

        htGrid.Controls.Add(headStack, 0, 0);
        htGrid.Controls.Add(tailStack, 1, 0);

        var sendRow = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Margin = new Padding(0) };
        sendRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        sendRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _txtSend = new TextBox
        {
            Font = new Font("Consolas", 10f),
            PlaceholderText = "Type message (Enter sends · ↑/↓ history)...",
            AutoCompleteMode = AutoCompleteMode.Suggest,
            AutoCompleteSource = AutoCompleteSource.CustomSource,
            AutoCompleteCustomSource = _historySource
        };
        _sendWrap = UiMetrics.WrapFlatTextBox(_txtSend, UiMetrics.BtnLgHeight);
        _sendWrap.Padding = new Padding(10, 8, 2, 6);
        _sendWrap.Dock = DockStyle.Fill;
        _sendWrap.Margin = new Padding(0, 0, 10, 0);

        // Compact inline history dropdown trigger inside the flat Send box (zero extra row!)
        _btnSendHistory = new Button
        {
            Text = "▾",
            Dock = DockStyle.Right,
            Width = 26,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f),
            TextAlign = ContentAlignment.MiddleCenter,
            Margin = new Padding(0),
            Cursor = Cursors.Hand,
            TabStop = false
        };
        _btnSendHistory.FlatAppearance.BorderSize = 0;
        _sendWrap.Controls.Add(_btnSendHistory);
        _btnSendHistory.BringToFront();
        _txtSend.BringToFront();

        _historyMenu = new ContextMenuStrip { Font = new Font("Consolas", 9f) };
        _btnSendHistory.Click += (_, _) => ShowSendHistoryMenu();

        _btnSend = UiMetrics.CreateButton("Send", ButtonTier.Large, primary: true);
        sendRow.Controls.Add(_sendWrap, 0, 0);
        sendRow.Controls.Add(_btnSend, 1, 0);

        _wireRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 24,
            ColumnCount = 2,
            Margin = new Padding(0, 10, 0, 0)
        };
        _wireRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _wireRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _lblWirePreview = new Label { Text = "", Dock = DockStyle.Fill, AutoEllipsis = true, Font = new Font("Consolas", 8.5f), Margin = new Padding(0), TextAlign = ContentAlignment.MiddleLeft };
        _lblWireBytes = new Label { Text = "", AutoSize = true, Font = new Font("Consolas", 8.5f), Margin = new Padding(10, 4, 0, 0) };
        _wireRow.Controls.Add(_lblWirePreview, 0, 0);
        _wireRow.Controls.Add(_lblWireBytes, 1, 0);

        sendLayout.Controls.Add(sendTop, 0, 0);
        sendLayout.Controls.Add(htGrid, 0, 1);
        sendLayout.Controls.Add(sendRow, 0, 2);
        sendLayout.Controls.Add(_wireRow, 0, 3);
        _sendCard.Controls.Add(sendLayout);

        // ---- 4. Quick Buttons Card ----
        _macroCard = MakeCard(new Padding(16, 14, 16, 12), new Padding(0));
        var macroStack = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0)
        };
        macroStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var macroHeader = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Margin = new Padding(0, 0, 0, 10) };
        macroHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        macroHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var lblMacro = new Label { Text = "Quick Buttons", AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Margin = new Padding(0) };
        var lblMacroTip = new Label { Text = "Right-click to edit", AutoSize = true, Font = new Font("Segoe UI", 8f), Anchor = AnchorStyles.Right, Margin = new Padding(0, 2, 0, 0) };
        macroHeader.Controls.Add(lblMacro, 0, 0);
        macroHeader.Controls.Add(lblMacroTip, 1, 0);

        _macroGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            Margin = new Padding(0)
        };
        _macroGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _macroGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        macroStack.Controls.Add(macroHeader, 0, 0);
        macroStack.Controls.Add(_macroGrid, 0, 1);
        _macroCard.Controls.Add(macroStack);

        _bodyStack.Controls.Add(_profileRow, 0, 0);
        _bodyStack.Controls.Add(_netCard, 0, 1);
        _bodyStack.Controls.Add(_sendCard, 0, 2);
        _bodyStack.Controls.Add(_macroCard, 0, 3);
        _bodyScroll.Controls.Add(_bodyStack);

        // ---- Last RX Preview Strip ----
        _lastRxStrip = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 48,
            Visible = !_settings.RxLogVisible,
            Cursor = Cursors.Hand
        };
        _lastRxTopBorder = new Panel { Dock = DockStyle.Top, Height = 1 };
        _lastRxBar = new Panel { Dock = DockStyle.Left, Width = 4 };
        _lastRxProgressTrack = new Panel { Dock = DockStyle.Bottom, Height = 3 };
        _lastRxProgress = new Panel { Dock = DockStyle.Left, Width = 0 };
        _lastRxProgressTrack.Controls.Add(_lastRxProgress);

        _lastRxBody = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14, 6, 14, 4), Cursor = Cursors.Hand };
        _lblLastRxMeta = new Label
        {
            Text = "Log hidden — no recent message (click to show log)",
            Dock = DockStyle.Top,
            Height = 16,
            AutoEllipsis = true,
            Font = new Font("Segoe UI", 7.75f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        _lblLastRxPayload = new Label
        {
            Text = string.Empty,
            Dock = DockStyle.Fill,
            AutoEllipsis = true,
            Font = new Font("Consolas", 9f),
            Cursor = Cursors.Hand
        };
        _lastRxBody.Controls.Add(_lblLastRxPayload);
        _lastRxBody.Controls.Add(_lblLastRxMeta);

        _lastRxStrip.Controls.Add(_lastRxBody);
        _lastRxStrip.Controls.Add(_lastRxProgressTrack);
        _lastRxStrip.Controls.Add(_lastRxBar);
        _lastRxStrip.Controls.Add(_lastRxTopBorder);

        _lastRxTip = new ToolTip();
        foreach (Control c in new Control[] { _lastRxStrip, _lastRxBody, _lblLastRxMeta, _lblLastRxPayload, _lastRxBar })
        {
            c.Click += (_, _) =>
            {
                if (_buttonsMode) return; // In Buttons Mode keep receiver line calm; use Full button to switch
                if (!_settings.RxLogVisible)
                {
                    _settings.RxLogVisible = true;
                    _storage.SaveSettings(_settings);
                    ApplyLogVisibilityAndDock(initialLoad: false);
                }
            };
        }

        _lastRxTimer = new System.Windows.Forms.Timer { Interval = 100 };
        _lastRxTimer.Tick += (_, _) =>
        {
            if (_lastRxRemainingTicks > 0)
            {
                _lastRxRemainingTicks--;
                var ratio = Math.Max(0f, (float)_lastRxRemainingTicks / Math.Max(1, _lastRxTotalTicks));
                _lastRxProgress.Width = (int)(_lastRxProgressTrack.ClientSize.Width * ratio);
                if (_lastRxRemainingTicks == 0)
                    ResetLastRxStripToIdle();
            }
        };

        // ---- Status Strip ----
        _statusStrip = new StatusStrip
        {
            SizingGrip = true,
            CanOverflow = false,
            Padding = new Padding(10, 3, 16, 3)
        };
        _statusState = new ToolStripStatusLabel("Ready")
        {
            Spring = true,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _statusCounters = new ToolStripStatusLabel("TX: 0 | RX: 0")
        {
            Margin = new Padding(4, 0, 10, 0),
            ToolTipText = "Packet counters — click to reset to 0"
        };
        _statusCounters.Click += (_, _) =>
        {
            _udp.ResetCounters();
            UpdateCounters();
        };
        _statusVersion = new ToolStripStatusLabel(AppInfo.DisplayVersion)
        {
            IsLink = true,
            Margin = new Padding(0, 0, 8, 0),
            ToolTipText = $"About {AppInfo.ProductName} {AppInfo.DisplayVersion} (click to open)"
        };
        _statusVersion.Click += (_, _) =>
        {
            using var about = new AboutForm();
            about.ShowDialog(this);
        };
        _statusStrip.Items.AddRange([_statusState, _statusCounters, _statusVersion]);

        // Helpful tooltips for all main controls
        _toolTip = UiMetrics.CreateToolTip();
        RegisterToolTips();

        _leftPane.Controls.Add(_bodyScroll);
        _leftPane.Controls.Add(_lastRxStrip);
        _leftPane.Controls.Add(_headerBar);

        Controls.Add(_dockedHost);
        Controls.Add(_leftPane);
        Controls.Add(_statusStrip);

        _heartbeatTimer = new System.Windows.Forms.Timer { Interval = 550 };
        _heartbeatTimer.Tick += (_, _) =>
        {
            if (_rxFlashTicks > 0) _rxFlashTicks--;
            _hbBright = !_hbBright;
            _hbBadge.Invalidate();
        };
        _heartbeatTimer.Start();

        WireEvents();
        RefreshProfileCombo();
        LoadProfileIntoUi();
        ApplyTheme();
        UpdateListenUi();
        // Set calm, balanced initial window size before Shown!
        if (_buttonsMode)
        {
            ApplyButtonsModeLayout(initialLoad: true);
        }
        else
        {
            ApplyLogVisibilityAndDock(initialLoad: true);
            var screenW = Screen.PrimaryScreen?.WorkingArea.Width ?? 1600;
            var initialW = (_settings.RxLogVisible && !_settings.DetachRxWindow)
                ? Math.Min(screenW - 40, CompactWidth + DockedLogWidth)
                : CompactWidth;
            var screenH = Screen.PrimaryScreen?.WorkingArea.Height ?? 900;
            var initialH = _settings.RememberWindowPositions && _settings.MainWindow.Height >= 760
                ? Math.Min(screenH - 40, _settings.MainWindow.Height)
                : Math.Min(screenH - 40, DefaultHeight);
            Size = new Size(initialW, initialH);
        }

        Shown += (_, _) =>
        {
            _isReady = true;
            ThemeManager.ApplyWindowChrome(this);

            if (_buttonsMode)
            {
                var bw = _settings.ButtonsWindow;
                if (_settings.RememberWindowPositions && bw.X >= 0 && bw.Y >= 0 &&
                    Screen.AllScreens.Any(s => s.WorkingArea.Contains(bw.X + 40, bw.Y + 20)))
                {
                    Location = new Point(bw.X, bw.Y);
                }
            }
            else
            {
                if (_settings.RememberWindowPositions && _settings.MainWindow.X >= 0 && _settings.MainWindow.Y >= 0 &&
                    Screen.AllScreens.Any(s => s.WorkingArea.Contains(_settings.MainWindow.X + 40, _settings.MainWindow.Y + 20)))
                {
                    Location = new Point(_settings.MainWindow.X, _settings.MainWindow.Y);
                }

                if (_settings.RxLogVisible && _settings.DetachRxWindow)
                {
                    if (_settings.RxWindow.X < 0 || _settings.RxWindow.Y < 0)
                    {
                        _rxLogForm.Height = Height;
                        _rxLogForm.Location = new Point(Right, Top);
                    }
                    _rxLogForm.Show(this);
                    ThemeManager.ApplyWindowChrome(_rxLogForm);
                }
            }

            if (_settings.AutoStartListening)
            {
                if (_udp.StartListening(_activeProfile.RxPort, _activeProfile.ReuseAddress))
                    SetStatus($"Listening on UDP port {_activeProfile.RxPort}");
            }
            UpdateListenUi();
        };
    }

    private DeviceProfile ResolveInitialProfile(string? profileOverride)
    {
        if (!string.IsNullOrWhiteSpace(profileOverride))
        {
            var match = _profiles.FirstOrDefault(p =>
                p.Id.Equals(profileOverride, StringComparison.OrdinalIgnoreCase) ||
                p.Name.Equals(profileOverride, StringComparison.OrdinalIgnoreCase));
            if (match is not null) return match;
        }
        return _profiles.FirstOrDefault(p => p.Id == _settings.LastProfileId) ?? _profiles[0];
    }

    protected override void WndProc(ref Message m)
    {
        WindowSnapHelper.HandleMoving(this, ref m, _rxLogForm);
        base.WndProc(ref m);
    }

    private void SafeUi(Action action)
    {
        if (IsDisposed || Disposing) return;
        if (InvokeRequired)
        {
            if (!IsHandleCreated) return;
            try { BeginInvoke(action); } catch (InvalidOperationException) { }
        }
        else
        {
            action();
        }
    }

    private static Panel MakeCard(Padding innerPad, Padding outerMargin)
    {
        var p = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = innerPad,
            Margin = outerMargin
        };
        typeof(Control).InvokeMember(
            "DoubleBuffered",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.SetProperty,
            null, p, [true]);
        p.Paint += (_, e) =>
        {
            using var pen = new Pen(Color.FromArgb(145, ThemeManager.Tokens.Border), 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
        };
        return p;
    }

    private void RegisterToolTips()
    {
        UiMetrics.SetTip(_toolTip, _hbBadge, "Receiver heartbeat indicator.\nPulses while listening for incoming UDP packets and flashes brighter on each received packet.");
        UiMetrics.SetTip(_toolTip, _btnButtonsMode, "Switch to compact Buttons Mode (quick buttons + short receiver line only).\nTip: launch directly with: UDP2ool.exe --buttons");
        UiMetrics.SetTip(_toolTip, _btnToggleLog, "Show or hide the incoming/outgoing packet log.\nRemembers whether the log is docked or detached.\nWhen hidden, the Last RX strip appears at the bottom.");
        UiMetrics.SetTip(_toolTip, _btnOptions, "Open Options & Settings.\nConfigure themes, sound/popup alerts, quick buttons, RX match rules, profiles, and sanitized JSON.");

        UiMetrics.SetTip(_toolTip, _profileWrap, "Switch between saved device profiles (stored as sanitized JSON files in profiles\\ beside UDP2ool.exe).");
        UiMetrics.SetTip(_toolTip, _btnQuickSave, "Save the current target, ports, head/tail, buttons, and rules to the active profile JSON file.");
        UiMetrics.SetTip(_toolTip, _btnManageProfiles, "Open Profiles & JSON management (create, rename, duplicate, delete, export, or import profiles).");

        UiMetrics.SetTip(_toolTip, _btnModeIp, "Send UDP packets to a specific IPv4 address.");
        UiMetrics.SetTip(_toolTip, _btnModeBcast, "Broadcast to 255.255.255.255 (all devices on the local network segment).");
        UiMetrics.SetTip(_toolTip, _btnModeSubnet, "Broadcast to the directed subnet broadcast address of a detected local network adapter.");
        UiMetrics.SetTip(_toolTip, _targetIpTextWrap, "Destination IPv4 address (e.g., 127.0.0.1 for local testing or 192.168.1.50 for a device).");
        UiMetrics.SetTip(_toolTip, _subnetComboWrap, "Select a directed subnet broadcast address detected from your active IPv4 network adapters.");
        UiMetrics.SetTip(_toolTip, _broadcastFixedWrap, "Global broadcast sends packets to every device listening on this port on the local network.");

        UiMetrics.SetTip(_toolTip, _txPortWrap, "UDP destination port (and listening port when 'Use separate RX port' is unchecked). Valid range: 1–65535.");
        UiMetrics.SetTip(_toolTip, _rxPortWrap, "Local UDP port to listen on for incoming packets when using separate TX and RX ports. Valid range: 1–65535.");
        UiMetrics.SetTip(_toolTip, _chkSeparateRx, "Unchecked: sends and listens on the same port.\nChecked: lets you pick independent TX and RX ports.");
        UiMetrics.SetTip(_toolTip, _btnListen, "Start or stop the background UDP receiver on the active RX port.");

        UiMetrics.SetTip(_toolTip, _btnFmtText, "Interpret message, Head, and Tail as UTF-8 text with escape sequences: \\r, \\n, \\t, \\0, \\\\, and \\xNN.");
        UiMetrics.SetTip(_toolTip, _btnFmtHex, "Interpret message, Head, and Tail as raw hexadecimal bytes (e.g., AA 55 01 FF). Spaces, commas, and 0x prefixes are allowed.");
        UiMetrics.SetTip(_toolTip, _chkHead, "Automatically prepend the Head text/bytes in front of every sent message.");
        UiMetrics.SetTip(_toolTip, _headWrap, "Prefix added before the message payload (uses the active Text/Esc or HEX format).");
        UiMetrics.SetTip(_toolTip, _chkTail, "Automatically append the Tail text/bytes to the end of every sent message (e.g., \\r\\n or 0D 0A).");
        UiMetrics.SetTip(_toolTip, _tailWrap, "Suffix added after the message payload (uses the active Text/Esc or HEX format).");
        UiMetrics.SetTip(_toolTip, _sendWrap, "Message payload to transmit.\n• Press Enter to send\n• Press ↑ / ↓ to step through recent sent history\n• Start typing for autocomplete suggestions");
        UiMetrics.SetTip(_toolTip, _btnSendHistory, "Open recent send history for this profile (saved in the profile JSON).");
        UiMetrics.SetTip(_toolTip, _btnSend, "Transmit the assembled packet (Head + Message + Tail) to the active target IP and TX port.");
        UiMetrics.SetTip(_toolTip, _lblWirePreview, "Live preview of the exact bytes that will be transmitted on the wire.");
        UiMetrics.SetTip(_toolTip, _lblWireBytes, "Total size in bytes of the assembled wire packet.");
    }

    private void WireEvents()
    {
        ThemeManager.ThemeChanged += (_, _) =>
        {
            if (IsDisposed) return;
            ApplyTheme();
            _rxLogControl.ApplyTheme();
            _rxLogForm.ApplyTheme();
        };

        _udp.PacketReceived += OnUdpPacketReceived;
        _udp.ListenerError += (_, msg) => SafeUi(() => SetStatus(msg));
        _udp.StateChanged += (_, _) => SafeUi(UpdateListenUi);

        _btnButtonsMode.Click += (_, _) => ToggleButtonsMode();

        _btnToggleLog.Click += (_, _) =>
        {
            _settings.RxLogVisible = !_settings.RxLogVisible;
            _storage.SaveSettings(_settings);
            ApplyLogVisibilityAndDock(initialLoad: false);
        };

        _btnOptions.Click += (_, _) => OpenOptions(0);
        _btnManageProfiles.Click += (_, _) => OpenOptions(4);
        _btnQuickSave.Click += (_, _) => SaveCurrentProfile(showFeedback: true);

        _cmbProfiles.SelectedIndexChanged += (_, _) =>
        {
            if (_suppressEvents) return;
            var idx = _cmbProfiles.SelectedIndex;
            if (idx < 0 || idx >= _profiles.Count) return;

            SaveCurrentProfile(showFeedback: false);
            _activeProfile = _profiles[idx];
            _settings.LastProfileId = _activeProfile.Id;
            _storage.SaveSettings(_settings);
            LoadProfileIntoUi();
            if (_udp.IsListening)
                _udp.StartListening(_activeProfile.RxPort, _activeProfile.ReuseAddress);
            SetStatus($"Loaded profile '{_activeProfile.Name}'");
        };

        _btnModeIp.Click += (_, _) => SetTargetMode(TargetMode.SpecificIp);
        _btnModeBcast.Click += (_, _) => SetTargetMode(TargetMode.GlobalBroadcast);
        _btnModeSubnet.Click += (_, _) => SetTargetMode(TargetMode.SubnetBroadcast);

        _txtTargetIp.TextChanged += (_, _) =>
        {
            if (_suppressEvents) return;
            if (_activeProfile.TargetMode == TargetMode.SpecificIp)
                _activeProfile.TargetIp = _txtTargetIp.Text.Trim();
        };

        _cmbSubnetIp.SelectedIndexChanged += (_, _) =>
        {
            if (_suppressEvents) return;
            if (_activeProfile.TargetMode == TargetMode.SubnetBroadcast && _cmbSubnetIp.SelectedItem is string s)
                _activeProfile.TargetIp = s;
        };

        _numTxPort.ValueChanged += (_, _) =>
        {
            if (_suppressEvents) return;
            _activeProfile.TxPort = (int)_numTxPort.Value;
            if (_activeProfile.LinkPorts)
            {
                _suppressEvents = true;
                _numRxPort.Value = _numTxPort.Value;
                _activeProfile.RxPort = _activeProfile.TxPort;
                _suppressEvents = false;
                RestartListenerIfRunning();
            }
            UpdateListenUi();
        };

        _numRxPort.ValueChanged += (_, _) =>
        {
            if (_suppressEvents) return;
            _activeProfile.RxPort = (int)_numRxPort.Value;
            RestartListenerIfRunning();
            UpdateListenUi();
        };

        _chkSeparateRx.CheckedChanged += (_, _) =>
        {
            if (_suppressEvents) return;
            _activeProfile.LinkPorts = !_chkSeparateRx.Checked;
            if (_activeProfile.LinkPorts)
            {
                _suppressEvents = true;
                _activeProfile.RxPort = _activeProfile.TxPort;
                _numRxPort.Value = _activeProfile.RxPort;
                _suppressEvents = false;
                RestartListenerIfRunning();
            }
            UpdatePortFieldsVisibility();
            UpdateListenUi();
        };

        _btnListen.Click += (_, _) =>
        {
            if (_udp.IsListening)
            {
                _udp.StopListening();
                SetStatus("Listener stopped");
            }
            else
            {
                if (_udp.StartListening(_activeProfile.RxPort, _activeProfile.ReuseAddress))
                    SetStatus($"Listening on UDP port {_activeProfile.RxPort}");
            }
        };

        _btnFmtText.Click += (_, _) => SetTxFormat(PayloadFormat.TextEscaped);
        _btnFmtHex.Click += (_, _) => SetTxFormat(PayloadFormat.Hex);

        _chkHead.CheckedChanged += (_, _) => { SyncSendFields(); UpdateWirePreview(); };
        _chkTail.CheckedChanged += (_, _) => { SyncSendFields(); UpdateWirePreview(); };
        _txtHead.TextChanged += (_, _) => { SyncSendFields(); UpdateWirePreview(); };
        _txtTail.TextChanged += (_, _) => { SyncSendFields(); UpdateWirePreview(); };
        _txtSend.TextChanged += (_, _) => { SyncSendFields(); UpdateWirePreview(); };

        _txtSend.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await SendMainMessageAsync();
            }
            else if (e.KeyCode == Keys.Up)
            {
                if (_activeProfile.SendHistory.Count == 0) return;
                if (_historyIndex == -1) _historyDraft = _txtSend.Text;
                if (_historyIndex < _activeProfile.SendHistory.Count - 1)
                {
                    _historyIndex++;
                    ApplyHistorySelection(_activeProfile.SendHistory[_historyIndex]);
                }
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Down)
            {
                if (_historyIndex == -1) return;
                _historyIndex--;
                ApplyHistorySelection(_historyIndex == -1 ? _historyDraft : _activeProfile.SendHistory[_historyIndex]);
                e.SuppressKeyPress = true;
            }
        };
        _btnSend.Click += async (_, _) => await SendMainMessageAsync();

        _rxLogForm.VisibleChanged += (_, _) =>
        {
            if (!_isReady) return;
            if (_settings.DetachRxWindow && !_rxLogForm.Visible && _settings.RxLogVisible)
            {
                _settings.RxLogVisible = false;
                _storage.SaveSettings(_settings);
                _lastRxStrip.Visible = true;
                UpdateLogButtonLabel();
            }
        };
    }

    private void PaintStatusPill(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var t = ThemeManager.Tokens;

        var bg = _udp.IsListening ? t.Ok : t.ErrBg;
        var fg = _udp.IsListening ? t.OkText : t.Err;
        var text = _udp.IsListening ? $"Listening :{_udp.ListeningPort}" : "Stopped";

        using var font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
        var textSize = TextRenderer.MeasureText(text, font);
        var desiredW = Math.Max(108, 12 + 10 + 9 + textSize.Width + 14);
        if (_hbBadge.Width != desiredW)
            _hbBadge.Width = desiredW;

        var rect = new Rectangle(0, 0, _hbBadge.Width - 1, _hbBadge.Height - 1);
        using (var bgBrush = new SolidBrush(bg))
            g.FillRectangle(bgBrush, rect);

        Color dotColor;
        if (!_udp.IsListening) dotColor = t.Err;
        else if (_rxFlashTicks > 0) dotColor = t.HeartbeatPulse;
        else dotColor = _hbBright ? t.OkText : Color.FromArgb(145, t.OkText);

        var dotY = (_hbBadge.Height - 9) / 2;
        using (var dotBrush = new SolidBrush(dotColor))
            g.FillEllipse(dotBrush, 12, dotY, 9, 9);

        var textRect = new Rectangle(29, 0, _hbBadge.Width - 36, _hbBadge.Height);
        TextRenderer.DrawText(g, text, font, textRect, fg, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine);
    }

    private void OpenOptions(int tabIndex)
    {
        SaveCurrentProfile(showFeedback: false);
        using var dlg = new OptionsForm(_storage, _settings, _profiles, _activeProfile, _alerts, () =>
        {
            _rxLogControl.SyncQuickSettings();
            RebuildMacroButtons();
            ApplyTheme();
        }, tabIndex);

        dlg.ShowDialog(this);
        if (dlg.ActiveProfileChanged)
        {
            _activeProfile = dlg.ActiveProfile;
            _settings.LastProfileId = _activeProfile.Id;
        }

        RefreshProfileCombo();
        LoadProfileIntoUi();
        _rxLogControl.SyncQuickSettings();
        _storage.SaveSettings(_settings);
        if (_udp.IsListening && _udp.ListeningPort != _activeProfile.RxPort)
            _udp.StartListening(_activeProfile.RxPort, _activeProfile.ReuseAddress);
        ApplyTheme();
    }

    private void RefreshProfileCombo()
    {
        _suppressEvents = true;
        _cmbProfiles.Items.Clear();
        var sel = 0;
        for (var i = 0; i < _profiles.Count; i++)
        {
            _cmbProfiles.Items.Add(_profiles[i].Name);
            if (_profiles[i].Id == _activeProfile.Id) sel = i;
        }
        if (_cmbProfiles.Items.Count > 0) _cmbProfiles.SelectedIndex = sel;
        _suppressEvents = false;
    }

    private void LoadProfileIntoUi()
    {
        _suppressEvents = true;

        _txtTargetIp.Text = _activeProfile.TargetIp;
        PopulateSubnetDropdown();
        _numTxPort.Value = Math.Clamp(_activeProfile.TxPort, 1, 65535);
        _numRxPort.Value = Math.Clamp(_activeProfile.RxPort, 1, 65535);
        _chkSeparateRx.Checked = !_activeProfile.LinkPorts;

        _chkHead.Checked = _activeProfile.HeadEnabled;
        _txtHead.Text = _activeProfile.HeadText;
        _chkTail.Checked = _activeProfile.TailEnabled;
        _txtTail.Text = _activeProfile.TailText;
        _txtSend.Text = _activeProfile.LastSendText;
        _historyIndex = -1;
        _historyDraft = _activeProfile.LastSendText;
        RefreshSendHistorySuggestions();

        _suppressEvents = false;

        UpdateTargetModeVisibility();
        UpdatePortFieldsVisibility();
        UpdateModeButtons();
        UpdateFormatButtons();
        UpdateWirePreview();
        RebuildMacroButtons();
    }

    private void PopulateSubnetDropdown()
    {
        _cmbSubnetIp.Items.Clear();
        var bcasts = UdpEngine.GetBroadcastTargets();
        foreach (var (_, addr) in bcasts)
            _cmbSubnetIp.Items.Add(addr);

        var idx = _cmbSubnetIp.Items.IndexOf(_activeProfile.TargetIp);
        if (idx >= 0) _cmbSubnetIp.SelectedIndex = idx;
        else if (_cmbSubnetIp.Items.Count > 0) _cmbSubnetIp.SelectedIndex = 0;
    }

    private string GetActiveTargetIp() => _activeProfile.TargetMode switch
    {
        TargetMode.GlobalBroadcast => "255.255.255.255",
        TargetMode.SubnetBroadcast => _cmbSubnetIp.SelectedItem?.ToString() ?? "255.255.255.255",
        _ => _txtTargetIp.Text.Trim()
    };

    private void SetTargetMode(TargetMode mode)
    {
        _activeProfile.TargetMode = mode;
        _suppressEvents = true;
        if (mode == TargetMode.GlobalBroadcast)
        {
            _activeProfile.TargetIp = "255.255.255.255";
        }
        else if (mode == TargetMode.SubnetBroadcast)
        {
            PopulateSubnetDropdown();
            if (_cmbSubnetIp.Items.Count > 1) _cmbSubnetIp.SelectedIndex = 1;
            _activeProfile.TargetIp = _cmbSubnetIp.SelectedItem?.ToString() ?? "255.255.255.255";
        }
        else
        {
            if (_activeProfile.TargetIp == "255.255.255.255")
                _activeProfile.TargetIp = "127.0.0.1";
            _txtTargetIp.Text = _activeProfile.TargetIp;
        }
        _suppressEvents = false;
        UpdateTargetModeVisibility();
        UpdateModeButtons();
    }

    private void UpdateTargetModeVisibility()
    {
        _targetIpTextWrap.Visible = _activeProfile.TargetMode == TargetMode.SpecificIp;
        _subnetComboWrap.Visible = _activeProfile.TargetMode == TargetMode.SubnetBroadcast;
        _broadcastFixedWrap.Visible = _activeProfile.TargetMode == TargetMode.GlobalBroadcast;
    }

    private void UpdatePortFieldsVisibility()
    {
        var separate = !_activeProfile.LinkPorts;

        _netCard.SuspendLayout();
        _netFields.SuspendLayout();

        _lblTxPortHeader.Text = separate ? "TX Port" : "Port";
        _netFields.ColumnStyles[2].SizeType = SizeType.Absolute;

        if (separate)
        {
            // Expand column before showing control so it never flashes at 0px width
            _netFields.ColumnStyles[2].Width = 124;
            _rxPortStack.Visible = true;
        }
        else
        {
            // Hide control before collapsing column so it never leaves a vertical residue
            _rxPortStack.Visible = false;
            _netFields.ColumnStyles[2].Width = 0;
        }

        _netFields.ResumeLayout(performLayout: true);
        _netCard.ResumeLayout(performLayout: true);

        // Force synchronous full repaint of native child HWNDs inside the card
        _netCard.Invalidate(invalidateChildren: true);
        _netCard.Update();
    }

    private void SetTxFormat(PayloadFormat fmt)
    {
        _activeProfile.TxFormat = fmt;
        UpdateFormatButtons();
        UpdateWirePreview();
    }

    private void SyncSendFields()
    {
        if (_suppressEvents) return;
        _activeProfile.HeadEnabled = _chkHead.Checked;
        _activeProfile.HeadText = _txtHead.Text;
        _activeProfile.TailEnabled = _chkTail.Checked;
        _activeProfile.TailText = _txtTail.Text;
        _activeProfile.LastSendText = _txtSend.Text;
    }

    private void UpdateWirePreview()
    {
        _headWrap.Enabled = _chkHead.Checked;
        _tailWrap.Enabled = _chkTail.Checked;
        _headWrap.BackColor = _chkHead.Checked ? ThemeManager.Tokens.InputBg : ThemeManager.Tokens.WindowBg;
        _tailWrap.BackColor = _chkTail.Checked ? ThemeManager.Tokens.InputBg : ThemeManager.Tokens.WindowBg;
        _txtHead.BackColor = _headWrap.BackColor;
        _txtTail.BackColor = _tailWrap.BackColor;

        var (bytes, err) = PayloadCodec.BuildWirePacket(
            _txtSend.Text,
            _activeProfile.TxFormat,
            useHeadTail: true,
            _chkHead.Checked,
            _txtHead.Text,
            _chkTail.Checked,
            _txtTail.Text);

        if (err is not null)
        {
            _lblWirePreview.Text = $"⚠ {err}";
            _lblWirePreview.ForeColor = ThemeManager.Tokens.Err;
            _lblWireBytes.Text = "--";
            return;
        }

        _lblWirePreview.ForeColor = ThemeManager.Tokens.MutedText;
        if (bytes.Length == 0)
        {
            _lblWirePreview.Text = string.Empty;
            _lblWireBytes.Text = "0 B";
        }
        else if (_activeProfile.TxFormat == PayloadFormat.Hex)
        {
            _lblWirePreview.Text = $"HEX:  {PayloadCodec.ToHex(bytes)}";
            _lblWireBytes.Text = $"{bytes.Length} B";
        }
        else
        {
            _lblWirePreview.Text = $"Wire: {PayloadCodec.ToDisplayText(bytes)}";
            _lblWireBytes.Text = $"{bytes.Length} B";
        }
    }

    private async Task SendMainMessageAsync()
    {
        var (bytes, err) = PayloadCodec.BuildWirePacket(
            _txtSend.Text,
            _activeProfile.TxFormat,
            useHeadTail: true,
            _chkHead.Checked,
            _txtHead.Text,
            _chkTail.Checked,
            _txtTail.Text);

        if (err is not null)
        {
            SetStatus($"Send blocked: {err}");
            return;
        }

        await TransmitAsync(GetActiveTargetIp(), (int)_numTxPort.Value, bytes);
        RecordSendHistory(_txtSend.Text);
    }

    private void RecordSendHistory(string text)
    {
        if (string.IsNullOrEmpty(text)) return;

        var list = _activeProfile.SendHistory;
        list.RemoveAll(x => string.Equals(x, text, StringComparison.Ordinal));
        list.Insert(0, text);
        if (list.Count > 30)
            list.RemoveRange(30, list.Count - 30);

        _historyIndex = -1;
        _historyDraft = text;
        RefreshSendHistorySuggestions();
    }

    private void RefreshSendHistorySuggestions()
    {
        _historySource.Clear();
        if (_activeProfile.SendHistory.Count > 0)
            _historySource.AddRange(_activeProfile.SendHistory.ToArray());
    }

    private void ApplyHistorySelection(string text)
    {
        _suppressEvents = true;
        _txtSend.Text = text;
        _txtSend.SelectionStart = text.Length;
        _txtSend.SelectionLength = 0;
        _activeProfile.LastSendText = text;
        _suppressEvents = false;
        UpdateWirePreview();
    }

    private void ShowSendHistoryMenu()
    {
        var t = ThemeManager.Tokens;
        _historyMenu.Items.Clear();
        _historyMenu.BackColor = t.PanelBg;
        _historyMenu.ForeColor = t.Text;

        if (_activeProfile.SendHistory.Count == 0)
        {
            var empty = new ToolStripMenuItem("(No send history yet)") { Enabled = false };
            _historyMenu.Items.Add(empty);
        }
        else
        {
            foreach (var entry in _activeProfile.SendHistory)
            {
                var captured = entry;
                var label = captured.Length > 48 ? captured[..48] + "…" : captured;
                var item = new ToolStripMenuItem(label)
                {
                    ToolTipText = captured,
                    ForeColor = t.Text,
                    BackColor = t.PanelBg
                };
                item.Click += (_, _) =>
                {
                    _historyIndex = _activeProfile.SendHistory.IndexOf(captured);
                    ApplyHistorySelection(captured);
                    _txtSend.Focus();
                };
                _historyMenu.Items.Add(item);
            }

            _historyMenu.Items.Add(new ToolStripSeparator());
            var clearItem = new ToolStripMenuItem("Clear History")
            {
                ForeColor = t.Err,
                BackColor = t.PanelBg
            };
            clearItem.Click += (_, _) =>
            {
                _activeProfile.SendHistory.Clear();
                _historyIndex = -1;
                _historyDraft = string.Empty;
                RefreshSendHistorySuggestions();
                SaveCurrentProfile(showFeedback: false);
                SetStatus("Send history cleared");
            };
            _historyMenu.Items.Add(clearItem);
        }

        _historyMenu.Show(_sendWrap, new Point(0, _sendWrap.Height + 2));
    }

    private async Task SendMacroAsync(MacroButton btn)
    {
        var (bytes, err) = PayloadCodec.BuildWirePacket(
            btn.Payload,
            btn.Format,
            btn.UseHeadTail,
            _activeProfile.HeadEnabled,
            _activeProfile.HeadText,
            _activeProfile.TailEnabled,
            _activeProfile.TailText);

        if (err is not null)
        {
            SetStatus($"Button '{btn.Label}' error: {err}");
            return;
        }

        var ip = btn.UseGlobalTarget ? GetActiveTargetIp() : btn.TargetIp;
        var port = btn.UseGlobalTarget ? (int)_numTxPort.Value : btn.TargetPort;
        await TransmitAsync(ip, port, bytes);
    }

    private async Task TransmitAsync(string targetIp, int targetPort, byte[] payload)
    {
        var (ok, err) = await _udp.SendAsync(targetIp, targetPort, payload);
        if (!ok)
        {
            SetStatus($"TX error: {err}");
            return;
        }

        _rxLogControl.AddEntry(new PacketEntry
        {
            Timestamp = DateTime.Now,
            Direction = PacketDirection.Tx,
            Endpoint = $"{targetIp}:{targetPort}",
            RawBytes = payload,
            TextDisplay = PayloadCodec.ToDisplayText(payload),
            HexDisplay = PayloadCodec.ToHex(payload)
        });

        UpdateCounters();
        SetStatus($"Sent {payload.Length} B → {targetIp}:{targetPort}");
    }

    private void OnUdpPacketReceived(object? sender, UdpPacketEventArgs e)
    {
        var textDisplay = PayloadCodec.ToDisplayText(e.Data);
        var hexDisplay = PayloadCodec.ToHex(e.Data);
        var matched = RuleMatcher.FindFirstMatch(_activeProfile.Rules, e.Data, textDisplay);

        var entry = new PacketEntry
        {
            Timestamp = e.Timestamp,
            Direction = PacketDirection.Rx,
            Endpoint = $"{e.RemoteEndPoint.Address}:{e.RemoteEndPoint.Port}",
            RawBytes = e.Data,
            TextDisplay = textDisplay,
            HexDisplay = hexDisplay,
            MatchedRuleName = matched?.Name ?? string.Empty,
            HighlightKey = matched?.HighlightKey ?? "none"
        };

        if (matched is not null)
        {
            if (matched.PlaySound)
                _alerts.PlaySound(string.IsNullOrWhiteSpace(matched.CustomWavPath) ? _settings.DefaultSoundPath : matched.CustomWavPath);

            if (matched.ShowPopup)
                _alerts.ShowToast(this, $"Rule: {matched.Name}", $"{entry.Endpoint} → {textDisplay}", matched.HighlightKey, _settings.PopupAutoCloseSeconds);

            if (matched.AutoReply && !string.IsNullOrEmpty(matched.AutoReplyPayload))
            {
                var (replyBytes, rErr) = PayloadCodec.Parse(matched.AutoReplyPayload, matched.AutoReplyFormat);
                if (rErr is null)
                    _ = TransmitAsync(e.RemoteEndPoint.Address.ToString(), e.RemoteEndPoint.Port, replyBytes);
            }
        }
        else
        {
            if (_settings.SoundOnReceive)
                _alerts.PlaySound(_settings.DefaultSoundPath);
            if (_settings.PopupOnReceive)
                _alerts.ShowToast(this, "UDP Message Received", $"{entry.Endpoint} → {textDisplay}", "accent", _settings.PopupAutoCloseSeconds);
        }

        SafeUi(() =>
        {
            _rxFlashTicks = 2;
            _hbBadge.Invalidate();
            _rxLogControl.AddEntry(entry);
            UpdateCounters();
            if (!_settings.IgnoreEmptyPackets || entry.RawBytes.Length > 0)
                UpdateLastRxStrip(entry);
        });
    }

    private void RebuildMacroButtons()
    {
        _macroGrid.SuspendLayout();
        _macroGrid.Controls.Clear();
        _macroGrid.RowStyles.Clear();

        var t = ThemeManager.Tokens;
        var totalItems = _activeProfile.Buttons.Count + 1;
        var rows = (int)Math.Ceiling(totalItems / 2.0);
        _macroGrid.RowCount = Math.Max(1, rows);

        for (var r = 0; r < rows; r++)
            _macroGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var index = 0;
        foreach (var macro in _activeProfile.Buttons)
        {
            var captured = macro;
            var col = index % 2;
            var row = index / 2;

            var tile = new Panel
            {
                Dock = DockStyle.Fill,
                Height = UiMetrics.MacroTileHeight,
                Margin = new Padding(col == 0 ? 0 : 4, 0, col == 0 ? 4 : 0, 8),
                BackColor = t.WindowBg,
                Cursor = Cursors.Hand
            };

            var bar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 4,
                BackColor = ThemeManager.GetSemanticColor(macro.ColorKey)
            };

            var textStack = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(12, 8, 10, 6),
                Margin = new Padding(0),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            textStack.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
            textStack.RowStyles.Add(new RowStyle(SizeType.Percent, 45));

            var lblName = new Label
            {
                Text = macro.Label,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                ForeColor = t.Text,
                AutoEllipsis = true,
                TextAlign = ContentAlignment.BottomLeft,
                Margin = new Padding(0),
                Cursor = Cursors.Hand
            };

            var subText = macro.UseGlobalTarget
                ? (macro.Format == PayloadFormat.Hex ? "HEX · Global" : "Global target")
                : $"→ {macro.TargetIp}:{macro.TargetPort}";
            var lblSub = new Label
            {
                Text = subText,
                Dock = DockStyle.Fill,
                Font = new Font("Consolas", 7.75f),
                ForeColor = t.MutedText,
                AutoEllipsis = true,
                TextAlign = ContentAlignment.TopLeft,
                Margin = new Padding(0),
                Cursor = Cursors.Hand
            };

            textStack.Controls.Add(lblName, 0, 0);
            textStack.Controls.Add(lblSub, 0, 1);

            var ctx = new ContextMenuStrip();
            ctx.Items.Add("Edit Button...", null, (_, _) =>
            {
                using var dlg = new ButtonEditDialog(captured, GetActiveTargetIp(), _activeProfile.TxPort);
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    var idx = _activeProfile.Buttons.IndexOf(captured);
                    if (idx >= 0) _activeProfile.Buttons[idx] = dlg.ResultButton;
                    SaveCurrentProfile(showFeedback: false);
                    RebuildMacroButtons();
                    if (_buttonsMode) FitButtonsModeHeight();
                }
            });
            ctx.Items.Add("Delete Button", null, (_, _) =>
            {
                _activeProfile.Buttons.Remove(captured);
                SaveCurrentProfile(showFeedback: false);
                RebuildMacroButtons();
                if (_buttonsMode) FitButtonsModeHeight();
            });

            async void Trigger(object? s, EventArgs e) => await SendMacroAsync(captured);
            var destDesc = macro.UseGlobalTarget ? "Global target" : $"{macro.TargetIp}:{macro.TargetPort}";
            var fmtDesc = macro.Format == PayloadFormat.Hex ? "HEX" : "Text / Esc";
            var btnTip = $"{macro.Label}\nPayload ({fmtDesc}): {macro.Payload}\nTarget: {destDesc}\nHead/Tail: {(macro.UseHeadTail ? "Attached" : "Ignored")}\n\nClick to send · Right-click to edit or delete";
            foreach (Control c in new Control[] { tile, textStack, lblName, lblSub, bar })
            {
                c.ContextMenuStrip = ctx;
                c.Click += Trigger;
                c.MouseEnter += (_, _) => tile.BackColor = t.OkSoft;
                c.MouseLeave += (_, _) => tile.BackColor = t.WindowBg;
                _toolTip.SetToolTip(c, btnTip);
            }

            tile.Controls.Add(textStack);
            tile.Controls.Add(bar);
            _macroGrid.Controls.Add(tile, col, row);
            index++;
        }

        var addCol = index % 2;
        var addRow = index / 2;
        var addBtn = new Button
        {
            Text = "+ Add Button",
            Dock = DockStyle.Fill,
            Height = UiMetrics.MacroTileHeight,
            Margin = new Padding(addCol == 0 ? 0 : 4, 0, addCol == 0 ? 4 : 0, 8),
            Font = new Font("Segoe UI", 9f)
        };
        ThemeManager.StyleSecondaryButton(addBtn);
        UiMetrics.SetTip(_toolTip, addBtn, "Create a new programmable UDP quick button for this profile.");
        addBtn.Click += (_, _) =>
        {
            using var dlg = new ButtonEditDialog(new MacroButton(), GetActiveTargetIp(), _activeProfile.TxPort);
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                _activeProfile.Buttons.Add(dlg.ResultButton);
                SaveCurrentProfile(showFeedback: false);
                RebuildMacroButtons();
                if (_buttonsMode) FitButtonsModeHeight();
            }
        };
        _macroGrid.Controls.Add(addBtn, addCol, addRow);
        _macroGrid.ResumeLayout();
    }

    private void ToggleButtonsMode()
    {
        if (!_buttonsMode && WindowState == FormWindowState.Normal)
            _savedMainBounds = Bounds;
        else if (_buttonsMode && WindowState == FormWindowState.Normal)
            _settings.ButtonsWindow = new WindowPlacement { X = Left, Y = Top, Width = Width, Height = Height };

        _buttonsMode = !_buttonsMode;
        ApplyButtonsModeLayout(initialLoad: false);
    }

    private void ApplyButtonsModeLayout(bool initialLoad)
    {
        _headerBar.SuspendLayout();
        _bodyStack.SuspendLayout();

        if (_buttonsMode)
        {
            _dockedHost.Visible = false;
            _rxLogForm.Hide();
            _profileRow.Visible = false;
            _netCard.Visible = false;
            _sendCard.Visible = false;
            _statusStrip.Visible = false;
            _btnToggleLog.Visible = false;
            _btnOptions.Visible = false;

            _lblButtonsProfile.Text = _activeProfile.Name;
            _lblButtonsProfile.Visible = true;
            _btnButtonsMode.Text = "Full";
            _btnButtonsMode.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
            _btnButtonsMode.Size = new Size(64, UiMetrics.BtnSmHeight);
            _btnButtonsMode.Margin = new Padding(0);
            UiMetrics.SetTip(_toolTip, _btnButtonsMode, "Switch back to the full UDP 2ool main window.");

            _leftPane.Dock = DockStyle.Fill;
            _headerBar.Height = 54;
            _headerBar.Padding = new Padding(12, 10, 12, 10);
            _bodyScroll.Padding = new Padding(12, 10, 12, 10);
            _lastRxStrip.Visible = true;
            ResetLastRxStripTextIfIdle();

            _headerBar.ResumeLayout(true);
            _bodyStack.ResumeLayout(true);

            Text = $"{AppInfo.ProductName} — {_activeProfile.Name}";
            MinimumSize = new Size(340, 220);
            FitButtonsModeHeight();
            if (_settings.RememberWindowPositions && !initialLoad && _settings.ButtonsWindow.X >= 0 && _settings.ButtonsWindow.Y >= 0)
            {
                Location = new Point(_settings.ButtonsWindow.X, _settings.ButtonsWindow.Y);
            }
        }
        else
        {
            _profileRow.Visible = true;
            _netCard.Visible = true;
            _sendCard.Visible = true;
            _statusStrip.Visible = true;
            _btnToggleLog.Visible = true;
            _btnOptions.Visible = true;

            _lblButtonsProfile.Visible = false;
            _btnButtonsMode.Text = "⊞";
            _btnButtonsMode.Font = new Font("Segoe UI Symbol", 11f);
            _btnButtonsMode.Size = new Size(40, UiMetrics.BtnMdHeight);
            _btnButtonsMode.Margin = new Padding(0, 0, 8, 0);
            UiMetrics.SetTip(_toolTip, _btnButtonsMode, "Switch to compact Buttons Mode (quick buttons + short receiver line only).\nTip: launch directly with: UDP2ool.exe --buttons");

            _leftPane.Dock = DockStyle.Left;
            _leftPane.Width = CompactWidth - 16;
            _headerBar.Height = UiMetrics.HeaderHeight;
            _headerBar.Padding = new Padding(18, 14, 18, 14);
            _bodyScroll.Padding = new Padding(18, 12, 18, 8);
            ResetLastRxStripTextIfIdle();

            _headerBar.ResumeLayout(true);
            _bodyStack.ResumeLayout(true);

            Text = AppInfo.ProductName;
            ApplyLogVisibilityAndDock(initialLoad: false);
            if (_savedMainBounds.Width >= CompactWidth && _savedMainBounds.Height >= 560)
                Bounds = _savedMainBounds;
            else
                Size = new Size(_settings.RxLogVisible && !_settings.DetachRxWindow ? CompactWidth + DockedLogWidth : CompactWidth, DefaultHeight);
        }

        UpdateListenUi();
    }

    private void FitButtonsModeHeight()
    {
        _bodyStack.PerformLayout();
        var chromeH = Height - ClientSize.Height;
        var rows = Math.Max(1, (int)Math.Ceiling((_activeProfile.Buttons.Count + 1) / 2.0));
        var macroH = 56 + rows * (UiMetrics.MacroTileHeight + 8) + 12;
        var desiredH = _headerBar.Height + macroH + _bodyScroll.Padding.Vertical + _lastRxStrip.Height + chromeH + 8;
        var maxH = Screen.FromControl(this).WorkingArea.Height - 40;
        var targetW = _settings.ButtonsWindow.Width >= 340 ? _settings.ButtonsWindow.Width : ButtonsModeWidth;
        Size = new Size(targetW, Math.Clamp(desiredH, 230, maxH));
    }

    private void ResetLastRxStripTextIfIdle()
    {
        if (!_lastRxActive)
        {
            _lblLastRxMeta.Text = _buttonsMode
                ? "RX — waiting for message..."
                : "Log hidden — no recent message (click to show log)";
        }
    }

    private void ToggleDockMode()
    {
        _settings.DetachRxWindow = !_settings.DetachRxWindow;
        _settings.RxLogVisible = true;
        _storage.SaveSettings(_settings);
        ApplyLogVisibilityAndDock(initialLoad: false);
    }

    private void ApplyLogVisibilityAndDock(bool initialLoad)
    {
        _lastRxStrip.Visible = !_settings.RxLogVisible;

        if (!_settings.RxLogVisible)
        {
            _dockedHost.Visible = false;
            _rxLogForm.Hide();
            if (!initialLoad)
            {
                MinimumSize = new Size(CompactWidth, 560);
                Size = new Size(CompactWidth, Height);
            }
        }
        else if (_settings.DetachRxWindow)
        {
            _dockedHost.Visible = false;
            _rxLogForm.AttachControl();
            if (!initialLoad)
            {
                MinimumSize = new Size(CompactWidth, 560);
                Size = new Size(CompactWidth, Height);
                _rxLogForm.Height = Height;
                _rxLogForm.Location = new Point(Right, Top);
                _rxLogForm.Show(this);
            }
        }
        else
        {
            _rxLogForm.Hide();
            _rxLogControl.Parent?.Controls.Remove(_rxLogControl);
            _rxLogControl.Dock = DockStyle.Fill;
            _dockedHost.Controls.Add(_rxLogControl);
            _rxLogControl.UpdateDockState(isDetached: false);
            _dockedHost.Visible = true;

            MinimumSize = new Size(CompactWidth + 460, 560);
            if (!initialLoad)
            {
                var maxW = (Screen.FromControl(this).WorkingArea.Width) - 40;
                Size = new Size(Math.Min(maxW, Math.Max(Width, CompactWidth + DockedLogWidth)), Height);
            }
        }

        UpdateLogButtonLabel();
    }

    private void UpdateLogButtonLabel()
    {
        _btnToggleLog.Text = _settings.RxLogVisible ? "Hide Log" : "Show Log";
    }

    private void ApplyTheme()
    {
        var t = ThemeManager.Tokens;
        BackColor = t.WindowBg;
        ForeColor = t.Text;
        ThemeManager.ApplyWindowChrome(this);

        _leftPane.BackColor = t.WindowBg;
        _bodyScroll.BackColor = t.WindowBg;
        _dockedHost.BackColor = t.Border;

        _headerBar.BackColor = t.HeaderBg;
        _lblButtonsProfile.ForeColor = Color.FromArgb(215, t.HeaderText);
        _hbBadge.Invalidate();

        _btnButtonsMode.FlatStyle = FlatStyle.Flat;
        _btnButtonsMode.BackColor = t.HeaderBg;
        _btnButtonsMode.ForeColor = t.HeaderText;
        _btnButtonsMode.FlatAppearance.BorderSize = 1;
        _btnButtonsMode.FlatAppearance.BorderColor = Color.FromArgb(140, t.HeaderText);
        _btnButtonsMode.Cursor = Cursors.Hand;

        // Keep identical BorderSize = 1 on both header buttons!
        _btnToggleLog.FlatStyle = FlatStyle.Flat;
        _btnToggleLog.BackColor = t.HeaderBg;
        _btnToggleLog.ForeColor = t.HeaderText;
        _btnToggleLog.FlatAppearance.BorderSize = 1;
        _btnToggleLog.FlatAppearance.BorderColor = Color.FromArgb(140, t.HeaderText);
        _btnToggleLog.Cursor = Cursors.Hand;

        var optBg = t.Accent == t.HeaderBg ? t.WarnBg : t.Accent;
        var optFg = t.Accent == t.HeaderBg ? t.HeaderBg : t.AccentText;
        _btnOptions.FlatStyle = FlatStyle.Flat;
        _btnOptions.BackColor = optBg;
        _btnOptions.ForeColor = optFg;
        _btnOptions.FlatAppearance.BorderSize = 1;
        _btnOptions.FlatAppearance.BorderColor = optBg;
        _btnOptions.Cursor = Cursors.Hand;

        _profileRow.BackColor = Color.Transparent;

        foreach (var card in new[] { _netCard, _sendCard, _macroCard })
        {
            card.BackColor = t.PanelBg;
            card.ForeColor = t.Text;
            card.Invalidate();
        }

        foreach (var wrap in new[] { _profileWrap, _targetIpTextWrap, _subnetComboWrap, _txPortWrap, _rxPortWrap, _headWrap, _tailWrap, _sendWrap })
            UiMetrics.RefreshFlatWrapper(wrap);

        _btnSendHistory.BackColor = t.InputBg;
        _btnSendHistory.ForeColor = t.MutedText;
        _btnSendHistory.FlatAppearance.MouseOverBackColor = t.OkSoft;

        _broadcastFixedWrap.BackColor = t.WindowBg;
        _lblBroadcastFixed.ForeColor = t.MutedText;
        _broadcastFixedWrap.Invalidate();

        ThemeManager.StyleSecondaryButton(_btnQuickSave);
        ThemeManager.StyleSecondaryButton(_btnManageProfiles);
        ThemeManager.StylePrimaryButton(_btnSend);

        _chkSeparateRx.ForeColor = t.Text;
        _chkHead.ForeColor = t.Text;
        _chkTail.ForeColor = t.Text;

        _statusStrip.BackColor = t.PanelBg;
        _statusStrip.ForeColor = t.MutedText;
        _statusState.ForeColor = t.MutedText;
        _statusCounters.ForeColor = t.Text;
        _statusVersion.LinkColor = t.MutedText;
        _statusVersion.ActiveLinkColor = t.Accent;

        ApplyLastRxStripTheme();
        UpdateModeButtons();
        UpdateFormatButtons();
        UpdateListenUi();
        UpdateWirePreview();
        RebuildMacroButtons();
    }

    private void UpdateModeButtons()
    {
        StyleToggleButton(_btnModeIp, _activeProfile.TargetMode == TargetMode.SpecificIp);
        StyleToggleButton(_btnModeBcast, _activeProfile.TargetMode == TargetMode.GlobalBroadcast);
        StyleToggleButton(_btnModeSubnet, _activeProfile.TargetMode == TargetMode.SubnetBroadcast);
    }

    private void UpdateFormatButtons()
    {
        StyleToggleButton(_btnFmtText, _activeProfile.TxFormat == PayloadFormat.TextEscaped);
        StyleToggleButton(_btnFmtHex, _activeProfile.TxFormat == PayloadFormat.Hex);
    }

    private static void StyleToggleButton(Button btn, bool active)
    {
        if (active) ThemeManager.StylePrimaryButton(btn);
        else ThemeManager.StyleSecondaryButton(btn);
    }

    private void UpdateListenUi()
    {
        var t = ThemeManager.Tokens;
        if (_udp.IsListening)
        {
            _btnListen.Text = "Stop Listening";
            ThemeManager.StyleSecondaryButton(_btnListen);
            _btnListen.ForeColor = t.Err;
        }
        else
        {
            _btnListen.Text = "Start Listening";
            ThemeManager.StylePrimaryButton(_btnListen);
        }
        _hbBadge.Invalidate();
    }

    private void UpdateLastRxStrip(PacketEntry entry)
    {
        _lastRxActive = true;
        _lastRxHighlightKey = entry.HighlightKey == "none" ? "accent" : entry.HighlightKey;

        var ruleSuffix = string.IsNullOrEmpty(entry.MatchedRuleName) ? string.Empty : $"  [{entry.MatchedRuleName}]";
        _lblLastRxMeta.Text = $"RX  {entry.Timestamp:HH:mm:ss.fff}  ·  {entry.Endpoint}{ruleSuffix}";
        _lblLastRxPayload.Text = _settings.RxViewMode == RxViewMode.HexOnly ? entry.HexDisplay : entry.TextDisplay;

        var tooltip = $"From: {entry.Endpoint}\nTime: {entry.Timestamp:HH:mm:ss.fff}\nText: {entry.TextDisplay}\nHEX:  {entry.HexDisplay}\n\nClick to open RX Log";
        _lastRxTip.SetToolTip(_lastRxBody, tooltip);
        _lastRxTip.SetToolTip(_lblLastRxMeta, tooltip);
        _lastRxTip.SetToolTip(_lblLastRxPayload, tooltip);

        _lastRxTotalTicks = Math.Max(1, _settings.LastRxHoldSeconds * 10);
        _lastRxRemainingTicks = _lastRxTotalTicks;
        _lastRxProgress.Width = _lastRxProgressTrack.ClientSize.Width;

        ApplyLastRxStripTheme();
        _lastRxTimer.Start();
    }

    private void ResetLastRxStripToIdle()
    {
        _lastRxTimer.Stop();
        _lastRxActive = false;
        _lastRxHighlightKey = "none";
        _lastRxProgress.Width = 0;
        _lblLastRxMeta.Text = _buttonsMode
            ? "RX — waiting for message..."
            : "Log hidden — no recent message (click to show log)";
        _lblLastRxPayload.Text = string.Empty;
        ApplyLastRxStripTheme();
    }

    private void ApplyLastRxStripTheme()
    {
        var t = ThemeManager.Tokens;
        _lastRxTopBorder.BackColor = t.Border;
        _lastRxProgressTrack.BackColor = t.WindowBg;

        if (_lastRxActive)
        {
            var (back, fore) = ThemeManager.GetRowColors(_lastRxHighlightKey, PacketDirection.Rx);
            var barColor = ThemeManager.GetSemanticColor(_lastRxHighlightKey);
            _lastRxStrip.BackColor = back;
            _lastRxBody.BackColor = back;
            _lastRxBar.BackColor = barColor;
            _lastRxProgress.BackColor = barColor;
            _lblLastRxMeta.ForeColor = barColor;
            _lblLastRxPayload.ForeColor = fore;
        }
        else
        {
            _lastRxStrip.BackColor = t.WindowBg;
            _lastRxBody.BackColor = t.WindowBg;
            _lastRxBar.BackColor = t.Border;
            _lastRxProgress.BackColor = t.Border;
            _lblLastRxMeta.ForeColor = t.MutedText;
            _lblLastRxPayload.ForeColor = t.MutedText;
        }
    }

    private void RestartListenerIfRunning()
    {
        if (_udp.IsListening && _udp.ListeningPort != _activeProfile.RxPort)
            _udp.StartListening(_activeProfile.RxPort, _activeProfile.ReuseAddress);
    }

    private void SaveCurrentProfile(bool showFeedback)
    {
        _storage.SaveProfile(_activeProfile);
        if (showFeedback) SetStatus($"Saved profile → profiles/{_activeProfile.Id}.json");
    }

    private void UpdateCounters()
    {
        _statusCounters.Text = $"TX: {_udp.TxCount} | RX: {_udp.RxCount}";
    }

    private void SetStatus(string msg)
    {
        _statusState.Text = msg;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_settings.RememberWindowPositions && WindowState == FormWindowState.Normal)
        {
            if (_buttonsMode)
                _settings.ButtonsWindow = new WindowPlacement { X = Left, Y = Top, Width = Width, Height = Height };
            else
                _settings.MainWindow = new WindowPlacement { X = Left, Y = Top, Width = Width, Height = Height };
        }
        if (_settings.RememberWindowPositions && _rxLogForm.WindowState == FormWindowState.Normal && !_rxLogForm.IsDisposed)
        {
            _settings.RxWindow = new WindowPlacement { X = _rxLogForm.Left, Y = _rxLogForm.Top, Width = _rxLogForm.Width, Height = _rxLogForm.Height };
        }

        _settings.LastProfileId = _activeProfile.Id;
        _storage.SaveProfile(_activeProfile);
        _storage.SaveSettings(_settings);

        _heartbeatTimer.Stop();
        _heartbeatTimer.Dispose();
        _lastRxTimer.Stop();
        _lastRxTimer.Dispose();
        _udp.Dispose();
        _rxLogForm.AllowRealClose = true;
        _rxLogForm.Close();

        base.OnFormClosing(e);
    }
}
