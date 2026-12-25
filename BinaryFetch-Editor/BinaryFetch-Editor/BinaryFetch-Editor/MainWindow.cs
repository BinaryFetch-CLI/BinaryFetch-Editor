using BinaryFetchEditor.Core;
using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Runtime.InteropServices;
using Windows.ApplicationModel.DataTransfer;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Storage;
using Windows.Storage.Pickers;
using Color = Windows.UI.Color;

namespace BinaryFetchEditor;

public sealed class MainWindow : Window
{
    private ConfigFile? _config;
    private string _configPath = System.IO.Path.Combine(ConfigFile.Folder, "BinaryFetch_Config.jsonc");
    private string ArtPath => System.IO.Path.Combine(System.IO.Path.GetDirectoryName(_configPath)!, "BinaryArt.txt");
    private string _art = "", _savedArt = "";

    private static readonly Color Back = Rgb(0x13, 0x14, 0x1B), Surface = Rgb(0x1A, 0x1C, 0x26),
        Line = Rgb(0x2C, 0x30, 0x3D), Deep = Rgb(0x0D, 0x0E, 0x13), Muted = Rgb(0x8A, 0x90, 0xA6);

    private readonly Grid _root = new() { AllowDrop = true };
    private readonly StackPanel _tabs = new() { Orientation = Orientation.Horizontal, Spacing = 8 };
    private readonly ScrollViewer _page = new() { Padding = new Thickness(20, 4, 20, 14) };
    private readonly InfoBar _info = new() { IsOpen = false, Margin = new Thickness(20, 0, 20, 8) };
    private readonly TextBlock _status = new() { Foreground = new SolidColorBrush(Muted) };
    private string _current = "Media";
    private string _selected = "Image";
    private bool _dropHooked;
    private string _open = "", _shownPage = "";

    public MainWindow()
    {
        Title = "BinaryFetch Editor";
        var icon = System.IO.Path.Combine(AppContext.BaseDirectory, "icon.png");
        var ico = System.IO.Path.Combine(AppContext.BaseDirectory, "icon.ico");
        if (File.Exists(ico)) AppWindow.SetIcon(ico);

        _root.Background = new SolidColorBrush(Back);
        foreach (var height in new[] { GridLength.Auto, GridLength.Auto, GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto })
            _root.RowDefinitions.Add(new RowDefinition { Height = height });

        BuildTitleBar(icon);

        var header = new StackPanel { Spacing = 10, Margin = new Thickness(20, 4, 20, 10) };
        var titles = new StackPanel();
        titles.Children.Add(new TextBlock { Text = "BinaryFetch Editor", FontSize = 20, FontWeight = FontWeights.Bold });
        titles.Children.Add(_status);
        header.Children.Add(titles);
        header.Children.Add(_tabs);
        Add(header, 1);
        Add(_info, 2);
        Add(_page, 3);

        var reload = Pill("Reload", false);
        reload.Click += (_, _) => Load();
        var open = Pill("Open config…", false);
        open.Click += (_, _) => OpenConfig();
        var save = Pill("Save", true);
        save.Click += (_, _) => Save();
        var footer = Row(new TextBlock
        {
            Text = "Backup on save", Foreground = new SolidColorBrush(Muted), VerticalAlignment = VerticalAlignment.Center
        }, open, reload, save);
        footer.Margin = new Thickness(20, 8, 20, 14);
        Add(footer, 4);

        // handledEventsToo: text boxes must not swallow dropped files
        _root.AddHandler(UIElement.DragOverEvent, new DragEventHandler(OnDragOver), true);
        _root.AddHandler(UIElement.DropEvent, new DragEventHandler(OnDrop), true);
        _root.Loaded += (_, _) =>
        {
            if (_dropHooked || !ElevatedDrop.IsElevated()) return;
            _dropHooked = true;
            ElevatedDrop.Enable(WinRT.Interop.WindowNative.GetWindowHandle(this), path => DispatcherQueue.TryEnqueue(() => Use(path)));
        };
        Content = _root;

        Load();
    }

    private void Add(FrameworkElement element, int row)
    {
        Grid.SetRow(element, row);
        _root.Children.Add(element);
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);

    private void BuildTitleBar(string icon)
    {
        var name = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Margin = new Thickness(16, 0, 0, 0) };
        if (File.Exists(icon))
            name.Children.Add(new Image { Source = new BitmapImage(new Uri(icon)), Width = 16, Height = 16 });
        name.Children.Add(new TextBlock { Text = "BinaryFetch Editor", VerticalAlignment = VerticalAlignment.Center });
        var drag = new Grid { Background = new SolidColorBrush(Back), Height = 36 };
        drag.Children.Add(name);

        var presenter = AppWindow.Presenter as OverlappedPresenter;
        var minimize = Dot(Rgb(0xE0, 0xBC, 0x7A), "Minimize", () => presenter?.Minimize());
        var maximize = Dot(Rgb(0xA5, 0xC2, 0x7E), "Maximize", () =>
        {
            if (presenter is null) return;
            if (presenter.State == OverlappedPresenterState.Maximized) presenter.Restore(); else presenter.Maximize();
        });
        var close = Dot(Rgb(0xE6, 0x7C, 0x7E), "Close", Close);
        var dots = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Margin = new Thickness(0, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center };
        dots.Children.Add(minimize);
        dots.Children.Add(maximize);
        dots.Children.Add(close);

        var bar = Row(drag, dots);
        bar.ColumnSpacing = 0;
        Add(bar, 0);

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(drag);
        presenter?.SetBorderAndTitleBar(true, false);

        // dark window frame on Windows 11 (ignored on Windows 10)
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        int dark = 1, border = Back.R | (Back.G << 8) | (Back.B << 16);
        DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int));
        DwmSetWindowAttribute(hwnd, 34, ref border, sizeof(int));

        var area = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Nearest).WorkArea;
        double scale = GetDpiForWindow(hwnd) / 96.0;
        AppWindow.Resize(new Windows.Graphics.SizeInt32(Math.Min((int)(420 * scale), area.Width), Math.Min((int)(800 * scale), area.Height)));
    }

    // ---------- drag and drop ----------
    private void OnDragOver(object sender, DragEventArgs e)
    {
        if (!e.DataView.Contains(StandardDataFormats.StorageItems)) return;
        e.AcceptedOperation = DataPackageOperation.Copy;
        e.DragUIOverride.Caption = "Use in BinaryFetch";
        e.Handled = true;
    }

    private async void OnDrop(object sender, DragEventArgs e)
    {
        try
        {
            if (!e.DataView.Contains(StandardDataFormats.StorageItems)) return;
            e.Handled = true;
            var items = await e.DataView.GetStorageItemsAsync();
            if (items.Count > 0 && items[0] is StorageFile file) Use(file.Path);
        }
        catch (Exception ex) { Notify(ex.Message, InfoBarSeverity.Error); }
    }

    // ---------- file actions ----------
    private void Load()
    {
        try
        {
            _config = new ConfigFile(_configPath);
            _art = _savedArt = File.Exists(ArtPath) ? File.ReadAllText(ArtPath).Replace("\r\n", "\n") : "";
            _info.IsOpen = false;
            _selected = Shown(_config) ?? "Ascii_Art";
        }
        catch (Exception ex)
        {
            _config = null;
            Notify($"Could not open {_configPath}: {ex.Message} Run binaryfetch once, or use 'Open config…'.", InfoBarSeverity.Error);
        }
        Render();
    }

    private void Save()
    {
        if (_config is null) return;
        try
        {
            bool changed = _config.Save();
            if (_art != _savedArt)
            {
                ConfigFile.Backup(ArtPath);
                File.WriteAllText(ArtPath, _art.Replace("\n", "\r\n"), new System.Text.UTF8Encoding(false));
                _savedArt = _art;
                changed = true;
            }
            Notify(changed ? "Saved. A .bak backup was made. Run binaryfetch to see it." : "Nothing to save.", InfoBarSeverity.Success);
            Render();
        }
        catch (Exception ex) { Notify("Not saved: " + ex.Message, InfoBarSeverity.Error); }
    }

    private async Task<StorageFile?> Pick(params string[] types)
    {
        var picker = new FileOpenPicker();
        WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
        foreach (var t in types) picker.FileTypeFilter.Add(t);
        return await picker.PickSingleFileAsync();
    }

    private async void OpenConfig()
    {
        var file = await Pick(".jsonc", ".json");
        if (file is null) return;
        _configPath = file.Path;
        Load();
    }

    private void Use(string path)
    {
        if (_config is null) return;
        try
        {
            var kind = Media.Detect(path);
            if (kind == MediaKind.AsciiText)
            {
                _art = File.ReadAllText(path).Replace("\r\n", "\n");
                Media.Show(_config, "Ascii_Art");
                Go("ASCII Art");
            }
            else if (kind == MediaKind.Unknown) { Notify("That file type is not supported.", InfoBarSeverity.Warning); return; }
            else
            {
                Media.Apply(_config, kind, path);
                _selected = kind == MediaKind.Image ? "Image" : kind == MediaKind.Gif ? "Gif" : "Video";
                Go("Media");
            }
            Notify($"{kind} detected: {System.IO.Path.GetFileName(path)}. Press Save to apply." +
                   (path.EndsWith(".webp", StringComparison.OrdinalIgnoreCase) ? " BinaryFetch may not read WebP; use PNG/JPG if it fails." : ""), InfoBarSeverity.Informational);
        }
        catch (Exception ex) { Notify(ex.Message, InfoBarSeverity.Error); }
    }

    private void Go(string page)
    {
        _current = page;
        Render();
    }

    private void Notify(string message, InfoBarSeverity severity)
    {
        _info.Message = message;
        _info.Severity = severity;
        _info.IsOpen = true;
    }

    // ---------- pages ----------
    private static string? Shown(ConfigFile c) =>
        new[] { "Video", "Gif", "Image", "Ascii_Art" }.FirstOrDefault(b => c.Flag($"art/{b}/enabled"));

    private static string Label(string block) => block == "Ascii_Art" ? "ASCII" : block == "Gif" ? "GIF" : block;

    private void Render()
    {
        _tabs.Children.Clear();
        foreach (var name in new[] { "Media", "Layout", "Colors", "ASCII Art" })
        {
            var tab = Pill(name, name == _current);
            tab.Click += (_, _) => Go(name);
            _tabs.Children.Add(tab);
        }
        _status.Text = _config is null ? "Config not loaded" : "BinaryFetch shows: " + Label(Shown(_config) ?? "nothing");

        double offset = _shownPage == _current ? _page.VerticalOffset : 0;
        _shownPage = _current;
        var panel = new StackPanel { Spacing = 10, MaxWidth = 640, HorizontalAlignment = HorizontalAlignment.Stretch };
        if (_config is not null)
        {
            if (_current == "Media") MediaPage(panel, _config);
            else if (_current == "Layout") LayoutPage(panel, _config);
            else if (_current == "Colors") ColorsPage(panel, _config);
            else ArtPage(panel, _config);
        }
        _page.Content = panel;
        _page.UpdateLayout();
        _page.ChangeView(null, offset, null, true);   // stay where the user was
    }

    private void MediaPage(StackPanel panel, ConfigFile c)
    {
        var block = _selected;
        var p = $"art/{block}/";
        var pathKey = block == "Video" ? "video_path" : block == "Gif" ? "gif_path" : block == "Image" ? "image_path" : "";
        var path = pathKey == "" ? "" : c.Text(p + pathKey);

        var stage = new StackPanel { Spacing = 10, VerticalAlignment = VerticalAlignment.Center };
        if (path != "" && File.Exists(path)) stage.Children.Add(Preview(block, path));
        stage.Children.Add(new TextBlock { Text = "Drop an image, GIF, video or .txt art here", HorizontalAlignment = HorizontalAlignment.Center, Foreground = new SolidColorBrush(Muted) });
        var browse = Pill("Browse…", false);
        browse.HorizontalAlignment = HorizontalAlignment.Center;
        browse.Click += async (_, _) =>
        {
            var file = await Pick(".png", ".jpg", ".jpeg", ".bmp", ".webp", ".gif", ".mp4", ".mkv", ".avi", ".mov", ".webm", ".txt");
            if (file is not null) Use(file.Path);
        };
        stage.Children.Add(browse);
        var box = Card(stage);
        box.Background = new SolidColorBrush(Deep);
        box.MinHeight = 150;
        panel.Children.Add(box);

        panel.Children.Add(Caption("SHOW"));
        var picks = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        foreach (var b in new[] { "Image", "Gif", "Video", "Ascii_Art" })
        {
            var pill = Pill(Label(b), b == block);
            pill.Click += (_, _) =>
            {
                _selected = b;
                Media.Show(c, b);
                Render();
            };
            picks.Children.Add(pill);
        }
        panel.Children.Add(picks);
        panel.Children.Add(Toggle(c, p + "enabled", "Show " + Label(block) + " in BinaryFetch", refresh: true));

        var body = new StackPanel { Spacing = 10 };
        if (pathKey != "")
        {
            var text = new TextBox { Header = "File path", Text = path };
            text.TextChanged += (_, _) => { if (text.Text != path) c.Values[p + pathKey] = text.Text.Replace('\\', '/'); };
            body.Children.Add(text);
            body.Children.Add(SizeSlider(c, p + "image_size_percentage"));
        }
        foreach (var side in new[] { "up", "left", "right" })
            body.Children.Add(Range(c, p + "padding_" + side, "Padding " + side, 0, 100, 0));
        if (block is "Video" or "Gif") body.Children.Add(Toggle(c, p + "loop", "Loop"));
        if (block == "Video")
        {
            body.Children.Add(Toggle(c, p + "flip_vertical", "Flip vertically"));
            body.Children.Add(Range(c, p + "fps", "FPS", 1, 120, 30));
            body.Children.Add(Range(c, p + "cell_width_px", "Cell width px", 0, 100, 0));
            body.Children.Add(Range(c, p + "cell_height_px", "Cell height px", 0, 100, 0));
        }
        if (block == "Gif")
        {
            body.Children.Add(Toggle(c, p + "viewer_mode", "Viewer mode"));
            body.Children.Add(Range(c, p + "speed_multiplier", "Speed", 0.1, 10, 1, 0.1));
            body.Children.Add(Number(c, p + "max_frames", "Max frames", 0, 100000, 0));
        }
        panel.Children.Add(Caption("SETTINGS"));
        panel.Children.Add(Card(body));
    }

    private FrameworkElement Preview(string block, string path)
    {
        try
        {
            var uri = new Uri(path);
            if (block == "Video") return VideoPreview(uri);
            return new Image { Source = new BitmapImage(uri), Height = 170, Stretch = Stretch.Uniform };
        }
        catch (Exception) { return new TextBlock { Text = "Preview not available for this path." }; }
    }

    /// <summary>Muted looping video with a small seek bar underneath.</summary>
    private FrameworkElement VideoPreview(Uri uri)
    {
        var player = new MediaPlayer { Source = MediaSource.CreateFromUri(uri), IsLoopingEnabled = true, IsMuted = true, AutoPlay = true };
        var video = new MediaPlayerElement { Height = 170, AreTransportControlsEnabled = false };
        video.SetMediaPlayer(player);

        var play = new Button { Content = new FontIcon { Glyph = "\uE769", FontSize = 11 }, Width = 30, Height = 30, Padding = new Thickness(0), CornerRadius = new CornerRadius(15) };
        play.Click += (_, _) =>
        {
            bool playing = player.PlaybackSession.PlaybackState == MediaPlaybackState.Playing;
            if (playing) player.Pause(); else player.Play();
            ((FontIcon)play.Content).Glyph = playing ? "\uE768" : "\uE769";
        };
        var seek = Styled(new Slider { Maximum = 1000, Width = 190, IsThumbToolTipEnabled = false, VerticalAlignment = VerticalAlignment.Center });
        bool fromTimer = false;
        seek.ValueChanged += (_, e) =>
        {
            var length = player.PlaybackSession.NaturalDuration;
            if (!fromTimer && length > TimeSpan.Zero) player.PlaybackSession.Position = length * (e.NewValue / 1000);
        };
        var timer = DispatcherQueue.CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(200);
        timer.Tick += (_, _) =>
        {
            var length = player.PlaybackSession.NaturalDuration;
            if (length <= TimeSpan.Zero) return;
            fromTimer = true;
            seek.Value = player.PlaybackSession.Position / length * 1000;
            fromTimer = false;
        };
        timer.Start();

        var controls = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, HorizontalAlignment = HorizontalAlignment.Center };
        controls.Children.Add(play);
        controls.Children.Add(seek);
        var stack = new StackPanel { Spacing = 6 };
        stack.Children.Add(video);
        stack.Children.Add(controls);
        stack.Unloaded += (_, _) =>
        {
            timer.Stop();
            video.SetMediaPlayer(null);
            player.Dispose();
        };
        return stack;
    }

    private void LayoutPage(StackPanel panel, ConfigFile c)
    {
        panel.Children.Add(Caption("EMOJI"));
        panel.Children.Add(Toggle(c, "emoji/enabled", "Show emoji"));
        var style = new ComboBox { Header = "Emoji style", ItemsSource = new[] { "auto", "color", "text" }, SelectedItem = c.Text("emoji/style", "auto") };
        style.SelectionChanged += (_, _) => { if (style.SelectedItem is string s) c.Values["emoji/style"] = s; };
        panel.Children.Add(style);

        panel.Children.Add(Caption("MODULES"));
        for (int i = 0; i < c.Sections.Count; i++)
        {
            var section = c.Sections[i];
            var toggle = Styled(new ToggleSwitch { IsOn = section.Enabled, OnContent = "", OffContent = "", MinWidth = 0 });
            toggle.Toggled += (_, _) => section.Enabled = toggle.IsOn;
            var expand = Pill(_open == section.Name ? "Hide" : "Items", _open == section.Name);
            expand.Click += (_, _) => { _open = _open == section.Name ? "" : section.Name; Render(); };

            var box = new StackPanel { Spacing = 8 };
            var title = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            title.Children.Add(new TextBlock { Text = Friendly(section.Name), FontSize = 13, TextWrapping = TextWrapping.Wrap });
            if (section.Name == "detailed_disk_storage")
                title.Children.Add(new TextBlock { Text = "May increase loading time", FontSize = 11, TextWrapping = TextWrapping.Wrap, Foreground = new SolidColorBrush(Rgb(0xE0, 0xBC, 0x7A)) });
            box.Children.Add(Row(title,
                expand, Move(c.Sections, i, -1), Move(c.Sections, i, 1), toggle));
            if (section.WasSpelled is not null)
                box.Children.Add(new TextBlock { Text = $"Your file says \"{section.WasSpelled}\". The name is corrected when you save.", FontSize = 12, TextWrapping = TextWrapping.Wrap, Foreground = new SolidColorBrush(Rgb(0xE0, 0xBC, 0x7A)) });
            if (_open == section.Name) SectionItems(box, c, section.Name);
            panel.Children.Add(Card(box));
        }
    }

    private static string Friendly(string name) => name.Replace('_', ' ');

    private Button Move<T>(List<T> list, int index, int step)
    {
        var button = new Button
        {
            Content = new FontIcon { Glyph = step < 0 ? "\uE70E" : "\uE70D", FontSize = 12 }, CornerRadius = new CornerRadius(14), Padding = new Thickness(8, 5, 8, 6), MinWidth = 0,
            IsEnabled = index + step >= 0 && index + step < list.Count
        };
        button.Click += (_, _) =>
        {
            (list[index], list[index + step]) = (list[index + step], list[index]);
            Render();
        };
        return button;
    }

    /// <summary>Every switch and "order" list inside one module.</summary>
    private void SectionItems(StackPanel box, ConfigFile c, string section)
    {
        var prefix = section + "/";
        var switches = c.Values.Keys.Where(k => k.StartsWith(prefix) && k != prefix + "enabled" && c.Values[k] is bool).ToList();
        if (switches.Count > 0) box.Children.Add(Caption("SHOW / HIDE"));
        foreach (var key in switches)
        {
            var parts = key[prefix.Length..].Split('/').Where(p => p is not ("fields" or "enabled" or "show"));
            var toggle = Styled(new ToggleSwitch { IsOn = c.Flag(key), OnContent = "", OffContent = "", MinWidth = 0 });
            toggle.Toggled += (_, _) => c.Values[key] = toggle.IsOn;
            box.Children.Add(Row(new TextBlock { Text = Friendly(string.Join("  ›  ", parts)), VerticalAlignment = VerticalAlignment.Center }, toggle));
        }
        foreach (var (key, list) in c.Orders.Where(o => o.Key.StartsWith(prefix)))
        {
            box.Children.Add(Caption("ORDER  " + Friendly(key[prefix.Length..].Replace("/", "  ›  ")).ToUpperInvariant()));
            for (int i = 0; i < list.Count; i++)
                box.Children.Add(Row(new TextBlock { Text = Friendly(list[i]), VerticalAlignment = VerticalAlignment.Center },
                    Move(list, i, -1), Move(list, i, 1)));
        }
    }

    private void ColorsPage(StackPanel panel, ConfigFile c)
    {
        panel.Children.Add(new TextBlock { Text = "Formats: #RRGGBB, R,G,B, \\u001b[...m or RESET. ASCII colors can also use a color name.", TextWrapping = TextWrapping.Wrap, Foreground = new SolidColorBrush(Muted) });
        foreach (var (prefix, title) in new[] { ("colors/", "THEME COLORS"), ("ascii_color_prefixes/", "ASCII ART COLORS ($N)") })
        {
            panel.Children.Add(Caption(title));
            if (prefix != "colors/") panel.Children.Add(Toggle(c, prefix + "show_colors", "Color the ASCII art"));
            foreach (var key in c.Values.Keys.Where(k => k.StartsWith(prefix) && c.Values[k] is string).ToList())
                panel.Children.Add(ColorRow(c, key, key[prefix.Length..]));
        }
    }

    private FrameworkElement ColorRow(ConfigFile c, string key, string name)
    {
        var box = new TextBox { Text = ColorText.ToDisplay(c.Text(key)), Width = 150 };
        var swatch = new Button { Width = 32, Height = 32, CornerRadius = new CornerRadius(16) };
        var picker = new ColorPicker { IsAlphaEnabled = false };
        var apply = new Button { Content = "Use this color" };
        var stack = new StackPanel { Spacing = 8 };
        stack.Children.Add(picker);
        stack.Children.Add(apply);
        var flyout = new Flyout { Content = stack };
        swatch.Flyout = flyout;
        void Paint()
        {
            var rgb = ColorText.Resolve(c.Text(key), c);
            var color = rgb is { } v ? Color.FromArgb(255, v.R, v.G, v.B) : Color.FromArgb(0, 0, 0, 0);
            var brush = new SolidColorBrush(color);
            SetButtonBrushes(swatch, brush, brush);
            if (rgb is not null) picker.Color = color;
        }
        box.TextChanged += (_, _) => { c.Values[key] = ColorText.FromDisplay(box.Text); Paint(); };
        apply.Click += (_, _) =>
        {
            box.Text = $"#{picker.Color.R:X2}{picker.Color.G:X2}{picker.Color.B:X2}";
            flyout.Hide();
        };
        Paint();
        return Card(Row(new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center }, box, swatch));
    }

    private void ArtPage(StackPanel panel, ConfigFile c)
    {
        var editor = new TextBox
        {
            AcceptsReturn = true, TextWrapping = TextWrapping.NoWrap, MinHeight = 220, MaxHeight = 360,
            FontFamily = new FontFamily("Cascadia Mono, Consolas"), IsSpellCheckEnabled = false,
            Text = _art.Replace("\n", "\r")
        };
        ScrollViewer.SetHorizontalScrollBarVisibility(editor, ScrollBarVisibility.Auto);
        ScrollViewer.SetVerticalScrollBarVisibility(editor, ScrollBarVisibility.Auto);
        var preview = new RichTextBlock { FontFamily = editor.FontFamily, TextWrapping = TextWrapping.NoWrap, IsTextSelectionEnabled = true };
        editor.TextChanged += (_, _) =>
        {
            var text = editor.Text.Replace("\r\n", "\n").Replace('\r', '\n');
            if (text == _art) return;
            _art = text;
            Paint(preview, c);
        };

        panel.Children.Add(Caption("INSERT COLOR AT CURSOR"));
        var chips = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        for (int n = 1; n <= 15; n++)
        {
            var code = "$" + n;
            var rgb = AsciiColors.ColorOf(n, c);
            var fill = new SolidColorBrush(rgb is { } v ? Rgb(v.R, v.G, v.B) : Line);
            var chip = Dot(fill.Color, n == 15 ? "$15 (reset)" : code, () =>
            {
                int at = editor.SelectionStart;
                editor.SelectedText = code;
                editor.Select(at + code.Length, 0);
                editor.Focus(FocusState.Programmatic);
            });
            chips.Children.Add(chip);
        }
        panel.Children.Add(new ScrollViewer { Content = chips, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollMode = ScrollMode.Auto, VerticalScrollMode = ScrollMode.Disabled, Padding = new Thickness(0, 0, 0, 8) });

        panel.Children.Add(Caption("ART"));
        panel.Children.Add(editor);
        var use = Pill("Show ASCII art in BinaryFetch", false);
        use.Click += (_, _) =>
        {
            Media.Show(c, "Ascii_Art");
            _selected = "Ascii_Art";
            _status.Text = "BinaryFetch shows: ASCII";
            Notify("ASCII art selected. Press Save.", InfoBarSeverity.Informational);
        };
        panel.Children.Add(use);

        panel.Children.Add(Caption("PREVIEW"));
        Paint(preview, c);
        var frame = Card(new ScrollViewer
        {
            Content = preview, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollMode = ScrollMode.Auto, VerticalScrollMode = ScrollMode.Disabled, Padding = new Thickness(0, 0, 0, 12)
        });
        frame.Background = new SolidColorBrush(Deep);
        panel.Children.Add(frame);
    }

    private void Paint(RichTextBlock target, ConfigFile c)
    {
        target.Blocks.Clear();
        foreach (var line in AsciiColors.Parse(_art, c))
        {
            var paragraph = new Paragraph();
            foreach (var segment in line)
            {
                var run = new Run { Text = segment.Text };
                if (segment.Color is { } v) run.Foreground = new SolidColorBrush(Rgb(v.R, v.G, v.B));
                paragraph.Inlines.Add(run);
            }
            if (line.Count == 0) paragraph.Inlines.Add(new Run { Text = " " });
            target.Blocks.Add(paragraph);
        }
    }

    // ---------- small controls ----------
    private static T Styled<T>(T control) where T : Control
    {
        var white = new SolidColorBrush(Colors.White);
        var track = new SolidColorBrush(Line);
        void Set(string key, Brush brush)
        {
            foreach (var state in new[] { "", "PointerOver", "Pressed" }) control.Resources[key + state] = brush;
        }
        if (control is ToggleSwitch)
        {
            Set("ToggleSwitchFillOn", Gradient());
            Set("ToggleSwitchStrokeOn", Gradient());
            Set("ToggleSwitchKnobFillOn", white);
        }
        else
        {
            Set("SliderTrackValueFill", Gradient());
            Set("SliderTrackFill", track);
            Set("SliderThumbBackground", white);
            control.Resources["SliderOuterThumbBackground"] = white;
        }
        control.FontSize = 12;
        return control;
    }

    private static Color Rgb(byte r, byte g, byte b) => Color.FromArgb(255, r, g, b);

    private static LinearGradientBrush Gradient()
    {
        var brush = new LinearGradientBrush { StartPoint = new Windows.Foundation.Point(0, 0), EndPoint = new Windows.Foundation.Point(1, 0) };
        brush.GradientStops.Add(new GradientStop { Color = Rgb(0x6A, 0x5C, 0xFF), Offset = 0 });
        brush.GradientStops.Add(new GradientStop { Color = Rgb(0x3D, 0xB5, 0xFF), Offset = 1 });
        return brush;
    }

    private static void SetButtonBrushes(Button button, Brush normal, Brush hover)
    {
        button.Background = normal;
        button.Resources["ButtonBackgroundPointerOver"] = hover;
        button.Resources["ButtonBackgroundPressed"] = normal;
    }

    private static Button Pill(string text, bool active)
    {
        var button = new Button { Content = text, CornerRadius = new CornerRadius(15), Padding = new Thickness(12, 4, 12, 5), FontSize = 12 };
        if (active) SetButtonBrushes(button, Gradient(), Gradient());
        else SetButtonBrushes(button, new SolidColorBrush(Surface), new SolidColorBrush(Line));
        button.BorderBrush = new SolidColorBrush(active ? Colors.Transparent : Line);
        return button;
    }

    private static Button Dot(Color color, string tip, Action action)
    {
        var button = new Button { Width = 14, Height = 14, MinWidth = 0, MinHeight = 0, Padding = new Thickness(0), CornerRadius = new CornerRadius(7), BorderThickness = new Thickness(0) };
        var brush = new SolidColorBrush(color);
        SetButtonBrushes(button, brush, brush);
        ToolTipService.SetToolTip(button, tip);
        button.Click += (_, _) => action();
        return button;
    }

    private static TextBlock Caption(string text) => new()
    {
        Text = text, FontSize = 13, FontWeight = FontWeights.SemiBold, CharacterSpacing = 40,
        Foreground = new SolidColorBrush(Muted), Margin = new Thickness(0, 10, 0, 0)
    };

    private static FrameworkElement SliderRow(string name, Slider slider, TextBlock value)
    {
        var grid = new Grid { ColumnSpacing = 14 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(92) });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
        var label = new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Muted) };
        value.VerticalAlignment = VerticalAlignment.Center;
        value.HorizontalAlignment = HorizontalAlignment.Right;
        Grid.SetColumn(slider, 1);
        Grid.SetColumn(value, 2);
        grid.Children.Add(label);
        grid.Children.Add(slider);
        grid.Children.Add(value);
        return grid;
    }

    private static FrameworkElement SizeSlider(ConfigFile c, string key)
    {
        double percent = c.Number(key, 100);
        var value = new TextBlock { Text = percent + "%" };
        var slider = Styled(new Slider { Minimum = 0, Maximum = SizeScale.Max, StepFrequency = 1, Value = SizeScale.ToPosition(percent), IsThumbToolTipEnabled = false });
        slider.ValueChanged += (_, e) =>
        {
            var next = SizeScale.ToPercent(e.NewValue);
            c.Values[key] = next;
            value.Text = next + "%";
        };
        var stack = new StackPanel();
        stack.Children.Add(SliderRow("Size", slider, value));
        var marks = new Grid { Margin = new Thickness(106, 0, 54, 0) };
        foreach (var (text, side) in new[] { ("1%", HorizontalAlignment.Left), ("100%", HorizontalAlignment.Center), ("500%", HorizontalAlignment.Right) })
            marks.Children.Add(new TextBlock { Text = text, FontSize = 11, HorizontalAlignment = side, Foreground = new SolidColorBrush(Muted) });
        stack.Children.Add(marks);
        return stack;
    }

    private static FrameworkElement Range(ConfigFile c, string key, string name, double min, double max, double fallback, double step = 1)
    {
        double current = c.Number(key, fallback);
        var value = new TextBlock { Text = current.ToString("0.##") };
        var slider = Styled(new Slider { Minimum = Math.Min(min, current), Maximum = Math.Max(max, current), StepFrequency = step, Value = current, IsThumbToolTipEnabled = false });
        slider.ValueChanged += (_, e) =>
        {
            var next = Math.Round(e.NewValue, 2);
            c.Values[key] = next;
            value.Text = next.ToString("0.##");
        };
        return SliderRow(name, slider, value);
    }

    private ToggleSwitch Toggle(ConfigFile c, string key, string header, bool refresh = false)
    {
        var toggle = Styled(new ToggleSwitch { Header = header, IsOn = c.Flag(key) });
        toggle.Toggled += (_, _) =>
        {
            c.Values[key] = toggle.IsOn;
            if (!refresh) return;
            // switching one art type on switches the others off
            if (toggle.IsOn) Media.Show(c, key.Split('/')[1]);
            DispatcherQueue.TryEnqueue(Render);
        };
        return toggle;
    }

    private static NumberBox Number(ConfigFile c, string key, string header, double min, double max, double fallback, double step = 1)
    {
        var box = new NumberBox
        {
            Header = header, Minimum = Math.Min(min, c.Number(key, fallback)), Maximum = Math.Max(max, c.Number(key, fallback)),
            Value = c.Number(key, fallback), SmallChange = step, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline,
            Width = 220, HorizontalAlignment = HorizontalAlignment.Left
        };
        box.ValueChanged += (_, _) => { if (!double.IsNaN(box.Value)) c.Values[key] = Math.Round(box.Value, 3); };
        return box;
    }

    private static Grid Row(FrameworkElement label, params FrameworkElement[] controls)
    {
        var grid = new Grid { ColumnSpacing = 8 };
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.Children.Add(label);
        for (int i = 0; i < controls.Length; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(controls[i], i + 1);
            grid.Children.Add(controls[i]);
        }
        return grid;
    }

    private static Border Card(UIElement child) => new()
    {
        Child = child, Padding = new Thickness(12, 8, 12, 8), CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1),
        Background = new SolidColorBrush(Surface), BorderBrush = new SolidColorBrush(Line)
    };
}
