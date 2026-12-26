namespace UDP2ool.Models;

public enum TargetMode
{
    SpecificIp,
    GlobalBroadcast,
    SubnetBroadcast
}

public sealed class DeviceProfile
{
    public int SchemaVersion { get; set; } = 1;
    public string Id { get; set; } = "default-device";
    public string Name { get; set; } = "Default Device";
    public TargetMode TargetMode { get; set; } = TargetMode.SpecificIp;
    public string TargetIp { get; set; } = "127.0.0.1";
    public int TxPort { get; set; } = 5000;
    public int RxPort { get; set; } = 5000;
    public bool LinkPorts { get; set; } = true;
    public bool ReuseAddress { get; set; } = true;
    public bool HeadEnabled { get; set; } = false;
    public string HeadText { get; set; } = string.Empty;
    public bool TailEnabled { get; set; } = true;
    public string TailText { get; set; } = "\\r\\n";
    public PayloadFormat TxFormat { get; set; } = PayloadFormat.TextEscaped;
    public string LastSendText { get; set; } = "PING";
    public List<string> SendHistory { get; set; } = [];
    public List<MacroButton> Buttons { get; set; } = [];
    public List<MatchRule> Rules { get; set; } = [];

    public static DeviceProfile CreateDefault()
    {
        return new DeviceProfile
        {
            Id = "default-device",
            Name = "Default Device",
            TargetMode = TargetMode.SpecificIp,
            TargetIp = "127.0.0.1",
            TxPort = 5000,
            RxPort = 5000,
            LinkPorts = true,
            ReuseAddress = true,
            HeadEnabled = false,
            HeadText = string.Empty,
            TailEnabled = true,
            TailText = "\\r\\n",
            TxFormat = PayloadFormat.TextEscaped,
            LastSendText = "STATUS?",
            Buttons =
            [
                new MacroButton
                {
                    Label = "PING",
                    Payload = "PING",
                    Format = PayloadFormat.TextEscaped,
                    UseGlobalTarget = true,
                    ColorKey = "ok"
                },
                new MacroButton
                {
                    Label = "STATUS?",
                    Payload = "STATUS?",
                    Format = PayloadFormat.TextEscaped,
                    UseGlobalTarget = true,
                    ColorKey = "accent"
                },
                new MacroButton
                {
                    Label = "Discover",
                    Payload = "DISCOVER?",
                    Format = PayloadFormat.TextEscaped,
                    UseGlobalTarget = false,
                    TargetIp = "255.255.255.255",
                    TargetPort = 5000,
                    ColorKey = "warn"
                },
                new MacroButton
                {
                    Label = "HEX Probe",
                    Payload = "AA 55 01 FF",
                    Format = PayloadFormat.Hex,
                    UseGlobalTarget = true,
                    ColorKey = "neutral"
                }
            ],
            Rules =
            [
                new MatchRule
                {
                    Name = "Alarm Trigger",
                    Pattern = "ALARM:",
                    MatchMode = RuleMatchMode.Contains,
                    Enabled = true,
                    PlaySound = true,
                    ShowPopup = true,
                    HighlightKey = "warn"
                },
                new MatchRule
                {
                    Name = "Error Alert",
                    Pattern = "ERR:",
                    MatchMode = RuleMatchMode.StartsWith,
                    Enabled = true,
                    PlaySound = true,
                    ShowPopup = true,
                    HighlightKey = "err"
                },
                new MatchRule
                {
                    Name = "Ping Reply",
                    Pattern = "PONG",
                    MatchMode = RuleMatchMode.Contains,
                    Enabled = true,
                    PlaySound = false,
                    ShowPopup = false,
                    HighlightKey = "ok"
                }
            ]
        };
    }
}
