using System.Globalization;
using System.Text.RegularExpressions;

namespace BinaryFetchEditor.Core;

public static class ColorText
{
    private static readonly string[] Ansi =
    {
        "#0C0C0C", "#C50F1F", "#13A10E", "#C19C00", "#0037DA", "#881798", "#3A96DD", "#CCCCCC",
        "#767676", "#E74856", "#16C60C", "#F9F1A5", "#3B78FF", "#B4009E", "#61D6D6", "#F2F2F2"
    };

    /// <summary>Turns "#RRGGBB", "R,G,B", ANSI or a color name into RGB; null means terminal default.</summary>
    public static (byte R, byte G, byte B)? Resolve(string value, ConfigFile config, int depth = 0)
    {
        value = value.Trim();
        if (Regex.IsMatch(value, "^#[0-9a-fA-F]{6}$")) return Hex(value);
        var parts = value.Split(',');
        if (parts.Length == 3 && byte.TryParse(parts[0].Trim(), out var r) && byte.TryParse(parts[1].Trim(), out var g) && byte.TryParse(parts[2].Trim(), out var b))
            return (r, g, b);
        if (value.StartsWith("\u001b["))
        {
            var rgb = Regex.Match(value, @"38;2;(\d+);(\d+);(\d+)");
            if (rgb.Success && byte.TryParse(rgb.Groups[1].Value, out r) && byte.TryParse(rgb.Groups[2].Value, out g) && byte.TryParse(rgb.Groups[3].Value, out b))
                return (r, g, b);
            foreach (Match m in Regex.Matches(value, @"\d+"))
                if (int.TryParse(m.Value, out var n))
                {
                    if (n is >= 30 and <= 37) return Hex(Ansi[n - 30]);
                    if (n is >= 90 and <= 97) return Hex(Ansi[n - 82]);
                }
            return null;
        }
        if (depth < 3 && config.Values.TryGetValue("colors/" + value, out var named) && named is string s)
            return Resolve(s, config, depth + 1);
        return null;
    }

    private static (byte, byte, byte) Hex(string h) =>
        (byte.Parse(h.AsSpan(1, 2), NumberStyles.HexNumber), byte.Parse(h.AsSpan(3, 2), NumberStyles.HexNumber), byte.Parse(h.AsSpan(5, 2), NumberStyles.HexNumber));

    public static string ToDisplay(string value) => value.Replace("\u001b", "\\u001b");
    public static string FromDisplay(string value) => value.Replace("\\u001b", "\u001b").Replace("\\u001B", "\u001b");
}
