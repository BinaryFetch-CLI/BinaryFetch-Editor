namespace BinaryFetchEditor.Core;

public enum MediaKind { Unknown, Image, Gif, Video, AsciiText }

public static class Media
{
    /// <summary>Detects by file content first, so a renamed file is still recognised.</summary>
    public static MediaKind Detect(string path)
    {
        var h = new byte[16];
        using (var f = File.OpenRead(path)) f.ReadAtLeast(h, h.Length, false);
        string At(int i, int n) => System.Text.Encoding.Latin1.GetString(h, i, n);

        if (At(0, 4) == "GIF8") return MediaKind.Gif;
        if (At(0, 4) == "\u0089PNG" || (h[0] == 0xFF && h[1] == 0xD8) || At(0, 2) == "BM") return MediaKind.Image;
        if (At(0, 4) == "RIFF") return At(8, 4) == "AVI " ? MediaKind.Video : At(8, 4) == "WEBP" ? MediaKind.Image : MediaKind.Unknown;
        if (At(4, 4) == "ftyp") return At(8, 4) is "avif" or "heic" or "heix" or "mif1" ? MediaKind.Unknown : MediaKind.Video;
        if (h[0] == 0x1A && h[1] == 0x45 && h[2] == 0xDF && h[3] == 0xA3) return MediaKind.Video;
        return System.IO.Path.GetExtension(path).ToLowerInvariant() is ".txt" or ".asc" or ".ans" ? MediaKind.AsciiText : MediaKind.Unknown;
    }

    /// <summary>Puts a dropped file into the config and makes it the one BinaryFetch shows.</summary>
    public static void Apply(ConfigFile config, MediaKind kind, string path)
    {
        var (block, key) = kind switch
        {
            MediaKind.Image => ("Image", "image_path"),
            MediaKind.Gif => ("Gif", "gif_path"),
            MediaKind.Video => ("Video", "video_path"),
            _ => throw new ArgumentException("Not an image, GIF or video.")
        };
        config.Values[$"art/{block}/{key}"] = path.Replace('\\', '/');
        Show(config, block);
    }

    /// <summary>Enables one art type and turns the others off.</summary>
    public static void Show(ConfigFile config, string block)
    {
        foreach (var b in new[] { "Video", "Gif", "Image", "Ascii_Art" })
            config.Values[$"art/{b}/enabled"] = b == block;
    }
}
