namespace UDP2ool.Models;

public sealed class MacroButton
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Label { get; set; } = "Button";
    public string Payload { get; set; } = string.Empty;
    public PayloadFormat Format { get; set; } = PayloadFormat.TextEscaped;
    public bool UseHeadTail { get; set; } = true;
    public bool UseGlobalTarget { get; set; } = true;
    public string TargetIp { get; set; } = "127.0.0.1";
    public int TargetPort { get; set; } = 5000;
    public string ColorKey { get; set; } = "accent"; // accent, ok, warn, err, neutral

    public MacroButton Clone() => new()
    {
        Id = Id,
        Label = Label,
        Payload = Payload,
        Format = Format,
        UseHeadTail = UseHeadTail,
        UseGlobalTarget = UseGlobalTarget,
        TargetIp = TargetIp,
        TargetPort = TargetPort,
        ColorKey = ColorKey
    };
}
