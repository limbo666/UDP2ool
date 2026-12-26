namespace UDP2ool.Models;

public enum ThemePreset
{
    CombinedSignature,
    NavyAndOchre,
    MossAndBrick,
    SageAndStone,
    OliveAndTaupe
}

public enum ThemeMode
{
    Light,
    Dark,
    System
}

public enum PayloadFormat
{
    TextEscaped,
    Hex
}

public enum RxViewMode
{
    TextAndHex,
    TextOnly,
    HexOnly
}

public sealed class WindowPlacement
{
    public int X { get; set; } = -1;
    public int Y { get; set; } = -1;
    public int Width { get; set; }
    public int Height { get; set; }
}

public sealed class AppSettings
{
    public int SchemaVersion { get; set; } = 1;
    public ThemePreset ThemePreset { get; set; } = ThemePreset.CombinedSignature;
    public ThemeMode ThemeMode { get; set; } = ThemeMode.Light;
    public string LastProfileId { get; set; } = "default-device";
    public bool RxLogVisible { get; set; } = true;
    public bool DetachRxWindow { get; set; } = true;
    public bool RememberWindowPositions { get; set; } = true;
    public bool ShowTimestamps { get; set; } = true;
    public bool ShowSentMessages { get; set; } = true;
    public bool IgnoreEmptyPackets { get; set; } = false;
    public RxViewMode RxViewMode { get; set; } = RxViewMode.TextAndHex;
    public bool SoundOnReceive { get; set; } = false;
    public bool PopupOnReceive { get; set; } = false;
    public string DefaultSoundPath { get; set; } = string.Empty;
    public int PopupAutoCloseSeconds { get; set; } = 4;
    public int LastRxHoldSeconds { get; set; } = 5;
    public int MaxLogEntries { get; set; } = 500;
    public bool AutoStartListening { get; set; } = true;
    public WindowPlacement MainWindow { get; set; } = new();
    public WindowPlacement RxWindow { get; set; } = new();
    public WindowPlacement ButtonsWindow { get; set; } = new();
}
