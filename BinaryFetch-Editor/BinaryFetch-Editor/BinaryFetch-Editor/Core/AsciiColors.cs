using System.Text.RegularExpressions;

namespace BinaryFetchEditor.Core;

public sealed record ArtSegment(string Text, (byte R, byte G, byte B)? Color);

/// <summary>Colors BinaryArt.txt the way BinaryFetch's AsciiArt.cpp does:
/// $1-$15 have built-in colors, every $N is removed from the text, and color resets at each line end.</summary>
public static class AsciiColors
{
    private static readonly string[] Defaults =
        { "31", "32", "33", "34", "35", "36", "37", "91", "92", "93", "94", "95", "96", "97", "0" };

    public static (byte R, byte G, byte B)? ColorOf(int n, ConfigFile config)
    {
        if (!config.Flag("ascii_color_prefixes/show_colors", true)) return null;
        var fallback = n is >= 1 and <= 15 ? "\u001b[" + Defaults[n - 1] + "m" : null;
        foreach (var key in new[] { "ascii_color_prefixes/$" + n, "ascii_color_prefixes/" + n })
        {
            if (!config.Values.TryGetValue(key, out var v) || v is not string s) continue;
            if (s == "RESET") return null;
            var rgb = ColorText.Resolve(s, config);
            if (rgb is not null) return rgb;
        }
        return fallback is null ? null : ColorText.Resolve(fallback, config);
    }

    public static List<List<ArtSegment>> Parse(string art, ConfigFile config)
    {
        var lines = new List<List<ArtSegment>>();
        foreach (var line in art.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            var segments = new List<ArtSegment>();
            (byte, byte, byte)? color = null;
            var parts = Regex.Split(line, @"\$([0-9]+)");   // text, number, text, number, ...
            for (int i = 0; i < parts.Length; i++)
            {
                if (i % 2 == 1) color = int.TryParse(parts[i], out var n) ? ColorOf(n, config) : null;
                else if (parts[i].Length > 0) segments.Add(new ArtSegment(parts[i], color));
            }
            lines.Add(segments);
        }
        return lines;
    }
}
