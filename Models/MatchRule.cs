namespace UDP2ool.Models;

public enum RuleMatchMode
{
    Contains,
    StartsWith,
    EndsWith,
    Exact,
    HexContains,
    Regex
}

public sealed class MatchRule
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = "Rule";
    public bool Enabled { get; set; } = true;
    public string Pattern { get; set; } = string.Empty;
    public RuleMatchMode MatchMode { get; set; } = RuleMatchMode.Contains;
    public bool CaseSensitive { get; set; } = false;
    public bool PlaySound { get; set; } = true;
    public string CustomWavPath { get; set; } = string.Empty;
    public bool ShowPopup { get; set; } = true;
    public bool AutoReply { get; set; } = false;
    public string AutoReplyPayload { get; set; } = string.Empty;
    public PayloadFormat AutoReplyFormat { get; set; } = PayloadFormat.TextEscaped;
    public string HighlightKey { get; set; } = "warn"; // none, ok, warn, err, accent

    public MatchRule Clone() => new()
    {
        Id = Id,
        Name = Name,
        Enabled = Enabled,
        Pattern = Pattern,
        MatchMode = MatchMode,
        CaseSensitive = CaseSensitive,
        PlaySound = PlaySound,
        CustomWavPath = CustomWavPath,
        ShowPopup = ShowPopup,
        AutoReply = AutoReply,
        AutoReplyPayload = AutoReplyPayload,
        AutoReplyFormat = AutoReplyFormat,
        HighlightKey = HighlightKey
    };
}
