using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace BinaryFetchEditor.Core;

public sealed class SectionEntry
{
    public string Name { get; set; } = "";
    public bool Enabled { get; set; }
    internal bool InOrder, LoadedEnabled;
    /// <summary>The misspelled name found in the file, corrected on the next save.</summary>
    public string? WasSpelled { get; internal set; }
}

/// <summary>The BinaryFetch config: section_order, module switches, item order,
/// colors, emoji and art. Only values changed here are rewritten.</summary>
public sealed class ConfigFile
{
    public static readonly string Folder = @"C:\Users\Public\BinaryFetch";
    /// <summary>Module names BinaryFetch's main.cpp actually prints.</summary>
    private static readonly string[] Known =
    {
        "header_settings", "compact_date_and_time", "compact_operating_system", "compact_processor",
        "compact_graphics_card", "compact_display_monitor", "compact_system_memory", "compact_audio_devices",
        "compact_resource_usage", "compact_user_account", "compact_network_connection", "compact_disk_storage",
        "detailed_system_memory", "detailed_disk_storage", "detailed_network_connection", "dummy_network_info",
        "detailed_operating_system", "detailed_processor", "detailed_graphics_card", "detailed_display_monitor",
        "detailed_bios_and_motherboard", "detailed_user_account", "detailed_resource_usage", "detailed_audio_and_power"
    };
    private static readonly Regex EntryLine = new("""^\s*(?://\s*)?(?:"[A-Za-z0-9_]+"\s*,?\s*)+(?://.*)?$""");
    private static readonly Regex Entry = new("""(//\s*)?"([A-Za-z0-9_]+)"\s*,?\s*""");

    public string Path { get; }
    /// <summary>Flat values keyed like "art/Image/enabled". string, bool or double.</summary>
    public Dictionary<string, object> Values { get; } = new();
    public List<SectionEntry> Sections { get; private set; } = new();
    /// <summary>"order" lists inside modules, without the " " spacers.</summary>
    public Dictionary<string, List<string>> Orders { get; } = new();
    private readonly Dictionary<string, string> _loadedOrders = new();
    private Dictionary<string, object> _loaded = new();
    private string _loadedSections = "";

    public ConfigFile(string path) { Path = path; Load(); }

    public void Load()
    {
        var text = File.ReadAllText(Path);
        var root = JsoncParser.Parse(text);
        if (root.Kind != NodeKind.Object) throw new FormatException("The config must start with '{'.");
        Values.Clear();
        Orders.Clear();
        _loadedOrders.Clear();
        foreach (var (name, node) in root.Members)
            if (node.Kind == NodeKind.Object) Flatten(text, node, name);
        _loaded = new(Values);
        foreach (var (key, list) in Orders) _loadedOrders[key] = string.Join("|", list);

        Sections = ReadSections(text, root);
        _loadedSections = Signature();   // taken before the fixes below, so they get saved
        foreach (var s in Sections)
            if (s.Name == "compact_resource_uskage" && Sections.All(o => o.Name != "compact_resource_usage"))
                (s.WasSpelled, s.Name) = (s.Name, "compact_resource_usage");
        foreach (var name in Known)
            if (root.Members.ContainsKey(name) && Sections.All(s => s.Name != name))
                Sections.Add(new SectionEntry { Name = name });
        foreach (var s in Sections)
            s.Enabled = s.LoadedEnabled = s.InOrder && Flag(s.Name + "/enabled", true);
        if (Sections.All(s => s.WasSpelled is null)) _loadedSections = Signature();
    }

    private void Flatten(string text, Node node, string key)
    {
        if (node.Kind == NodeKind.Object)
        {
            foreach (var (name, child) in node.Members) Flatten(text, child, key + "/" + name);
            return;
        }
        if (node.Kind == NodeKind.Array)
        {
            if ((key.EndsWith("/order") || key.EndsWith("/primary_order")) && node.Items.All(i => i.Kind == NodeKind.String))
                Orders[key] = node.Items.Select(i => JsonSerializer.Deserialize<string>(text[i.Start..i.End])!)
                    .Where(v => v.Trim().Length > 0).ToList();
            return;
        }
        var element = JsonDocument.Parse(text[node.Start..node.End]).RootElement;
        object? value = element.ValueKind switch
        {
            JsonValueKind.String => element.GetString(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Number => element.GetDouble(),
            _ => null
        };
        if (value is not null) Values[key] = value;
    }

    public string Text(string key, string fallback = "") => Values.TryGetValue(key, out var v) && v is string s ? s : fallback;
    public bool Flag(string key, bool fallback = false) => Values.TryGetValue(key, out var v) && v is bool b ? b : fallback;
    public double Number(string key, double fallback = 0) => Values.TryGetValue(key, out var v) && v is double d ? d : fallback;

    private string Signature() => string.Join(";", Sections.Where(s => s.InOrder || s.Enabled).Select(s => s.Name + "=" + s.Enabled));

    private static List<SectionEntry> ReadSections(string text, Node root)
    {
        var list = new List<SectionEntry>();
        if (!root.Members.TryGetValue("section_order", out var array) || array.Kind != NodeKind.Array) return list;
        foreach (var line in text[(array.Start + 1)..(array.End - 1)].Split('\n'))
        {
            if (!EntryLine.IsMatch(line.TrimEnd('\r'))) continue;
            bool commented = line.TrimStart().StartsWith("//");
            foreach (Match m in Entry.Matches(line))
            {
                commented |= m.Groups[1].Success;
                var name = m.Groups[2].Value;
                if (list.All(s => s.Name != name)) list.Add(new SectionEntry { Name = name, InOrder = !commented, Enabled = !commented });
            }
        }
        return list;
    }

    private string WriteSections(string text)
    {
        var root = JsoncParser.Parse(text);
        if (!root.Members.TryGetValue("section_order", out var array) || array.Kind != NodeKind.Array)
            throw new FormatException("section_order list was not found.");
        var newline = text.Contains("\r\n") ? "\r\n" : "\n";
        var result = new StringBuilder("[");
        // keep the user's own comment lines
        foreach (var line in text[(array.Start + 1)..(array.End - 1)].Split('\n').Select(l => l.TrimEnd('\r')))
            if (line.Trim().Length > 0 && !EntryLine.IsMatch(line)) result.Append(newline).Append(line);
        // untouched entries keep their commented state; toggled ones follow the switch
        bool Listed(SectionEntry e) => e.Enabled != e.LoadedEnabled ? e.Enabled : e.InOrder;
        int last = Sections.FindLastIndex(Listed);
        for (int i = 0; i < Sections.Count; i++)
        {
            var s = Sections[i];
            result.Append(newline).Append(Listed(s) ? "    " : "    //").Append('"').Append(s.Name).Append('"');
            if (i != last) result.Append(',');
        }
        result.Append(newline).Append("  ]");
        return text[..array.Start] + result + text[array.End..];
    }

    /// <summary>Re-reads the file, applies only what changed here, backs up, then writes.</summary>
    public bool Save()
    {
        var bytes = File.ReadAllBytes(Path);
        bool bom = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
        var original = File.ReadAllText(Path);
        var text = original;
        // a module is only visible if it is listed AND its own "enabled" is not false
        foreach (var section in Sections)
            if (section.Enabled != section.LoadedEnabled && Values.Keys.Any(k => k.StartsWith(section.Name + "/")))
                Values[section.Name + "/enabled"] = section.Enabled;

        foreach (var (key, value) in Values)
        {
            var path = key.Split('/');
            bool changed = !_loaded.TryGetValue(key, out var old) || !Equals(old, value);
            if (value is double number)
            {
                // BinaryFetch wants whole numbers everywhere except the GIF speed
                bool whole = !key.EndsWith("speed_multiplier");
                var node = JsoncEditor.Find(JsoncParser.Parse(text), path);
                bool hasPoint = node is not null && text[node.Start..node.End].Contains('.');
                if (changed || (whole && hasPoint))
                    text = JsoncEditor.Set(text, path, whole ? ((long)Math.Round(number)).ToString() : JsoncEditor.Raw(number));
            }
            else if (changed) text = JsoncEditor.Set(text, path, JsoncEditor.Raw(value));
        }
        foreach (var (key, list) in Orders)
            if (string.Join("|", list) != _loadedOrders[key]) text = WriteOrder(text, key.Split('/'), list);
        if (Signature() != _loadedSections) text = WriteSections(text);
        if (text == original) return false;
        JsoncParser.Parse(text);   // never write a broken file
        Backup(Path);
        File.WriteAllText(Path, text, new UTF8Encoding(bom));
        Load();
        return true;
    }

    /// <summary>Rewrites only the names, in place, so spacers and layout stay.</summary>
    private static string WriteOrder(string text, string[] path, List<string> names)
    {
        var array = JsoncEditor.Find(JsoncParser.Parse(text), path);
        if (array is null) return text;
        var slots = array.Items.Where(i => JsonSerializer.Deserialize<string>(text[i.Start..i.End])!.Trim().Length > 0).ToList();
        if (slots.Count != names.Count) return text;
        var result = new StringBuilder(text);
        for (int i = slots.Count - 1; i >= 0; i--)
            result.Remove(slots[i].Start, slots[i].End - slots[i].Start).Insert(slots[i].Start, JsoncEditor.Raw(names[i]));
        return result.ToString();
    }

    public static void Backup(string path)
    {
        if (File.Exists(path)) File.Copy(path, $"{path}.{DateTime.Now:yyyyMMdd-HHmmss-fff}.bak", true);
    }
}
