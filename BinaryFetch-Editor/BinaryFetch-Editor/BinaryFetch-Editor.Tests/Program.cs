using BinaryFetchEditor.Core;

int failed = 0;
void Check(bool ok, string name) { Console.WriteLine((ok ? "PASS " : "FAIL ") + name); if (!ok) failed++; }

var dir = Directory.CreateTempSubdirectory().FullName;
var path = Path.Combine(dir, "c.jsonc");
var sample = """
{
  // top comment
  "section_order": [
    "header_settings",
    "compact_processor",
    //"detailed_bios",
    //"detailed_audio"
  ],
  "colors": { "red": "#F2726B", /* keep */ "reset": "RESET" },
  "ascii_color_prefixes": { "show_colors": true, "$1": "red", "$4": "\u001b[35m" },
  "emoji": { "enabled": false, "style": "color" },
  "art": {
    "Ascii_Art": { "enabled": true },
    "Image": { "enabled": false, "image_path": "G:\\a b\\x.jpg", "image_size_percentage": 29 },
    "Gif": { "enabled": false, "speed_multiplier": 1.0 }
  },
  "header_settings": { "enabled": true, "prefix": "~>> 📅" }
}
""".Replace("\r\n", "\n").Replace("\n", "\r\n");
File.WriteAllText(path, sample);

var c = new ConfigFile(path);
Check(!c.Save() && File.ReadAllText(path) == sample, "no change leaves file untouched");
Check(c.Sections.Count == 4 && c.Sections[1].Enabled && !c.Sections[3].Enabled, "sections read, commented = off");

c.Values["colors/red"] = "#000000";
c.Save();
Check(File.ReadAllText(path) == sample.Replace("#F2726B", "#000000"), "one edit changes only that value");

c.Sections[2].Enabled = true;
(c.Sections[0], c.Sections[1]) = (c.Sections[1], c.Sections[0]);
Media.Apply(c, MediaKind.Video, @"D:\v\my clip.mp4");   // Video block is missing in the sample
c.Save();
var after = File.ReadAllText(path);
var r = new ConfigFile(path);
Check(r.Sections.Select(s => s.Name).SequenceEqual(new[] { "compact_processor", "header_settings", "detailed_bios", "detailed_audio" }), "reorder saved");
Check(r.Sections[2].Enabled && !r.Sections[3].Enabled, "enable saved");
Check(r.Text("art/Video/video_path") == "D:/v/my clip.mp4" && r.Flag("art/Video/enabled") && !r.Flag("art/Ascii_Art/enabled"), "video added and selected");
Check(after.Contains("// top comment") && after.Contains("/* keep */") && after.Contains("\"prefix\": \"~>> 📅\""), "comments and other sections kept");
Check(after.Contains("G:\\\\a b\\\\x.jpg") && after.Contains("\"speed_multiplier\": 1.0"), "untouched values keep their spelling");
Check(ColorText.Resolve("red", r) == ((byte)0, (byte)0, (byte)0) && ColorText.Resolve("\u001b[35m", r) is not null, "color formats");

var fake = Path.Combine(dir, "renamed.jpg");
File.WriteAllText(fake, "GIF89a..........");
Check(Media.Detect(fake) == MediaKind.Gif, "type detected from content");

File.WriteAllText(path, "{ \"art\": {} \"x\": 1 }");
try { new ConfigFile(path); Check(false, "broken config rejected"); } catch (FormatException e) { Check(e.Message.Contains("line"), "broken config rejected with line"); }
File.WriteAllText(path, "{ \"ascii_color_prefixes\": { \"$2\": \"#010203\" } }");
var a = new ConfigFile(path);
var lines = AsciiColors.Parse("$1## $15 <<\n>>> $2 ##\nplain $99x", a);
Check(lines[1][0].Color is null, "color resets at each line");
Check(lines[0][0].Color is not null && lines[0][1].Color is null, "built-in $1, $15 resets");
Check(lines[1][1].Color == ((byte)1, (byte)2, (byte)3), "config overrides $2");
Check(string.Concat(lines[2].Select(s => s.Text)) == "plain x", "unknown $N is removed");
Check(SizeScale.ToPercent(0) == 1 && SizeScale.ToPercent(500) == 100 && SizeScale.ToPercent(1000) == 500, "slider ends and middle");
Check(new[] { 1d, 29, 100, 200, 500 }.All(v => SizeScale.ToPercent(SizeScale.ToPosition(v)) == v), "slider round trip");
File.WriteAllText(path, """
{
  "section_order": [ "compact_resource_uskage", "detailed_processor" ],
  "art": { "Image": { "image_size_percentage": 30.0, "padding_up": 1 }, "Gif": { "speed_multiplier": 1.0 } },
  "compact_resource_usage": { "enabled": true, "order": ["cpu", " ", "gpu"], "cpu": { "enabled": true } },
  "detailed_processor": { "enabled": false, "fields": { "brand": { "show": true } } }
}
""");
var m = new ConfigFile(path);
Check(m.Sections[0].Name == "compact_resource_usage" && !m.Sections[1].Enabled, "typo fixed, own enabled=false shows as off");
m.Values["art/Image/padding_up"] = 4.0;
m.Sections[1].Enabled = true;
m.Orders["compact_resource_usage/order"].Reverse();
m.Values["detailed_processor/fields/brand/show"] = false;
m.Save();
var saved = File.ReadAllText(path);
Check(saved.Contains("\"image_size_percentage\": 30,") && saved.Contains("\"padding_up\": 4 ") && saved.Contains("\"speed_multiplier\": 1.0"), "whole numbers except speed");
Check(saved.Contains("[\"gpu\", \" \", \"cpu\"]"), "item order keeps spacers");
var n = new ConfigFile(path);
Check(n.Sections.All(s => s.Enabled && s.WasSpelled is null) && !n.Flag("detailed_processor/fields/brand/show"), "module enable and item switch saved");

var real = "/tmp/bfsrc/user.jsonc";
if (File.Exists(real))
{
    File.Copy(real, path, true);
    var u = new ConfigFile(path);
    Console.WriteLine($"INFO {u.Sections.Count} modules, {u.Orders.Count} order lists, on: {u.Sections.Count(s => s.Enabled)}");
    foreach (var s in u.Sections) s.Enabled = true;
    u.Save();
    Check(new ConfigFile(path).Sections.All(s => s.Enabled), "your full config: every module can be enabled");
    u = new ConfigFile(path);
    foreach (var s in u.Sections) s.Enabled = false;
    u.Save();
    Check(new ConfigFile(path).Sections.All(s => !s.Enabled), "your full config: every module can be disabled");
}
return failed;
