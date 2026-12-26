namespace UDP2ool.Models;

public enum PacketDirection
{
    Rx,
    Tx
}

public sealed class PacketEntry
{
    public DateTime Timestamp { get; init; } = DateTime.Now;
    public PacketDirection Direction { get; init; }
    public string Endpoint { get; init; } = string.Empty;
    public byte[] RawBytes { get; init; } = [];
    public string TextDisplay { get; init; } = string.Empty;
    public string HexDisplay { get; init; } = string.Empty;
    public string MatchedRuleName { get; init; } = string.Empty;
    public string HighlightKey { get; init; } = "none";
}
