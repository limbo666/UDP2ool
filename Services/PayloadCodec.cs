using System.Globalization;
using System.Text;
using UDP2ool.Models;

namespace UDP2ool.Services;

public static class PayloadCodec
{
    public static (byte[] Bytes, string? Error) Parse(string? input, PayloadFormat format)
    {
        var text = input ?? string.Empty;
        if (text.Length == 0)
            return ([], null);

        return format == PayloadFormat.Hex
            ? ParseHex(text)
            : ParseTextEscaped(text);
    }

    public static (byte[] Bytes, string? Error) BuildWirePacket(
        string? body,
        PayloadFormat bodyFormat,
        bool useHeadTail,
        bool headEnabled,
        string? headText,
        bool tailEnabled,
        string? tailText)
    {
        var list = new List<byte>();

        if (useHeadTail && headEnabled && !string.IsNullOrEmpty(headText))
        {
            var (hb, herr) = Parse(headText, bodyFormat);
            if (herr is not null) return ([], $"Head error: {herr}");
            list.AddRange(hb);
        }

        var (mb, merr) = Parse(body, bodyFormat);
        if (merr is not null) return ([], merr);
        list.AddRange(mb);

        if (useHeadTail && tailEnabled && !string.IsNullOrEmpty(tailText))
        {
            var (tb, terr) = Parse(tailText, bodyFormat);
            if (terr is not null) return ([], $"Tail error: {terr}");
            list.AddRange(tb);
        }

        return (list.ToArray(), null);
    }

    public static (byte[] Bytes, string? Error) ParseHex(string input)
    {
        var cleaned = input
            .Replace("0x", " ", StringComparison.OrdinalIgnoreCase)
            .Replace(",", " ")
            .Replace(":", " ")
            .Replace("-", " ");

        var hexChars = new StringBuilder(cleaned.Length);
        foreach (var ch in cleaned)
        {
            if (char.IsWhiteSpace(ch)) continue;
            if (!Uri.IsHexDigit(ch))
                return ([], $"Invalid hex character '{ch}'.");
            hexChars.Append(ch);
        }

        if (hexChars.Length == 0)
            return ([], null);

        if (hexChars.Length % 2 != 0)
            return ([], "HEX input must have an even number of digits (e.g. AA 55 01).");

        var bytes = new byte[hexChars.Length / 2];
        for (var i = 0; i < bytes.Length; i++)
        {
            var pair = hexChars.ToString(i * 2, 2);
            bytes[i] = byte.Parse(pair, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        }
        return (bytes, null);
    }

    public static (byte[] Bytes, string? Error) ParseTextEscaped(string input)
    {
        var output = new List<byte>(input.Length);
        for (var i = 0; i < input.Length; i++)
        {
            var ch = input[i];
            if (ch == '\\' && i + 1 < input.Length)
            {
                var next = input[i + 1];
                switch (next)
                {
                    case 'r': output.Add(0x0D); i++; continue;
                    case 'n': output.Add(0x0A); i++; continue;
                    case 't': output.Add(0x09); i++; continue;
                    case '0': output.Add(0x00); i++; continue;
                    case '\\': output.Add((byte)'\\'); i++; continue;
                    case 'x' or 'X':
                        if (i + 3 < input.Length &&
                            byte.TryParse(input.AsSpan(i + 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var val))
                        {
                            output.Add(val);
                            i += 3;
                            continue;
                        }
                        return ([], $"Invalid \\x escape near index {i} (use \\x00–\\xFF).");
                }
            }

            if (char.IsHighSurrogate(ch) && i + 1 < input.Length && char.IsLowSurrogate(input[i + 1]))
            {
                output.AddRange(Encoding.UTF8.GetBytes(input.Substring(i, 2)));
                i++;
            }
            else
            {
                output.AddRange(Encoding.UTF8.GetBytes(ch.ToString()));
            }
        }
        return (output.ToArray(), null);
    }

    public static string ToHex(byte[] bytes)
    {
        if (bytes.Length == 0) return string.Empty;
        return BitConverter.ToString(bytes).Replace('-', ' ');
    }

    public static string ToDisplayText(byte[] bytes)
    {
        if (bytes.Length == 0) return string.Empty;
        var decoded = Encoding.UTF8.GetString(bytes);
        var sb = new StringBuilder(decoded.Length + 8);
        foreach (var ch in decoded)
        {
            switch (ch)
            {
                case '\r': sb.Append(@"\r"); break;
                case '\n': sb.Append(@"\n"); break;
                case '\t': sb.Append(@"\t"); break;
                case '\0': sb.Append(@"\0"); break;
                default:
                    if (ch < 0x20 || ch == 0x7F)
                        sb.Append($@"\x{(int)ch:X2}");
                    else
                        sb.Append(ch);
                    break;
            }
        }
        return sb.ToString();
    }
}
