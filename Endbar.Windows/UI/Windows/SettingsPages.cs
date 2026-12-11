using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Endbar.Core;
using Endbar.Core.Updates;
using Endbar.UI.Widgets;
using Endbar.UI.Windows;

namespace Endbar.UI;

public sealed partial class SettingsWindow
{
    private static readonly string[] AccentPalette =
    {
        "#0A84FF", "#5E5CE6", "#BF5AF2", "#FF375F", "#FF453A",
        "#FF9F0A", "#FFD60A", "#30D158", "#64D2FF", "#8E8E93"
    };

    private static readonly string[] CalendarColors =
    {
        "#0A84FF", "#30D158", "#FF453A", "#FFD60A", "#BF5AF2", "#FF9F0A", "#64D2FF"
    };

    private static readonly (string Id, string Name, string Hint)[] Services =
    {
        ("github", "GitHub", "GitHub → Settings → Developer settings → Personal access tokens."),
        ("resend", "Resend", "Resend → API Keys → Create key."),
        ("linear", "Linear", "Linear → Settings → API → Personal API keys."),
        ("supabase", "Supabase", "Supabase → Project settings → API → service_role key."),
        ("plausible", "Plausible", "Plausible → Site settings → API keys."),
        ("dub", "Dub", "Dub → Workspace settings → API keys."),
        ("gumroad", "Gumroad", "Gumroad → Settings → Advanced → Access token."),
        ("lemon-squeezy", "Lemon Squeezy", "Lemon Squeezy → Settings → API → API keys."),
        ("paddle", "Paddle", "Paddle → Developer tools → Authentication → API key."),
        ("dodo-payments", "Dodo Payments", "Dodo Payments → Developer → API keys."),
        ("search-console", "Search Console", "Google Cloud console → Search Console API → OAuth client."),
        ("datafast", "DataFast", "DataFast → Settings → API keys."),
        ("x", "X", "X developer portal → Projects → Keys and tokens."),
        ("instagram", "Instagram", "Meta developer portal → Instagram Graph API token."),
        ("tiktok", "TikTok", "TikTok developer portal → app access token."),
        ("youtube", "YouTube", "Google Cloud console → YouTube Data API key."),
        ("gmail", "Gmail", "Google account → Security → App passwords."),
        ("anthropic", "Claude", "Anthropic console → API keys."),
        ("openai", "OpenAI", "OpenAI platform → API keys."),
        ("gemini", "Gemini", "Google AI Studio → Get API key."),
        ("grok", "Grok", "xAI console → API keys."),
        ("glm", "GLM", "Z.ai console → API keys."),
        ("cursor", "Cursor", "Cursor dashboard → Integrations → API key."),
        ("opencode", "OpenCode", "OpenCode dashboard → API key."),
        ("deepseek", "DeepSeek", "DeepSeek platform → API keys."),
        ("openweather", "OpenWeather", "OpenWeather → My API keys.")
    };

    // ================================================================== routing

    /// <summary>Hand-edited settings.json can miss whole sections; make the pages safe.</summary>
    private static void NormalizeSettings()
    {
        try
        {
            var s = SettingsStore.Current;
            if (s.Widgets == null) s.Widgets = new List<WidgetInstance>();
            if (s.Calendars == null) s.Calendars = new List<CalendarSource>();
            if (s.Accounts == null) s.Accounts = new Dictionary<string, Dictionary<string, string>>();
            if (s.Automations == null) s.Automations = new Automations();
            if (s.Automations.QuietHours == null) s.Automations.QuietHours = new QuietHours();
            if (s.Activation == null) s.Activation = new Activation();
            if (s.Weather == null) s.Weather = new WeatherSettings();
        }
        catch { }
    }

    private UIElement? BuildPageBody(string key)
    {
        NormalizeSettings();
        var s = SettingsStore.Current;
        switch (key)
        {
            case "general": return GeneralPage();
        case "island": return IslandPage();
            case "appearance": return AppearancePage();
            case "about": return AboutPage();
            case "updates": return UpdatesPage();
            case "style": return StylePage();
            case "accent": return AccentPage();
            case "names":
                return TogglePage("Appearance", "Show app names",
                    "Shows the app name under each icon on the dock.",
                    s.ShowAppNames, v => s.ShowAppNames = v);
            case "appicons":
            {
                var t = new LbToggle();
                t.Set(s.ShowAppIcons, false);
                t.Changed += v => { s.ShowAppIcons = v; Commit(true); };
                return Lb.Section("Appearance", Lb.Group(Lb.Row("Show app icons", t,
                    "Off: Endbar shows widgets only and leaves apps to the Windows taskbar.")));
            }
            case "previews":
                return TogglePage("Appearance", "Show window previews",
                    "Hovering a running app shows its open windows.",
                    s.ShowWindowPreviews, v => s.ShowWindowPreviews = v);
            case "size": return SizePage();
            case "position": return PositionPage();
            case "width": return WidthPage();
            case "padding":
                return SliderPage("Dock", "Padding", 0, 20, s.Padding, "px",
                    v => s.Padding = Math.Round(v), rebuild: true);
            case "spacing":
                return SliderPage("Dock", "Spacing", 0, 24, s.Spacing, "px",
                    v => s.Spacing = Math.Round(v), rebuild: true);
            case "distance":
                return SliderPage("Dock", "Distance from edge", 0, 40, s.DistanceFromEdge, "px",
                    v => s.DistanceFromEdge = Math.Round(v));
            case "autohide":
                return TogglePage("Dock", "Auto-hide",
                    "The dock slides away until the pointer reaches the screen edge.",
                    s.AutoHide, v => s.AutoHide = v);
            case "reserve":
                return TogglePage("Dock", "Keep windows above the dock",
                    "Reserve the dock's strip like the taskbar does, so maximized windows stop clear of it instead of covering it. Off while auto-hide is on.",
                    s.ReserveSpace, v => s.ReserveSpace = v);
            case "lock":
                return TogglePage("Dock", "Lock the dock",
                    "Prevents accidental drags of apps and widgets.",
                    s.Locked, v => s.Locked = v);
            case "magnification": return MagnificationPage();
            case "displays": return DisplaysPage();
            case "float":
                return TogglePage("Dock", "Float over windows",
                    "Keep the dock above normal windows instead of letting apps cover it.",
                    s.FloatOverWindows, v => s.FloatOverWindows = v);
            case "taskbar": return TaskbarPage();
            case "widgets": return WidgetsPage();
            case "calendars": return CalendarsPage();
            case "automations": return AutomationsPage();
            case "accounts": return AccountsPage();
            default: return Lb.Caption("Nothing here yet.", 12.5, Lb.Txt2);
        }
    }

    private UIElement IslandPage()
    {
        var s = SettingsStore.Current;

        var shell = new LbSegmented(new[] { "Island", "Dock bar" }, s.Shell == ShellMode.Island ? 0 : 1);
        shell.Changed += i =>
        {
            var next = i == 0 ? ShellMode.Island : ShellMode.Dock;
            if (s.Shell == next) return;
            s.Shell = next;
            SettingsStore.Save();
            AppCommands.SwitchShellAction?.Invoke();
        };

        var gap = new LbSlider(0, 24, s.IslandGap, 240) { Step = 1 };
        var gapLabel = Lb.Text(Math.Round(s.IslandGap).ToString("0") + " px", 12, Lb.Txt2);
        gapLabel.MinWidth = 48;
        gapLabel.TextAlignment = TextAlignment.Right;
        gap.Changed += v =>
        {
            s.IslandGap = Math.Round(v);
            gapLabel.Text = Math.Round(v).ToString("0") + " px";
            Commit();
        };

        var alerts = new LbToggle();
        alerts.Set(s.UsageDropAlerts, false);
        alerts.Changed += v => { s.UsageDropAlerts = v; Commit(); };

        var threshold = new LbSlider(0.2, 10, s.UsageDropThreshold, 240) { Step = 0.2 };
        var thresholdLabel = Lb.Text(s.UsageDropThreshold.ToString("0.0") + "%", 12, Lb.Txt2);
        thresholdLabel.MinWidth = 48;
        thresholdLabel.TextAlignment = TextAlignment.Right;
        threshold.Changed += v =>
        {
            s.UsageDropThreshold = Math.Round(v, 1);
            thresholdLabel.Text = Math.Round(v, 1).ToString("0.0") + "%";
            Commit();
        };

        var huds = new LbToggle();
        huds.Set(s.IslandHuds, false);
        huds.Changed += v => { s.IslandHuds = v; Commit(); };

        return Lb.V(14,
            Lb.Section("Shell", Lb.Group(
                Lb.Row("Show as", shell, "The island is the Dynamic-Island panel at the top of the screen; the dock bar is the classic edge dock."))),
            Lb.Section("Island", Lb.Group(Lb.Row("Distance from the top", Lb.H(10, gap, gapLabel)))),
            Lb.Section("HUDs", Lb.Group(Lb.Row("Volume, brightness and battery HUDs", huds, "Slide these out of the island instead of the Windows OSD."))),
            Lb.Section("AI usage alerts", Lb.Group(
                Lb.Row("Announce when a quota goes down", alerts, "Shows the window, the new value and how much it fell."),
                Lb.Separator(),
                Lb.Row("Smallest change to announce", Lb.H(10, threshold, thresholdLabel)))));
    }
    private UIElement GeneralPage() => Lb.V(14, LaunchPage(), LanguagePage());

    private UIElement AppearancePage() => Lb.V(14,
        StylePage(),
        AccentPage(),
        AppearanceOptions());

    private UIElement AppearanceOptions()
    {
        var s = SettingsStore.Current;
        LbToggle MakeToggle(bool value, Action<bool> apply, bool rebuild = false)
        {
            var toggle = new LbToggle();
            toggle.Set(value, false);
            toggle.Changed += v => { apply(v); Commit(rebuild); };
            return toggle;
        }

        var icons = MakeToggle(s.ShowAppIcons, v => s.ShowAppIcons = v, rebuild: true);
        var names = MakeToggle(s.ShowAppNames, v => s.ShowAppNames = v, rebuild: true);
        var previews = MakeToggle(s.ShowWindowPreviews, v => s.ShowWindowPreviews = v);
        return Lb.Section("Dock contents", Lb.Group(
            Lb.Row("Show app icons", icons, "Add pinned and running apps to the dock."),
            Lb.Separator(),
            Lb.Row("Show app names", names, "Show each app's name beneath its icon."),
            Lb.Separator(),
            Lb.Row("Show window previews", previews, "Preview open windows when you hover over an app.")));
    }

    // ================================================================== generic pages

    private UIElement TogglePage(string section, string label, string? note, bool value, Action<bool> set,
        bool rebuild = false)
    {
        var toggle = new LbToggle();
        toggle.Set(value, false);
        toggle.Changed += v =>
        {
            set(v);
            Commit(rebuild);
        };
        return Lb.Section(section, Lb.Group(Lb.Row(label, toggle, note)));
    }

    private UIElement SegmentPage(string section, string label, string? note, string[] options, int index,
        Action<int> set, bool rebuild = false)
    {
        var seg = new LbSegmented(options, index);
        seg.Changed += i =>
        {
            set(i);
            Commit(rebuild);
        };
        return Lb.Section(section, Lb.Group(Lb.Row(label, seg, note)));
    }

    private UIElement SliderPage(string section, string label, double min, double max, double value, string unit,
        Action<double> set, bool rebuild = false, double step = 1)
    {
        var valueLabel = Lb.Text(Format(value, unit), 12, Lb.Txt2);
        valueLabel.MinWidth = 48;
        valueLabel.TextAlignment = TextAlignment.Right;

        var slider = new LbSlider(min, max, value, 240) { Step = step };
        slider.Changed += v =>
        {
            valueLabel.Text = Format(v, unit);
            set(v);
            Commit(rebuild);
        };

        var control = Lb.H(10, slider, valueLabel);
        return Lb.Section(section, Lb.Group(Lb.Row(label, control)));
    }

    private static string Format(double v, string unit) => unit switch
    {
        "px" => Math.Round(v).ToString("0") + " px",
        "×" => v.ToString("0.00") + "×",
        "%" => Math.Round(v).ToString("0") + "%",
        _ => v.ToString("0.##")
    };

    // ================================================================== appearance

    private UIElement SizePage()
    {
        var s = SettingsStore.Current;
        int index = s.Size switch { DockSize.S => 0, DockSize.L => 2, _ => 1 };
        var seg = new LbSegmented(new[] { "Small", "Medium", "Large" }, index);
        seg.Changed += i =>
        {
            s.Size = i switch { 0 => DockSize.S, 2 => DockSize.L, _ => DockSize.M };
            Commit(rebuildDock: true);
        };

        return Lb.V(14,
            Lb.Section("Dock size", Lb.Group(Lb.Row("Size", seg,
                "Size of the dock and its widgets. Vertical docks gain extra width for readability."))),
            Lb.Caption("The dock resizes immediately — no restart needed."));
    }

    private UIElement PositionPage()
    {
        var s = SettingsStore.Current;
        var edges = new[] { DockEdge.Bottom, DockEdge.Top, DockEdge.Left, DockEdge.Right };
        int index = Math.Max(0, Array.IndexOf(edges, s.Edge));
        var seg = new LbSegmented(new[] { "Bottom", "Top", "Left", "Right" }, index);
        seg.Changed += i =>
        {
            s.Edge = edges[Math.Clamp(i, 0, edges.Length - 1)];
            Commit(rebuildDock: true);
        };
        return Lb.Section("Dock position", Lb.Group(Lb.Row("Screen edge", seg,
            "Bottom and top dock horizontally; left and right dock vertically. Widget cards open on the opposite side of the bar.")));
    }

    private UIElement WidthPage()
    {
        var s = SettingsStore.Current;
        bool vertical = s.IsVertical;
        var seg = new LbSegmented(new[] { "Auto", vertical ? "Full height" : "Full width" }, s.FullWidth ? 1 : 0);
        seg.Changed += i =>
        {
            s.FullWidth = i == 1;
            Commit();
        };
        return Lb.Section(vertical ? "Dock length" : "Dock width", Lb.Group(Lb.Row(vertical ? "Length" : "Width", seg,
            vertical
                ? "Drag either end of the dock to set a custom length; double-click an end to reset. Full height stretches along the screen edge."
                : "Drag either end of the dock to set a custom width; double-click an end to reset. Full width stretches across the screen.")));
    }


    private UIElement MagnificationPage()
    {
        var s = SettingsStore.Current;

        var toggle = new LbToggle();
        toggle.Set(s.Magnification, false);
        toggle.Changed += v => { s.Magnification = v; Commit(); };

        var valueLabel = Lb.Text(s.MagnifyScale.ToString("0.00") + "×", 12, Lb.Txt2);
        valueLabel.MinWidth = 48;
        valueLabel.TextAlignment = TextAlignment.Right;
        var slider = new LbSlider(1.0, 2.0, s.MagnifyScale, 240) { Step = 0.05 };
        slider.Changed += v =>
        {
            s.MagnifyScale = Math.Round(v, 2);
            valueLabel.Text = v.ToString("0.00") + "×";
            Commit();
        };

        return Lb.V(14,
            Lb.Section("Magnification", Lb.Group(Lb.Row("Enable magnification", toggle))),
            Lb.Section("Strength", Lb.Group(Lb.Row("Scale", Lb.H(10, slider, valueLabel)))));
    }

    private UIElement DisplaysPage()
    {
        var s = SettingsStore.Current;
        string mode = (s.DisplayMode ?? "main").ToLowerInvariant();
        int index = mode switch { "all" => 1, "this" => 2, _ => 0 };
        var seg = new LbSegmented(new[] { "Main display", "All displays", "This display" }, index);
        seg.Changed += i =>
        {
            s.DisplayMode = i switch { 1 => "all", 2 => "this", _ => "main" };
            Commit();
        };
        return Lb.V(14,
            Lb.Section("Displays", Lb.Group(Lb.Row("Show on", seg,
                "Where the dock and its panels appear."))),
            Lb.Caption("Moving the dock to another display updates the bar immediately."));
    }

    private UIElement TaskbarPage()
    {
        var s = SettingsStore.Current;
        int index = s.Taskbar switch { TaskbarMode.Hidden => 1, TaskbarMode.AutoHide => 2, _ => 0 };
        var seg = new LbSegmented(new[] { "Off", "Hidden", "Auto-hide" }, index);
        seg.Changed += i =>
        {
            s.Taskbar = i switch { 1 => TaskbarMode.Hidden, 2 => TaskbarMode.AutoHide, _ => TaskbarMode.Off };
            try
            {
                if (s.Taskbar == TaskbarMode.Hidden) Core.Native.Win32.HideTaskbar();
                else Core.Native.Win32.ShowTaskbar();
            }
            catch (Exception ex) { Info(ex.Message); }
            Commit();
        };
        return Lb.V(14,
            Lb.Section("Windows taskbar", Lb.Group(Lb.Row("Windows taskbar", seg))),
            Lb.Caption("Hiding the Windows taskbar also hides Start and the system tray. " +
                       "Endbar restores it when it quits."));
    }

    private UIElement LanguagePage()
    {
        var langs = new[] { "System", "English", "Español", "Deutsch", "日本語", "简体中文" };
        var codes = new[] { "system", "en", "es", "de", "ja", "zh" };
        string current = GetPref("language", "system");
        int index = Math.Max(0, Array.IndexOf(codes, current));
        var seg = new LbSegmented(langs, index);
        seg.Changed += i =>
        {
            SetPref("language", codes[i]);
            Commit();
        };
        return Lb.V(14,
            Lb.Section("Language", Lb.Group(Lb.Row("Language", seg))),
            Lb.Caption("Languages are applied when Endbar restarts."));
    }

    // ================================================================== style

    private sealed record StylePreview(string Name, DockStyle Style);

    private static readonly StylePreview[] Styles =
    {
        new("Black", DockStyle.Black),
        new("White", DockStyle.White),
        new("Liquid Glass", DockStyle.Liquid),
        new("iOS Glass", DockStyle.Ios),
        new("Midnight", DockStyle.Midnight),
        new("Clear", DockStyle.Clear)
    };

    private UIElement StylePage()
    {
        var s = SettingsStore.Current;
        var wrap = new WrapPanel { Orientation = Orientation.Horizontal };
        foreach (var entry in Styles)
        {
            bool selected = s.Style == entry.Style;
            var card = StyleSwatch(entry, selected);
            card.MouseLeftButtonUp += (_, e) =>
            {
                e.Handled = true;
                s.Style = entry.Style;
                CommitTheme(rebuildDock: true);
            };
            wrap.Children.Add(card);
        }
        return Lb.V(14,
            Lb.Section("Dock style", wrap),
            Lb.Caption("Styles retint the dock, the widget picker and this window straight away. " +
                       "Glass styles sample the wallpaper behind the dock."));
    }

    private Border StyleSwatch(StylePreview entry, bool selected)
    {
        var (background, bar, barBorder) = StyleColors(entry.Style);
        var preview = new Border
        {
            Height = 78,
            CornerRadius = new CornerRadius(7),
            Background = background,
            ClipToBounds = true
        };
        Lb.Clip(preview, 7);

        var miniBar = new Border
        {
            Width = 118,
            Height = 22,
            CornerRadius = new CornerRadius(11),
            Background = bar,
            BorderBrush = barBorder,
            BorderThickness = new Thickness(1),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, 9)
        };
        var icons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        var iconColors = new[] { "#FF453A", "#30D158", "#0A84FF", "#FFD60A" };
        foreach (var hex in iconColors)
        {
            var dot = new Border
            {
                Width = 7,
                Height = 7,
                CornerRadius = new CornerRadius(2),
                Background = Lb.Hex(hex),
                Margin = new Thickness(2, 0, 2, 0)
            };
            icons.Children.Add(dot);
        }
        miniBar.Child = icons;
        preview.Child = miniBar;

        var label = Lb.Text(entry.Name, 12, selected ? Lb.Txt : Lb.Txt2,
            selected ? FontWeights.SemiBold : FontWeights.Normal, TextAlignment.Center);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.Margin = new Thickness(0, 7, 0, 0);

        var card = new Border
        {
            Width = 178,
            Margin = new Thickness(0, 0, 10, 10),
            Padding = new Thickness(6, 6, 6, 8),
            CornerRadius = new CornerRadius(10),
            BorderThickness = new Thickness(selected ? 2 : 1),
            BorderBrush = selected ? Lb.AccentBrush : Lb.B(Lb.LineKey),
            Cursor = Cursors.Hand,
            Child = Lb.V(0, preview, label)
        };
        Lb.Bg(card, Lb.CardKey);
        card.MouseEnter += (_, _) => { if (!selected) card.SetResourceReference(Border.BackgroundProperty, Lb.HoverKey); };
        card.MouseLeave += (_, _) => { if (!selected) card.SetResourceReference(Border.BackgroundProperty, Lb.CardKey); };
        return card;
    }

    private static (Brush Background, Brush Bar, Brush BarBorder) StyleColors(DockStyle style)
    {
        Color A(byte a, byte r, byte g, byte b) => Color.FromArgb(a, r, g, b);
        Brush Solid(Color c) => new SolidColorBrush(c);
        Brush Grad(string from, string to) => new LinearGradientBrush(
            Theme.ParseColor(from, Colors.Black), Theme.ParseColor(to, Colors.Black), 90);

        return style switch
        {
            DockStyle.Black => (Solid(Color.FromRgb(0x0D, 0x0D, 0x0E)),
                Solid(Color.FromRgb(0x16, 0x16, 0x17)), Solid(A(0x1A, 0xFF, 0xFF, 0xFF))),
            DockStyle.White => (Solid(Color.FromRgb(0xEC, 0xEC, 0xEF)),
                Solid(Color.FromRgb(0xFA, 0xFA, 0xFB)), Solid(A(0x16, 0x00, 0x00, 0x00))),
            DockStyle.Liquid => (Grad("#0C3C48", "#123B5A"),
                Solid(A(0x33, 0xFF, 0xFF, 0xFF)), Solid(A(0x66, 0xFF, 0xFF, 0xFF))),
            DockStyle.Ios => (Grad("#3B3468", "#1B2544"),
                Solid(A(0x6B, 0x32, 0x32, 0x36)), Solid(A(0x4D, 0xFF, 0xFF, 0xFF))),
            DockStyle.Midnight => (Grad("#080C16", "#101A2E"),
                Solid(A(0xF2, 0x10, 0x13, 0x1A)), Solid(A(0x29, 0x78, 0x96, 0xFF))),
            _ => (Grad("#123A44", "#0E2430"),
                Solid(A(0x22, 0xFF, 0xFF, 0xFF)), Solid(A(0x38, 0xFF, 0xFF, 0xFF)))
        };
    }

    // ================================================================== accent

    private UIElement AccentPage()
    {
        var s = SettingsStore.Current;
        string current = (s.Accent ?? "#0A84FF").ToUpperInvariant();
        var wrap = new WrapPanel { Orientation = Orientation.Horizontal };

        foreach (var hex in AccentPalette)
        {
            bool selected = string.Equals(current, hex.ToUpperInvariant(), StringComparison.OrdinalIgnoreCase);
            var dot = new Border
            {
                Width = 30,
                Height = 30,
                CornerRadius = new CornerRadius(15),
                Background = Lb.Hex(hex)
            };
            var ring = new Border
            {
                Width = 38,
                Height = 38,
                CornerRadius = new CornerRadius(19),
                BorderThickness = new Thickness(selected ? 2 : 1),
                BorderBrush = selected ? Lb.AccentBrush : Lb.B(Lb.LineKey),
                Padding = new Thickness(3),
                Child = dot,
                Cursor = Cursors.Hand
            };
            ring.MouseLeftButtonUp += (_, e) =>
            {
                e.Handled = true;
                s.Accent = hex;
                CommitTheme();
            };
            var cell = new StackPanel
            {
                Margin = new Thickness(0, 0, 12, 12),
                HorizontalAlignment = HorizontalAlignment.Left
            };
            cell.Children.Add(ring);
            wrap.Children.Add(cell);
        }

        var hexField = new LbTextField(current, "#0A84FF", 130, mono: true);
        var apply = Lb.AccentButton("Apply", () =>
        {
            var parsed = Theme.ParseColor(hexField.Text.Trim(), Colors.Transparent);
            if (parsed == Colors.Transparent) return;
            s.Accent = "#" + parsed.R.ToString("X2") + parsed.G.ToString("X2") + parsed.B.ToString("X2");
            CommitTheme();
        });

        return Lb.V(14,
            Lb.Section("Accent colour", wrap),
            Lb.Section("Custom", Lb.Group(Lb.Row("Hex value", Lb.H(8, hexField, apply)))),
            Lb.Caption("The accent tints selection, highlights and controls in every style."));
    }

    // ================================================================== widgets

    private UIElement WidgetsPage()
    {
        var s = SettingsStore.Current;
        var stack = new StackPanel();

        if (s.Widgets.Count == 0)
        {
            var empty = Lb.Caption("No widgets on the bar yet. Open the picker to add some.", 12.5, Lb.Txt2);
            empty.Margin = new Thickness(12, 12, 12, 12);
            stack.Children.Add(empty);
        }
        else
        {
            for (int i = 0; i < s.Widgets.Count; i++)
            {
                stack.Children.Add(WidgetRow(s.Widgets[i], i, s.Widgets.Count));
                if (i < s.Widgets.Count - 1) stack.Children.Add(Lb.Separator());
            }
        }

        var actions = Lb.H(10,
            Lb.AccentButton("Open picker", () =>
            {
                try { AppCommands.OpenPicker(); } catch (Exception ex) { Info(ex.Message); }
            }),
            Lb.Caption("Add, remove and preview every widget from the picker.", 12, Lb.Txt2));

        return Lb.V(14,
            Lb.Section("On the bar", Lb.Card(stack)),
            actions);
    }

    private UIElement WidgetRow(WidgetInstance instance, int index, int count)
    {
        string name;
        string category;
        try
        {
            var meta = WidgetCatalog.Registry.Meta(instance.Id);
            name = meta?.Name ?? instance.Id;
            category = meta != null ? WidgetCategories.NameOf(meta.Category) : "Widget";
        }
        catch
        {
            name = instance.Id;
            category = "Widget";
        }

        var label = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        label.Children.Add(Lb.Text(name, 13, Lb.Txt));
        label.Children.Add(Lb.Text(category, 11, Lb.Txt3));

        var up = Lb.IconButton(LbIcons.Mini("up", Lb.B(Lb.Txt2), 12), () => MoveWidget(index, -1), 26);
        var down = Lb.IconButton(LbIcons.Mini("down", Lb.B(Lb.Txt2), 12), () => MoveWidget(index, 1), 26);
        var remove = Lb.IconButton(LbIcons.Mini("trash", Lb.B(Lb.Txt2), 12), () => RemoveWidget(index), 26);
        remove.MouseEnter += (_, _) => remove.SetResourceReference(Border.BackgroundProperty, Lb.HoverKey);

        var buttons = Lb.H(2, up, down, remove);
        var row = new Grid { MinHeight = 46 };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        label.Margin = new Thickness(12, 6, 8, 6);
        row.Children.Add(label);
        buttons.Margin = new Thickness(0, 6, 8, 6);
        buttons.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(buttons, 1);
        row.Children.Add(buttons);
        return row;
    }

    private void MoveWidget(int index, int direction)
    {
        try
        {
            var list = SettingsStore.Current.Widgets;
            int target = index + direction;
            if (index < 0 || index >= list.Count || target < 0 || target >= list.Count) return;
            (list[index], list[target]) = (list[target], list[index]);
            Commit(rebuildDock: true);
            ShowPage("widgets");
        }
        catch (Exception ex) { Info(ex.Message); }
    }

    private void RemoveWidget(int index)
    {
        try
        {
            var list = SettingsStore.Current.Widgets;
            if (index < 0 || index >= list.Count) return;
            list.RemoveAt(index);
            Commit(rebuildDock: true);
            ShowPage("widgets");
        }
        catch (Exception ex) { Info(ex.Message); }
    }

    // ================================================================== calendars

    private UIElement CalendarsPage()
    {
        var s = SettingsStore.Current;
        var stack = new StackPanel();

        if (s.Calendars.Count == 0)
        {
            var empty = Lb.Caption("No calendars yet. Paste an iCal or webcal URL to subscribe.", 12.5, Lb.Txt2);
            empty.Margin = new Thickness(12, 12, 12, 12);
            stack.Children.Add(empty);
        }
        else
        {
            for (int i = 0; i < s.Calendars.Count; i++)
            {
                stack.Children.Add(CalendarRow(s.Calendars[i], i, s.Calendars.Count));
                if (i < s.Calendars.Count - 1) stack.Children.Add(Lb.Separator());
            }
        }

        var url = new LbTextField("", "https://example.com/calendar.ics", 330);
        var add = Lb.Button("Add calendar", () =>
        {
            string value = (url.Text ?? "").Trim();
            if (value.Length == 0) return;
            s.Calendars.Add(new CalendarSource
            {
                Name = "Calendar " + (s.Calendars.Count + 1),
                Url = value,
                Color = CalendarColors[s.Calendars.Count % CalendarColors.Length],
                Source = value.StartsWith("webcal", StringComparison.OrdinalIgnoreCase) ? "webcal" : "ical"
            });
            Commit();
            ShowPage("calendars");
        });

        return Lb.V(14,
            Lb.Section("iCal calendars", Lb.Card(stack)),
            Lb.Section("Add a calendar", Lb.Group(Lb.Row("Feed URL", Lb.H(10, url, add)))),
            Lb.Caption("Works with Google, Outlook, iCloud and any published .ics feed. " +
                       "Click a colour dot to cycle it."));
    }

    private UIElement CalendarRow(CalendarSource source, int index, int count)
    {
        var s = SettingsStore.Current;
        string color = string.IsNullOrWhiteSpace(source.Color) ? CalendarColors[index % CalendarColors.Length] : source.Color;

        var dot = new Border
        {
            Width = 16,
            Height = 16,
            CornerRadius = new CornerRadius(8),
            Background = Lb.Hex(color),
            VerticalAlignment = VerticalAlignment.Center,
            Cursor = Cursors.Hand
        };
        dot.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            int next = Array.IndexOf(CalendarColors, color);
            source.Color = CalendarColors[(next + 1 + CalendarColors.Length) % CalendarColors.Length];
            Commit();
            ShowPage("calendars");
        };

        var name = new LbTextField(source.Name, "Name", 150);
        name.Changed += text => source.Name = text;
        name.Committed += () => Commit();

        var url = new LbTextField(source.Url, "https://example.com/calendar.ics");
        url.Changed += text => source.Url = text;
        url.Committed += () => Commit();

        var remove = Lb.IconButton(LbIcons.Mini("trash", Lb.B(Lb.Txt2), 12), () =>
        {
            s.Calendars.Remove(source);
            Commit();
            ShowPage("calendars");
        }, 26);

        var row = new Grid { MinHeight = 42, Margin = new Thickness(0) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        dot.Margin = new Thickness(12, 0, 0, 0);
        row.Children.Add(dot);
        name.Margin = new Thickness(10, 6, 8, 6);
        Grid.SetColumn(name, 1);
        row.Children.Add(name);
        url.Margin = new Thickness(0, 6, 8, 6);
        Grid.SetColumn(url, 2);
        row.Children.Add(url);
        remove.Margin = new Thickness(0, 0, 8, 0);
        remove.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(remove, 3);
        row.Children.Add(remove);
        return row;
    }

    // ================================================================== automations

    private UIElement AutomationsPage()
    {
        var a = SettingsStore.Current.Automations;

        LbToggle Toggle(bool value, Action<bool> apply)
        {
            var t = new LbToggle();
            t.Set(value, false);
            t.Changed += v => { apply(v); Commit(); };
            return t;
        }

        var music = Toggle(a.PauseMusicBeforeMeeting, v => a.PauseMusicBeforeMeeting = v);
        var aiWarn = Toggle(a.WarnAiLimit, v => a.WarnAiLimit = v);
        var renewal = Toggle(a.RemindRenewal, v => a.RemindRenewal = v);
        var reviews = Toggle(a.ReviewToTodos, v => a.ReviewToTodos = v);

        var quiet = a.QuietHours ?? (a.QuietHours = new QuietHours());
        var quietOn = Toggle(quiet.Enabled, v => quiet.Enabled = v);

        var from = TimeField(quiet.From, text => quiet.From = text);
        var to = TimeField(quiet.To, text => quiet.To = text);

        return Lb.V(14,
            Lb.Section("Automations", Lb.Group(
                Lb.Row("Pause music before meetings", music),
                Lb.Row("Warn before an AI limit runs out", aiWarn),
                Lb.Row("Remind before a plan renews", renewal),
                Lb.Row("Review requests → to-dos", reviews))),
            Lb.Section("Quiet hours", Lb.Group(
                Lb.Row("Enable quiet hours", quietOn),
                Lb.Row("From", from),
                Lb.Row("To", to))),
            Lb.Caption("Quiet hours silence widget notifications between the two times."));
    }

    private UIElement TimeField(string value, Action<string> set)
    {
        var field = new LbTextField(value, "22:00", 82, mono: true);
        field.Changed += text => set(text ?? "");
        field.Committed += () =>
        {
            string normalized = NormalizeTime(field.Text);
            if (normalized != null)
            {
                if (field.Text != normalized) field.Text = normalized;
                set(normalized);
            }
            Commit();
        };
        return field;
    }

    private static string? NormalizeTime(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var parts = raw.Trim().Split(':');
        if (parts.Length != 2) return null;
        if (!int.TryParse(parts[0], out int h) || !int.TryParse(parts[1], out int m)) return null;
        if (h < 0 || h > 23 || m < 0 || m > 59) return null;
        return h.ToString("00") + ":" + m.ToString("00");
    }

    // ================================================================== accounts

    private UIElement AccountsPage()
    {
        var stack = new StackPanel();
        var aiButton = Lb.AccentButton("Configure AI agents…", () => SetupWindow.ShowSingleton());

        // Used vs left: swaps every AI tile's numbers, bars and wording.
        var usedButton = AiMeasureOption("Used", AiUsageMeasure.Used);
        var leftButton = AiMeasureOption("Left", AiUsageMeasure.Remaining);
        var measureRow = new StackPanel { Orientation = Orientation.Horizontal };
        usedButton.Margin = new Thickness(0, 0, 6, 0);
        measureRow.Children.Add(usedButton);
        measureRow.Children.Add(leftButton);

        var aiIntro = Lb.V(6,
            Lb.Text("AI usage accounts", 14, Lb.Txt, FontWeights.SemiBold),
            Lb.Caption("Sign in again, add or replace provider credentials, and refresh usage status for Claude, Codex, OpenCode Go and Antigravity.", 11, Lb.Txt3),
            Lb.Caption("Show AI quota as consumed or as still available:", 11, Lb.Txt3),
            measureRow,
            aiButton);
        stack.Children.Add(Lb.Card(aiIntro));
        stack.Children.Add(new Border { Height = 12 });
        for (int i = 0; i < Services.Length; i++)
        {
            var (id, name, hint) = Services[i];
            stack.Children.Add(AccountRow(id, name, hint));
            if (i < Services.Length - 1) stack.Children.Add(Lb.Separator());
        }

        return Lb.V(14,
            Lb.Section("Connected services", Lb.Card(stack)),
            Lb.Caption("Keys are stored locally in %APPDATA%\\Endbar\\settings.json and are only " +
                       "used to read the numbers your widgets show."));
    }

    /// <summary>One half of the AI measure switch; the active side is accent-filled.</summary>
    private Button AiMeasureOption(string text, AiUsageMeasure mode)
    {
        bool active = SettingsStore.Current.AiUsage == mode;
        var button = new Button
        {
            Content = Lb.Text(text, 11.5, active ? Lb.Txt : Lb.Txt2, FontWeights.Medium),
            Padding = new Thickness(12, 5, 12, 5),
            BorderThickness = new Thickness(0),
            Background = active ? Lb.B("Lb.Accent") : Lb.B("Lb.Hover"),
            Cursor = Cursors.Hand
        };
        button.Click += (_, _) =>
        {
            AiMeasure.Set(mode);
            AppCommands.RebuildDock();
            SettingsWindow.ShowSingleton();
        };
        return button;
    }

    private UIElement AccountRow(string service, string name, string hint)
    {
        EnsureAccount(service);
        string key = GetKey(service);

        var dot = new Ellipse
        {
            Width = 7,
            Height = 7,
            Fill = key.Length > 0 ? Lb.B("Lb.Green") : Lb.B("Lb.Text3"),
            VerticalAlignment = VerticalAlignment.Center
        };
        var statusText = Lb.Text(key.Length > 0 ? "Connected" : "Not connected", 11,
            key.Length > 0 ? Lb.Txt2 : Lb.Txt3);
        var status = Lb.H(5, dot, statusText);

        var title = new Grid();
        title.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        title.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var nameText = Lb.Text(name, 13, Lb.Txt, FontWeights.Medium);
        title.Children.Add(nameText);
        Grid.SetColumn(status, 1);
        title.Children.Add(status);

        var field = new LbTextField(key, "Paste your key…", 300, mono: true);
        field.Changed += text =>
        {
            SetKey(service, text ?? "");
            bool on = (text ?? "").Trim().Length > 0;
            dot.Fill = on ? Lb.B("Lb.Green") : Lb.B("Lb.Text3");
            statusText.Text = on ? "Connected" : "Not connected";
            statusText.Foreground = on ? Lb.B(Lb.Txt2) : Lb.B(Lb.Txt3);
        };
        field.Committed += () => Commit();

        var paste = Lb.Button("Paste key", () =>
        {
            try
            {
                string clip = (Clipboard.GetText() ?? "").Trim();
                if (clip.Length == 0) return;
                field.Text = clip;
                SetKey(service, clip);
                bool on = clip.Length > 0;
                dot.Fill = on ? Lb.B("Lb.Green") : Lb.B("Lb.Text3");
                statusText.Text = on ? "Connected" : "Not connected";
                Commit();
            }
            catch (Exception ex) { Info(ex.Message); }
        });

        var body = Lb.H(8, field, paste);
        var caption = Lb.Caption(hint, 11, Lb.Txt3);
        caption.Margin = new Thickness(0, 3, 0, 0);

        var cell = Lb.V(4, title, body, caption);
        cell.Margin = new Thickness(12, 10, 12, 10);
        return cell;
    }

    private static void EnsureAccount(string service)
    {
        try
        {
            var s = SettingsStore.Current;
            if (!s.Accounts.TryGetValue(service, out var dict))
                s.Accounts[service] = dict = new Dictionary<string, string>();
            _ = dict;
        }
        catch (Exception ex) { Info(ex.Message); }
    }

    private static string GetKey(string service)
    {
        try
        {
            return SettingsStore.Current.Accounts.TryGetValue(service, out var dict) &&
                   dict.TryGetValue("key", out var value)
                ? value ?? ""
                : "";
        }
        catch { return ""; }
    }

    private static void SetKey(string service, string value)
    {
        try
        {
            var s = SettingsStore.Current;
            if (!s.Accounts.TryGetValue(service, out var dict))
                s.Accounts[service] = dict = new Dictionary<string, string>();
            dict["key"] = value;
        }
        catch { }
    }

    // ================================================================== about / updates

    private UIElement AboutPage()
    {
        var s = SettingsStore.Current;
        var activation = s.Activation ?? (s.Activation = new Activation());

        var logo = LoadLogo(58);
        var heading = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        heading.Children.Add(Lb.Text("Endbar", 20, Lb.Txt, FontWeights.SemiBold));
        var version = Lb.Text("Version 1.2.19 · Windows 11", 12, Lb.Txt2);
        version.Margin = new Thickness(0, 3, 0, 0);
        heading.Children.Add(version);

        var header = Lb.H(14, logo, heading);

        var keyField = new LbTextField(activation.Key, "XXXX-XXXX-XXXX-XXXX", 220, mono: true);
        var status = Lb.Text(activation.Active ? "Activated" : "Not activated", 12,
            activation.Active ? Lb.Txt : Lb.Txt2);

        var activate = Lb.AccentButton("Activate", () =>
        {
            activation.Key = (keyField.Text ?? "").Trim();
            activation.Active = activation.Key.Length > 0;
            status.Text = activation.Active ? "Activated" : "Not activated";
            status.Foreground = activation.Active ? Lb.B(Lb.Txt) : Lb.B(Lb.Txt2);
            Commit();
        });

        var links = new StackPanel();
        links.Children.Add(LinkRow("Documentation", "https://Endbar.xyz/docs"));
        links.Children.Add(Lb.Separator());
        links.Children.Add(LinkRow("Changelog", "https://Endbar.xyz/changelog"));
        links.Children.Add(Lb.Separator());
        links.Children.Add(LinkRow("Send feedback", "mailto:hello@Endbar.xyz"));
        links.Children.Add(Lb.Separator());
        links.Children.Add(LinkRow("Website", "https://Endbar.xyz"));

        var updateStatus = Lb.Text("You're running the latest version.", 12, Lb.Txt2);
        var check = Lb.Button("Check for updates", () =>
        {
            updateStatus.Text = "Endbar 0.1.0 is the latest version.";
        });
        var updateRow = new StackPanel();
        updateRow.Children.Add(check);
        updateStatus.Margin = new Thickness(0, 7, 0, 0);
        updateRow.Children.Add(updateStatus);

        return Lb.V(14,
            Lb.Section("Endbar", Lb.Card(header, 12, new Thickness(16))),
            Lb.Caption("Endbar: live widgets that sit alongside the Windows taskbar."));
    }

    private UIElement LinkRow(string label, string url)
    {
        var open = Lb.Link("Open", () => Open(url));
        return Lb.Row(label, open);
    }

    /// <summary>Launch at startup, backed by the per-user Run key rather than a stored flag.</summary>
    private UIElement LaunchPage()
    {
        var s = SettingsStore.Current;
        bool actual = StartupRegistration.IsEnabled();
        if (s.LaunchAtStartup != actual) s.LaunchAtStartup = actual;

        var toggle = new LbToggle();
        toggle.Set(actual, false);
        var status = Lb.Text(actual ? "Endbar starts when you sign in." : "Endbar starts only when you open it.",
            11, Lb.Txt3);
        var command = StartupRegistration.RegisteredCommand();

        toggle.Changed += v =>
        {
            if (!StartupRegistration.Set(v))
            {
                status.Text = "Windows blocked the change. Try running Endbar once from its installed folder.";
                toggle.Set(StartupRegistration.IsEnabled(), false);
                return;
            }
            s.LaunchAtStartup = v;
            SettingsStore.Save();
            status.Text = v ? "Endbar starts when you sign in." : "Endbar starts only when you open it.";
        };

        var content = new StackPanel();
        content.Children.Add(Lb.Row("Start with Windows", toggle));
        var inner = new StackPanel();
        inner.Margin = new Thickness(12, 6, 12, 6);
        inner.Children.Add(status);
        if (command is { Length: > 0 })
        {
            var hint = Lb.Caption("Runs: " + command, 10, Lb.Txt3);
            hint.TextTrimming = TextTrimming.CharacterEllipsis;
            inner.Children.Add(hint);
        }
        content.Children.Add(inner);

        return Lb.V(14,
            Lb.Section("General", Lb.Card(content)),
            Lb.Caption("The entry lives in HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Run and " +
                       "needs no administrator rights."));
    }

    /// <summary>Real update page: current version, source, state and the notes for the latest release.</summary>
    private UIElement UpdatesPage()
    {
        var updates = UpdateService.I;
        var s = SettingsStore.Current;

        var current = Lb.Row("Current version", Lb.Text("Endbar " + updates.Current, 12.5, Lb.Txt2));
        var source = new TextBox
        {
            Text = s.UpdateManifestUrl,
            Margin = new Thickness(0, 4, 0, 0),
            Padding = new Thickness(8, 5, 8, 5),
            FontFamily = new FontFamily("Cascadia Mono, Consolas")
        };
        source.LostFocus += (_, _) =>
        {
            s.UpdateManifestUrl = (source.Text ?? "").Trim();
            SettingsStore.Save();
        };

        var status = Lb.Text(UpdateText(), 12, Lb.Txt2);
        status.TextWrapping = TextWrapping.Wrap;
        status.Margin = new Thickness(0, 8, 0, 0);

        var notes = new StackPanel();
        void FillNotes()
        {
            notes.Children.Clear();
            var release = updates.Available ?? updates.Latest;
            if (release is null || release.Notes.Count == 0) return;
            notes.Children.Add(Lb.Text($"What's new in {release.Version}", 12.5, Lb.Txt, FontWeights.SemiBold));
            foreach (var note in release.Notes)
            {
                var line = Lb.Text("•  " + note, 11, Lb.Txt2);
                line.TextWrapping = TextWrapping.Wrap;
                line.Margin = new Thickness(0, 3, 0, 0);
                notes.Children.Add(line);
            }
        }

        var openWindow = Lb.AccentButton("Open updater", () => UpdateWindow.ShowSingleton());
        var check = Lb.Button("Check now", () => { updates.Check(force: true); });
        var buttons = Lb.H(8, openWindow, check);

        void Refresh()
        {
            status.Text = UpdateText();
            FillNotes();
        }

        UpdateService.I.Changed += Refresh;
        notes.Unloaded += (_, _) => UpdateService.I.Changed -= Refresh;

        var content = new StackPanel();
        content.Margin = new Thickness(12, 10, 12, 12);
        content.Children.Add(current);
        content.Children.Add(Lb.Separator());
        content.Children.Add(Lb.Text("Update source override (leave empty for the release default)", 11, Lb.Txt3));
        content.Children.Add(source);
        content.Children.Add(status);
        content.Children.Add(buttons);
        content.Children.Add(new Border { Height = 10 });
        content.Children.Add(notes);

        FillNotes();
        if (updates.State is UpdateState.Unknown) updates.Check();

        return Lb.V(14,
            Lb.Section("Updates", Lb.Card(content)),
            Lb.Caption("The app checks this file, downloads the build for your platform and swaps it in " +
                       "after a restart."));
    }

    private static string UpdateText() => UpdateService.I.State switch
    {
        UpdateState.Checking => "Checking for updates…",
        UpdateState.UpToDate => $"Endbar {UpdateService.I.Current} is the newest version.",
        UpdateState.Available => $"Version {UpdateService.I.Available!.Version} is available.",
        UpdateState.Downloading => $"Downloading… {UpdateService.I.DownloadProgress:0}%",
        UpdateState.ReadyToInstall => "Downloaded. Use Update and restart.",
        UpdateState.Failed => "Update check failed: " + (UpdateService.I.Error ?? "unknown error"),
        _ => UpdateService.I.Error ?? "No update source configured yet."
    };
    private static FrameworkElement LoadLogo(double size)
    {
        var host = new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(13),
            BorderThickness = new Thickness(1),
            BorderBrush = Lb.B(Lb.LineKey),
            ClipToBounds = true
        };
        try
        {
            var bmp = new System.Windows.Media.Imaging.BitmapImage();
            bmp.BeginInit();
            bmp.UriSource = new Uri("pack://application:,,,/resources/logo-128.png", UriKind.Absolute);
            bmp.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            bmp.EndInit();
            bmp.Freeze();
            host.Background = new ImageBrush(bmp) { Stretch = Stretch.UniformToFill };
        }
        catch
        {
            host.Background = Lb.AccentBrush;
        }
        return host;
    }

    private static void Open(string url)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url)
            {
                UseShellExecute = true
            });
        }
        catch (Exception ex) { Info(ex.Message); }
    }

    // ================================================================== preferences

    private static string GetPref(string key, string fallback)
    {
        try
        {
            return SettingsStore.Current.Accounts.TryGetValue("_ui", out var dict) &&
                   dict.TryGetValue(key, out var value) && !string.IsNullOrEmpty(value)
                ? value
                : fallback;
        }
        catch { return fallback; }
    }

    private static void SetPref(string key, string value)
    {
        try
        {
            var s = SettingsStore.Current;
            if (!s.Accounts.TryGetValue("_ui", out var dict))
                s.Accounts["_ui"] = dict = new Dictionary<string, string>();
            dict[key] = value;
        }
        catch { }
    }
}





