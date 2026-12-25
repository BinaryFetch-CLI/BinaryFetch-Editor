using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace BinaryFetchEditor.Core;

public enum NodeKind { Object, Array, String, Other }

public sealed class Node
{
    public NodeKind Kind;
    public int Start, End;                       // [Start, End) in the source text
    public Dictionary<string, Node> Members = new();
    public List<Node> Items = new();
}

/// <summary>Reads JSONC and remembers where every value sits, so single values can be
/// replaced without re-writing (and losing) comments or unrelated settings.</summary>
public sealed class JsoncParser
{
    private readonly string _s;
    private int _i;
    private JsoncParser(string s) => _s = s;

    public static Node Parse(string text)
    {
        var p = new JsoncParser(text);
        var root = p.Value();
        p.Skip();
        if (p._i < p._s.Length) throw p.Error("Unexpected text after the end of the config");
        return root;
    }

    private FormatException Error(string message)
    {
        int line = 1;
        for (int k = 0; k < Math.Min(_i, _s.Length); k++) if (_s[k] == '\n') line++;
        return new FormatException($"{message} (line {line}).");
    }

    private void Skip()
    {
        while (_i < _s.Length)
        {
            if (char.IsWhiteSpace(_s[_i]) || _s[_i] == '\uFEFF') _i++;
            else if (string.CompareOrdinal(_s, _i, "//", 0, 2) == 0)
            {
                while (_i < _s.Length && _s[_i] != '\n') _i++;
            }
            else if (string.CompareOrdinal(_s, _i, "/*", 0, 2) == 0)
            {
                int end = _s.IndexOf("*/", _i + 2, StringComparison.Ordinal);
                if (end < 0) throw Error("Unclosed /* comment");
                _i = end + 2;
            }
            else break;
        }
    }

    private Node Value()
    {
        Skip();
        if (_i >= _s.Length) throw Error("The config ends too early");
        var n = new Node { Start = _i };
        char c = _s[_i];
        if (c == '{')
        {
            n.Kind = NodeKind.Object; _i++;
            while (true)
            {
                Skip();
                if (_i < _s.Length && _s[_i] == '}') { _i++; break; }
                if (_i >= _s.Length || _s[_i] != '"') throw Error("Expected a setting name in quotes");
                var key = ReadString();
                Skip();
                if (_i >= _s.Length || _s[_i] != ':') throw Error($"Expected ':' after \"{key}\"");
                _i++;
                n.Members[key] = Value();
                Separator('}');
            }
        }
        else if (c == '[')
        {
            n.Kind = NodeKind.Array; _i++;
            while (true)
            {
                Skip();
                if (_i < _s.Length && _s[_i] == ']') { _i++; break; }
                n.Items.Add(Value());
                Separator(']');
            }
        }
        else if (c == '"') { n.Kind = NodeKind.String; ReadString(); }
        else
        {
            n.Kind = NodeKind.Other;
            while (_i < _s.Length && (char.IsLetterOrDigit(_s[_i]) || "+-.".Contains(_s[_i]))) _i++;
            if (_i == n.Start) throw Error($"Unexpected character '{c}'");
        }
        n.End = _i;
        return n;
    }

    private void Separator(char close)
    {
        Skip();
        if (_i < _s.Length && _s[_i] == ',') _i++;
        else if (_i >= _s.Length || _s[_i] != close) throw Error($"Expected ',' or '{close}'");
    }

    private string ReadString()
    {
        int start = _i++;
        while (_i < _s.Length && _s[_i] != '"') _i += _s[_i] == '\\' ? 2 : 1;
        if (_i >= _s.Length) throw Error("Unclosed text value");
        _i++;
        try { return JsonSerializer.Deserialize<string>(_s[start.._i])!; }
        catch (JsonException) { _i = start; throw Error("Invalid text value (use / or \\\\ in Windows paths)"); }
    }
}

public static class JsoncEditor
{
    private static readonly JsonSerializerOptions Options = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static string Raw(object value) => value switch
    {
        double d => d.ToString("0.0##", System.Globalization.CultureInfo.InvariantCulture),
        _ => JsonSerializer.Serialize(value, value.GetType(), Options)
    };

    public static Node? Find(Node root, IReadOnlyList<string> path)
    {
        Node? n = root;
        foreach (var key in path)
            if (n is null || !n.Members.TryGetValue(key, out n)) return null;
        return n;
    }

    /// <summary>Replaces one value, creating the key (and parents) if missing.</summary>
    public static string Set(string text, IReadOnlyList<string> path, string raw)
    {
        var node = JsoncParser.Parse(text);
        for (int depth = 0; depth < path.Count; depth++)
        {
            if (node.Kind != NodeKind.Object)
                throw new FormatException($"\"{string.Join('.', path.Take(depth))}\" should be a {{ }} block.");
            if (!node.Members.TryGetValue(path[depth], out var child))
            {
                var value = raw;
                for (int k = path.Count - 1; k > depth; k--) value = "{ " + Raw(path[k]) + ": " + value + " }";
                var newline = text.Contains("\r\n") ? "\r\n" : "\n";
                var insert = newline + "  " + Raw(path[depth]) + ": " + value + (node.Members.Count > 0 ? "," : "");
                return text.Insert(node.Start + 1, insert);
            }
            node = child;
        }
        return new StringBuilder(text).Remove(node.Start, node.End - node.Start).Insert(node.Start, raw).ToString();
    }
}
