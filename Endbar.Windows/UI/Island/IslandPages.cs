using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Endbar.Core;
using Endbar.Core.Accounts;
using Endbar.Core.Island;
using Endbar.Core.Media;
using Endbar.UI.Widgets;

namespace Endbar.UI.Island;

/// <summary>What a page may ask the shell to do.</summary>
public interface IIslandActions
{
    void ShowPage(string id);
    void Collapse();
    void OpenPalette();
    void Toast(string title, string subtitle);
    void ShowHud(HudKind kind, double value, string? text = null);
    void ShowUsagePage();
}

/// <summary>One tab of the island panel.</summary>
public interface IIslandPage
{
    string Id { get; }
    string Title { get; }
    string Glyph { get; }
    double PreferredHeight { get; }
    FrameworkElement View { get; }
    void Activate();
    void Deactivate();
    void Refresh(AppRuntime rt);
}

public static class IslandActions
{
    public static IIslandActions? Current { get; set; }
}

public enum HudKind { Volume, Brightness, Battery }

/// <summary>Small builders pages share.</summary>
public static class IslandUi
{
    public static Border RoundButton(string label, Brush fill, Brush foreground, Action onClick, double height = 27, double padX = 12, double radius = 999)
    {
        var text = IslandPalette.Txt(label, 11.5, foreground, FontWeights.SemiBold);
        text.TextAlignment = TextAlignment.Center;
        var border = new Border
        {
            Height = height,
            CornerRadius = new CornerRadius(radius),
            Background = fill,
            Padding = new Thickness(padX, 0, padX, 0),
            Child = text,
            Cursor = Cursors.Hand,
            SnapsToDevicePixels = true,
            VerticalAlignment = VerticalAlignment.Center
        };
        border.MouseLeftButtonDown += (_, e) => { e.Handled = true; onClick(); };
        border.MouseEnter += (_, _) => border.Opacity = 0.88;
        border.MouseLeave += (_, _) => border.Opacity = 1;
        return border;
    }

    public static Border IconButton(string glyph, Action onClick, double size = 30, double icon = 15, Brush? wash = null, string tip = "")
    {
        var button = new IslandButton(IslandGlyphs.Icon(glyph, icon, IslandPalette.Text, 1.5), onClick, size, true, wash);
        if (tip.Length > 0) button.ToolTip = tip;
        return button;
    }

    public static StackPanel Row(params UIElement[] children)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (var child in children) row.Children.Add(child);
        return row;
    }

    public static Grid Spacer()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        return grid;
    }

    public static Grid TwoColumns(UIElement left, UIElement right, double gap = 8)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(left, 0);
        Grid.SetColumn(right, 1);
        if (left is FrameworkElement l) l.Margin = new Thickness(0, 0, gap, 0);
        grid.Children.Add(left);
        grid.Children.Add(right);
        return grid;
    }

    public static ScrollViewer Scroll(FrameworkElement content)
    {
        return new ScrollViewer
        {
            Content = content,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            PanningMode = PanningMode.VerticalOnly,
            Focusable = false,
            Padding = new Thickness(0, 0, 4, 0)
        };
    }

    public static string Clock(DateTime now, bool twelveHour) => now.ToString(twelveHour ? "h:mm" : "HH:mm");
    public static string AmPm(DateTime now, bool twelveHour) => twelveHour ? now.ToString("tt").ToLowerInvariant() : "";
    public static string Greeting(DateTime now) => now.Hour switch
    {
        < 5 => "Still up",
        < 12 => "Good morning",
        < 18 => "Good afternoon",
        < 22 => "Good evening",
        _ => "Good night"
    };
}

// ---------------------------------------------------------------------------------------------
// Home
// ---------------------------------------------------------------------------------------------

public sealed class HomePage : IIslandPage
{
    private readonly Grid _view;
    private readonly TextBlock _greeting;
    private readonly TextBlock _date;
    private readonly TextBlock _batteryText;
    private readonly TextBlock _cpuText;
    private readonly StackPanel _live;
    private readonly StackPanel _next;
    private readonly StackPanel _tasks;
    private readonly TextBlock _screenTimeText;
    private readonly TextBlock _tasksCountText;
    private readonly TextBlock _aiGlanceText;
    private readonly UsageMeter _aiGlanceMeter;
    private readonly TextBlock _aiSection;
    private readonly TextBlock _weatherTemp;
    private readonly TextBlock _weatherCondition;
    private readonly TextBlock _weatherCity;

    public string Id => "home";
    public string Title => "Home";
    public string Glyph => IslandGlyphs.Home;
    public double PreferredHeight => 358;
    public FrameworkElement View => _view;

    public HomePage()
    {
        _view = new Grid();
        _view.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _view.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _view.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // ---------------------------------------------------------------- header
        var head = new Grid();
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var greetStack = new StackPanel();
        _greeting = IslandPalette.Txt("Good evening", 19, IslandPalette.Text, FontWeights.SemiBold);
        _date = IslandPalette.Txt("", 11, IslandPalette.Text2, FontWeights.Medium);
        _date.Margin = new Thickness(0, 1, 0, 0);
        greetStack.Children.Add(_greeting);
        greetStack.Children.Add(_date);
        Grid.SetColumn(greetStack, 0);
        head.Children.Add(greetStack);

        var chips = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        _batteryText = IslandPalette.Txt("AC", 11.5, IslandPalette.Text, FontWeights.SemiBold);
        chips.Children.Add(StatChip(IslandGlyphs.Battery, _batteryText));
        _cpuText = IslandPalette.Txt("0%", 11.5, IslandPalette.Text, FontWeights.SemiBold);
        var cpuChip = StatChip(IslandGlyphs.Cpu, _cpuText);
        cpuChip.Margin = new Thickness(6, 0, 0, 0);
        chips.Children.Add(cpuChip);
        Grid.SetColumn(chips, 1);
        head.Children.Add(chips);
        Grid.SetRow(head, 0);
        _view.Children.Add(head);

        // ---------------------------------------------------------------- body
        var body = new Grid { Margin = new Thickness(0, 12, 0, 0) };
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var left = new StackPanel();
        _live = new StackPanel();
        left.Children.Add(SectionCard("LIVE", _live));
        _next = new StackPanel();
        var nextCard = SectionCard("UP NEXT", _next);
        nextCard.Margin = new Thickness(0, 8, 0, 0);
        left.Children.Add(nextCard);
        _tasks = new StackPanel();
        _tasksCountText = IslandPalette.Txt("", 9.5, IslandPalette.Text3, FontWeights.Medium);
        _tasksCountText.HorizontalAlignment = HorizontalAlignment.Right;
        var tasksCard = SectionCard("TOP TASKS", _tasks, _tasksCountText);
        tasksCard.Margin = new Thickness(0, 8, 0, 0);
        left.Children.Add(tasksCard);
        Grid.SetColumn(left, 0);
        body.Children.Add(left);

        var right = new StackPanel { Width = 196, Margin = new Thickness(10, 0, 0, 0) };

        var weather = IslandPalette.Surface(null, 13, 11);
        var weatherStack = new StackPanel();
        weather.Child = weatherStack;
        var weatherTop = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        _weatherTemp = IslandPalette.Num("—", 22, IslandPalette.Text);
        weatherTop.Children.Add(_weatherTemp);
        var weatherMeta = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(9, 0, 0, 0) };
        _weatherCondition = IslandPalette.Txt("Weather", 10.5, IslandPalette.Text2, FontWeights.Medium);
        _weatherCity = IslandPalette.Txt("", 9.5, IslandPalette.Text3);
        weatherMeta.Children.Add(_weatherCondition);
        weatherMeta.Children.Add(_weatherCity);
        weatherTop.Children.Add(weatherMeta);
        weatherStack.Children.Add(weatherTop);
        right.Children.Add(weather);

        var screen = IslandPalette.Surface(null, 13, 11);
        var screenStack = new StackPanel();
        screen.Child = screenStack;
        screenStack.Children.Add(IslandPalette.Section("SCREEN TIME"));
        _screenTimeText = IslandPalette.Num("0m", 17, IslandPalette.Text);
        _screenTimeText.Margin = new Thickness(0, 3, 0, 0);
        screenStack.Children.Add(_screenTimeText);
        screen.Margin = new Thickness(0, 8, 0, 0);
        right.Children.Add(screen);


        var ai = IslandPalette.Surface(null, 13, 11);
        var aiStack = new StackPanel();
        ai.Child = aiStack;
        _aiSection = IslandPalette.Section("AI USAGE");
        aiStack.Children.Add(_aiSection);
        _aiGlanceText = IslandPalette.Num("—", 16, IslandPalette.Text);
        _aiGlanceText.Margin = new Thickness(0, 3, 0, 0);
        aiStack.Children.Add(_aiGlanceText);
        _aiGlanceMeter = new UsageMeter { Height = 5, Thickness = 5, CornerRadius = 2.5, ShowMarker = false };
        var meterHost = new Grid { Height = 5, Margin = new Thickness(0, 7, 0, 0) };
        meterHost.Children.Add(_aiGlanceMeter);
        aiStack.Children.Add(meterHost);
        ai.Margin = new Thickness(0, 8, 0, 0);
        ai.Cursor = Cursors.Hand;
        ai.MouseLeftButtonDown += (_, e) => { e.Handled = true; IslandActions.Current?.ShowUsagePage(); };
        right.Children.Add(ai);

        Grid.SetColumn(right, 1);
        body.Children.Add(right);
        Grid.SetRow(body, 1);
        _view.Children.Add(body);

        // ---------------------------------------------------------------- footer
        var actions = new Grid { Margin = new Thickness(0, 12, 0, 0) };
        actions.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        actions.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var hint = IslandPalette.Txt("Ctrl+Alt+K for everything", 9.5, IslandPalette.Text3, FontWeights.Medium);
        Grid.SetColumn(hint, 0);
        actions.Children.Add(hint);

        var quick = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        quick.Children.Add(IslandUi.IconButton(IslandGlyphs.Timer, () => IslandActions.Current?.ShowPage("focus"), 32, 15, null, "Focus timer"));
        quick.Children.Add(IslandUi.IconButton(IslandGlyphs.Bolt, () => { KeepAwake.Toggle(); IslandActions.Current?.Toast("Keep awake", KeepAwake.Label); }, 32, 15, null, "Keep awake"));
        quick.Children.Add(IslandUi.IconButton(IslandGlyphs.Folder, () => IslandActions.Current?.ShowPage("shelf"), 32, 15, null, "File shelf"));
        quick.Children.Add(IslandUi.IconButton(IslandGlyphs.Search, () => IslandActions.Current?.OpenPalette(), 32, 14, null, "Command palette"));
        quick.Children.Add(IslandUi.IconButton(IslandGlyphs.Settings, () => AppCommands.OpenSettings(), 32, 15, null, "Settings"));
        foreach (FrameworkElement child in quick.Children) child.Margin = new Thickness(6, 0, 0, 0);
        Grid.SetColumn(quick, 1);
        actions.Children.Add(quick);

        Grid.SetRow(actions, 2);
        _view.Children.Add(actions);
    }

    private static Border StatChip(string glyph, TextBlock text)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var icon = IslandGlyphs.Icon(glyph, 14, IslandPalette.Text2, 1.3);
        icon.Margin = new Thickness(0, 0, 6, 0);
        row.Children.Add(icon);
        row.Children.Add(text);
        var chip = IslandPalette.Chip(row, IslandPalette.Card, 9, new Thickness(9, 4, 10, 4));
        chip.BorderBrush = IslandPalette.Line;
        chip.BorderThickness = new Thickness(0.7);
        return chip;
    }

    private static Border SectionCard(string title, StackPanel content, TextBlock? right = null)
    {
        var stack = new StackPanel();
        var head = new Grid { Margin = new Thickness(0, 0, 0, 5) };
        head.Children.Add(IslandPalette.Section(title));
        if (right != null) head.Children.Add(right);
        stack.Children.Add(head);
        stack.Children.Add(content);
        return IslandPalette.Surface(stack, 13, 11);
    }

    public void Activate() => Refresh(AppRuntime.I);
    public void Deactivate() { }

    public void Refresh(AppRuntime rt)
    {
        var now = rt.Now;
        _greeting.Text = IslandUi.Greeting(now);
        _date.Text = now.ToString("dddd · MMM d");

        var battery = rt.System.Battery;
        _batteryText.Text = battery.HasBattery ? battery.Percent + "%" : "AC";
        _batteryText.Foreground = battery.HasBattery && battery.Percent <= 20 && !battery.Charging
            ? IslandPalette.Orange
            : IslandPalette.Text;
        _cpuText.Text = Math.Round(rt.System.CpuLoad) + "%";

        RefreshLive(rt);
        RefreshNext(rt);
        RefreshTasks(rt);
        RefreshGlance(rt);
        RefreshWeather();
    }

    private void RefreshLive(AppRuntime rt)
    {
        var rows = new List<UIElement>();
        var media = rt.Media.Current;
        if (media.HasTrack)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var art = new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(9), Margin = new Thickness(0, 0, 9, 0), Background = IslandPalette.Track };
            if (media.Art != null) art.Background = new ImageBrush(media.Art) { Stretch = Stretch.UniformToFill };
            row.Children.Add(art);
            var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            texts.Children.Add(IslandPalette.Txt(media.Title, 12, IslandPalette.Text, FontWeights.SemiBold));
            texts.Children.Add(IslandPalette.Txt(string.IsNullOrWhiteSpace(media.Artist) ? media.App : media.Artist, 10.5, IslandPalette.Text2));
            row.Children.Add(texts);
            rows.Add(Clickable(row, "music"));
        }
        if (TimeHub.PomoRunning)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var glyph = IslandGlyphs.Icon(IslandGlyphs.Timer, 15, IslandPalette.Accent, 1.5);
            glyph.Margin = new Thickness(2, 0, 9, 0);
            row.Children.Add(glyph);
            var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            texts.Children.Add(IslandPalette.Txt(TimeHub.OnBreak ? "Break" : "Focus session", 12, IslandPalette.Text, FontWeights.SemiBold));
            texts.Children.Add(IslandPalette.Txt(TimeSpan.FromSeconds(TimeHub.PomoLeft(rt.Now)).ToString(@"mm\:ss") + " left", 10.5, IslandPalette.Text2));
            row.Children.Add(texts);
            rows.Add(Clickable(row, "focus"));
        }

        while (_live.Children.Count > 0) _live.Children.RemoveAt(0);
        if (rows.Count == 0) _live.Children.Add(IslandPalette.Txt("Nothing running", 11.5, IslandPalette.Text3));
        else foreach (var row in rows) _live.Children.Add(row);
    }

    private static FrameworkElement Clickable(UIElement content, string page)
    {
        var border = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(0, 2, 0, 2), Child = content, Cursor = Cursors.Hand, Background = Brushes.Transparent };
        border.MouseEnter += (_, _) => border.Background = IslandPalette.Hover;
        border.MouseLeave += (_, _) => border.Background = Brushes.Transparent;
        border.MouseLeftButtonDown += (_, e) => { e.Handled = true; IslandActions.Current?.ShowPage(page); };
        return border;
    }

    private void RefreshNext(AppRuntime rt)
    {
        _next.Children.Clear();
        var upcoming = rt.Calendar.ForDay(rt.Now.Date)
            .Where(e => e.End >= rt.Now)
            .OrderBy(e => e.Start)
            .Take(2)
            .ToList();
        if (upcoming.Count == 0)
        {
            _next.Children.Add(IslandPalette.Txt("Nothing else today", 11, IslandPalette.Text3));
            return;
        }
        foreach (var evt in upcoming)
        {
            var row = new Grid { Margin = new Thickness(0, 0, 0, 5) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.Children.Add(new Border { CornerRadius = new CornerRadius(2), Background = new SolidColorBrush(evt.Color), Margin = new Thickness(0, 2, 0, 2) });
            var time = IslandPalette.Txt(evt.AllDay ? "All day" : evt.Start.ToString("HH:mm"), 10.5, IslandPalette.Text2, FontWeights.Medium);
            time.Margin = new Thickness(9, 0, 9, 0);
            Grid.SetColumn(time, 1);
            row.Children.Add(time);
            var title = IslandPalette.Txt(evt.Title, 11, IslandPalette.Text, FontWeights.Medium);
            Grid.SetColumn(title, 2);
            row.Children.Add(title);
            var left = evt.Start - rt.Now;
            var countdown = IslandPalette.Txt(left.TotalMinutes < 1 ? "now" : left.TotalHours < 1 ? (int)left.TotalMinutes + "m" : (int)left.TotalHours + "h " + left.Minutes + "m", 9.5, IslandPalette.Text3, FontWeights.Medium);
            Grid.SetColumn(countdown, 3);
            row.Children.Add(countdown);
            _next.Children.Add(row);
        }
    }

    private void RefreshTasks(AppRuntime rt)
    {
        _tasks.Children.Clear();
        var open = rt.Todos.Items.Where(t => !t.Done).Take(2).ToList();
        if (open.Count == 0)
        {
            _tasks.Children.Add(IslandPalette.Txt("All clear", 11, IslandPalette.Text3));
            return;
        }
        foreach (var todo in open)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4), VerticalAlignment = VerticalAlignment.Center };
            var box = new Border
            {
                Width = 14,
                Height = 14,
                CornerRadius = new CornerRadius(4),
                BorderBrush = IslandPalette.Alpha(Colors.White, 0.28),
                BorderThickness = new Thickness(1.2),
                Margin = new Thickness(0, 0, 8, 0),
                Cursor = Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center
            };
            var captured = todo;
            box.MouseLeftButtonDown += (_, e) => { e.Handled = true; rt.Todos.Toggle(captured.Id); RefreshTasks(rt); };
            row.Children.Add(box);
            row.Children.Add(IslandPalette.Txt(todo.Text, 11, IslandPalette.Text2, FontWeights.Medium));
            _tasks.Children.Add(row);
        }
    }

    private void RefreshGlance(AppRuntime rt)
    {
        var screen = TimeSpan.FromSeconds(rt.ScreenTime.TodaySeconds);
        _screenTimeText.Text = screen.TotalHours >= 1
            ? (int)screen.TotalHours + "h " + screen.Minutes + "m"
            : (int)screen.TotalMinutes + "m";
        _tasksCountText.Text = rt.Todos.OpenCount.ToString("0") + " open";

        var readings = AiUsageWatcher.I.Readings.Count > 0 ? AiUsageWatcher.I.Readings : AiUsageWatcher.I.Build();
        var top = readings.Where(r => r.Connected).OrderByDescending(r => r.Consumed).FirstOrDefault();
        if (top == null)
        {
            _aiGlanceText.Text = "—";
            _aiGlanceMeter.Jump(0);
            return;
        }
        double display = AiMeasure.FromUsed(top.Consumed);
        _aiGlanceText.Text = AiMeasure.Text(display);
        _aiSection.Text = "AI USAGE · " + top.Provider.ToUpperInvariant();
        _aiGlanceMeter.Present(Math.Clamp(display, 0, 100));
        _aiGlanceMeter.FillBrush = IslandPalette.MeasureFill;
    }

    private void RefreshWeather()
    {
        try
        {
            var weather = WeatherService.I;
            if (!weather.IsLive)
            {
                _weatherTemp.Text = "—";
                _weatherCondition.Text = "No weather";
                _weatherCity.Text = "set a city in Settings";
                return;
            }
            _weatherTemp.Text = weather.TempText;
            _weatherCondition.Text = weather.Condition;
            _weatherCity.Text = weather.City + " · " + weather.RangeText;
        }
        catch { }
    }
}

// AI usage
// ---------------------------------------------------------------------------------------------

public sealed class AiPage : IIslandPage
{
    private readonly Grid _root;
    private readonly ScrollViewer _view;
    private readonly StackPanel _list;
    private TextBlock _age = null!;

    public string Id => "ai";
    public string Title => "AI usage";
    public string Glyph => IslandGlyphs.Sparkle;
    public double PreferredHeight => 402;
    public FrameworkElement View => _root;

    public AiPage()
    {
        _root = new Grid();
        _root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var toolbar = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        toolbar.Children.Add(IslandPalette.Section("QUOTA WINDOWS"));

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        _age = IslandPalette.Txt("", 9, IslandPalette.Text3, FontWeights.Medium);
        _age.Margin = new Thickness(0, 0, 8, 0);
        _age.VerticalAlignment = VerticalAlignment.Center;
        buttons.Children.Add(_age);
        buttons.Children.Add(IslandUi.IconButton("M10 3.6 A6.4 6.4 0 1 1 5.2 5.6 M10 6.6 V10.2 M10 3.2 V5.4",
            () => { AiUsageWatcher.I.RefreshNow(); Refresh(AppRuntime.I); }, 26, 13, null, "Refresh now"));
        var accounts = IslandUi.RoundButton("Accounts…", IslandPalette.Alpha(Colors.White, 0.08), IslandPalette.Text2,
            () => SetupWindow.ShowSingleton(), 24, 10);
        accounts.Margin = new Thickness(0, 0, 6, 0);
        buttons.Children.Add(accounts);
        buttons.Children.Add(IslandUi.IconButton(IslandGlyphs.Settings, () => AppCommands.OpenSettings(), 26, 13, null, "Settings"));
        Grid.SetColumn(buttons, 1);
        toolbar.Children.Add(buttons);
        _root.Children.Add(toolbar);

        _list = new StackPanel();
        _view = IslandUi.Scroll(_list);
        Grid.SetRow(_view, 1);
        _root.Children.Add(_view);
    }

    public void Activate()
    {
        // Opening the tab is the moment the numbers must be true: read every provider now instead
        // of showing a snapshot that can be a couple of minutes old.
        AiUsageWatcher.I.RefreshNow();
        Refresh(AppRuntime.I);
    }
    public void Deactivate() { }

    public void Refresh(AppRuntime rt)
    {
        var fetched = ClaudeUsage.I.Snapshot.FetchedAt;
        _age.Text = fetched == DateTime.MinValue ? "" : Age(DateTime.UtcNow - fetched);
        var readings = AiUsageWatcher.I.Readings.Count > 0 ? AiUsageWatcher.I.Readings : AiUsageWatcher.I.Build();
        if (readings.Count == 0)
        {
            _list.Children.Clear();
            var empty = new StackPanel { Margin = new Thickness(0, 30, 0, 0) };
            var glyph = IslandGlyphs.Icon(IslandGlyphs.Sparkle, 26, IslandPalette.Text3, 1.2);
            glyph.HorizontalAlignment = HorizontalAlignment.Center;
            empty.Children.Add(glyph);
            var text = IslandPalette.Txt("No AI account connected", 14, IslandPalette.Text, FontWeights.SemiBold);
            text.HorizontalAlignment = HorizontalAlignment.Center;
            text.Margin = new Thickness(0, 10, 0, 4);
            empty.Children.Add(text);
            var hint = IslandPalette.Txt("Sign in to Claude Code, Codex or Antigravity — the island picks the windows up on its own.", 11, IslandPalette.Text3);
            hint.HorizontalAlignment = HorizontalAlignment.Center;
            hint.TextAlignment = TextAlignment.Center;
            hint.TextWrapping = TextWrapping.Wrap;
            hint.MaxWidth = 330;
            empty.Children.Add(hint);

            var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 14, 0, 0) };
            actions.Children.Add(IslandUi.RoundButton("Set up accounts…", IslandPalette.Accent, Brushes.White,
                () => SetupWindow.ShowSingleton(), 28, 14));
            var settings = IslandUi.RoundButton("Settings…", IslandPalette.Alpha(Colors.White, 0.08), IslandPalette.Text,
                () => AppCommands.OpenSettings(), 28, 14);
            settings.Margin = new Thickness(8, 0, 0, 0);
            actions.Children.Add(settings);
            empty.Children.Add(actions);

            _list.Children.Add(empty);
            return;
        }

        // Rebuild only when the set of windows changed; otherwise update in place so the bars
        // keep their animation rather than restarting every second.
        var signature = string.Join("|", readings.Select(r => r.Key));
        if (!Equals(_list.Tag, signature))
        {
            _list.Tag = signature;
            _list.Children.Clear();
            foreach (var group in readings.GroupBy(r => r.Provider))
                _list.Children.Add(BuildProvider(group.Key, group.ToList()));
        }

        foreach (var row in FindRows(_list))
            row.Update(readings.FirstOrDefault(r => r.Key == row.Key));
    }

    private static IEnumerable<AiRowView> FindRows(DependencyObject root)
    {
        int count = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is AiRowView row) yield return row;
            foreach (var nested in FindRows(child)) yield return nested;
        }
    }

    private FrameworkElement BuildProvider(string provider, List<UsageReading> readings)
    {
        var card = IslandPalette.Surface(null, 16, 13);
        var stack = new StackPanel();
        card.Child = stack;

        var header = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 9) };
        var brand = AiBrands.Badge(readings[0].Brand, 22);
        brand.Margin = new Thickness(0, 0, 9, 0);
        header.Children.Add(brand);
        header.Children.Add(IslandPalette.Txt(provider, 12.5, IslandPalette.Text, FontWeights.SemiBold));
        var plan = PlanLabel(readings[0].Brand);
        if (plan == provider) plan = "";
        if (!string.IsNullOrWhiteSpace(plan))
        {
            var planChip = IslandPalette.Chip(IslandPalette.Txt(plan, 9.5, IslandPalette.Text2, FontWeights.Medium), IslandPalette.Alpha(Colors.White, 0.06), 6, new Thickness(6, 1.5, 6, 1.5));
            planChip.Margin = new Thickness(8, 0, 0, 0);
            header.Children.Add(planChip);
        }
        stack.Children.Add(header);

        foreach (var reading in readings)
        {
            var row = new AiRowView(reading);
            row.Margin = new Thickness(0, 0, 0, 8);
            stack.Children.Add(row);
        }
        return card;
    }

    /// <summary>Plan shown next to the provider name. Reads the live account snapshot so a
    /// connected account never reports itself as "Not connected".</summary>
    private static string Age(TimeSpan span) =>
        span.TotalSeconds < 90 ? "live" : "updated " + (span.TotalMinutes < 60 ? (int)span.TotalMinutes + "m" : (int)span.TotalHours + "h") + " ago";

    private static string PlanLabel(string brand)
    {
        try
        {
            return brand switch
            {
                "claude" => AiLive.ClaudeOk ? AiLive.ClaudePlanLabel : "Not connected",
                "chatgpt" => AiLive.ChatGptOk ? (string.IsNullOrWhiteSpace(AiLive.ChatGpt.Plan) ? "ChatGPT" : AiLive.ChatGpt.Plan) : "Not connected",
                "opencode" => AiLive.OpenCodeOk ? AiLive.OpenCodePlanLabel : "Not connected",
                "gemini" => AntigravityUsage.I.Snapshot.Rows.Count > 0 ? "Antigravity" : "Not connected",
                _ => ""
            };
        }
        catch { return ""; }
    }

    private sealed class AiRowView : Grid
    {
        public string Key { get; }
        private readonly UsageMeter _meter;
        private readonly TextBlock _percent;
        private readonly Sparkline _spark;
        private readonly TextBlock _reset;

        public AiRowView(UsageReading reading)
        {
            Key = reading.Key;
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(78) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var label = IslandPalette.Txt(reading.Window, 11.5, IslandPalette.Text2, FontWeights.Medium);
            Grid.SetColumn(label, 0);
            Children.Add(label);

            var middle = new Grid { Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
            middle.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            middle.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _meter = new UsageMeter { Height = 7, Thickness = 7, CornerRadius = 3.5 };
            _meter.FillBrush = IslandPalette.MeasureFill;
            _meter.GhostBrush = IslandPalette.MeasureGhost;
            _meter.Jump(Math.Clamp(AiMeasure.FromUsed(reading.Consumed), 0, 100));
            var meterHost = new Grid { Height = 7 };
            meterHost.Children.Add(_meter);
            Grid.SetRow(meterHost, 0);
            middle.Children.Add(meterHost);

            _reset = IslandPalette.Txt(string.IsNullOrWhiteSpace(reading.Reset) ? "" : "resets in " + reading.Reset, 9.5, IslandPalette.Text3, FontWeights.Medium);
            _reset.Margin = new Thickness(0, 4, 0, 0);
            Grid.SetRow(_reset, 1);
            middle.Children.Add(_reset);
            Grid.SetColumn(middle, 1);
            Children.Add(middle);

            var right = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            _percent = IslandPalette.Num(AiMeasure.Text(AiMeasure.FromUsed(reading.Consumed)), 12.5, IslandPalette.Text);
            _percent.HorizontalAlignment = HorizontalAlignment.Right;
            right.Children.Add(_percent);
            _spark = new Sparkline
            {
                Values = AiUsageStore.Series(new AiRow { Shape = reading.Shape, Percent = Math.Max(8, AiMeasure.FromUsed(reading.Consumed)) }),
                Width = 58,
                Height = 14,
                Opacity = 0.7,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            right.Children.Add(_spark);
            Grid.SetColumn(right, 2);
            Children.Add(right);
        }

        public void Update(UsageReading? reading)
        {
            if (reading == null) return;
            // The bar colour follows the used/remaining mode, not the provider.
            _meter.FillBrush = IslandPalette.MeasureFill;
            _meter.GhostBrush = IslandPalette.MeasureGhost;
            _spark.Stroke = IslandPalette.MeasureFill;
            double display = AiMeasure.FromUsed(reading.Consumed);
            _meter.Present(Math.Clamp(display, 0, 100));
            _percent.Text = AiMeasure.Text(display);
            _reset.Text = string.IsNullOrWhiteSpace(reading.Reset) ? "" : "resets in " + reading.Reset;
            _spark.Values = AiUsageStore.Series(new AiRow { Shape = reading.Shape, Percent = Math.Max(8, display) });
            _spark.InvalidateVisual();
        }
    }
}

// ---------------------------------------------------------------------------------------------
// Music
// ---------------------------------------------------------------------------------------------

public sealed class MusicPage : IIslandPage
{
    private readonly Grid _view;
    private readonly Border _art;
    private readonly TextBlock _title;
    private readonly TextBlock _artist;
    private readonly TextBlock _app;
    private readonly UsageMeter _seek;
    private readonly TextBlock _position;
    private readonly TextBlock _duration;
    private readonly Grid _transport;
    private readonly Grid _playGlyph;
    private readonly UsageMeter _volume;
    private readonly TextBlock _volumeText;
    private readonly Visualizer _visualizer;

    public string Id => "music";
    public string Title => "Now playing";
    public string Glyph => IslandGlyphs.Music;
    public double PreferredHeight => 322;
    public FrameworkElement View => _view;

    public MusicPage()
    {
        _view = new Grid();
        _view.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _view.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        _art = new Border
        {
            Width = 138,
            Height = 138,
            CornerRadius = new CornerRadius(24),
            Background = IslandPalette.Track,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 6, 22, 0)
        };
        Grid.SetColumn(_art, 0);
        _view.Children.Add(_art);

        var right = new StackPanel();

        var texts = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
        _title = IslandPalette.Txt("Nothing playing", 17, IslandPalette.Text, FontWeights.SemiBold);
        _artist = IslandPalette.Txt("", 12, IslandPalette.Text2, FontWeights.Medium);
        _artist.Margin = new Thickness(0, 3, 0, 0);
        _app = IslandPalette.Txt("", 10, IslandPalette.Text3);
        _app.Margin = new Thickness(0, 2, 0, 0);
        texts.Children.Add(_title);
        texts.Children.Add(_artist);
        texts.Children.Add(_app);
        right.Children.Add(texts);

        var middle = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 24, 0, 0) };
        var seekRow = new Grid { Margin = new Thickness(0, 0, 0, 4) };
        _seek = new UsageMeter { Height = 4, Thickness = 4, CornerRadius = 2, ShowMarker = false };
        _seek.MouseLeftButtonDown += (_, e) =>
        {
            var track = AppRuntime.I.Media.Current;
            if (!track.HasTrack || track.Duration.TotalSeconds <= 0) return;
            double ratio = Math.Clamp(e.GetPosition(_seek).X / Math.Max(1, _seek.ActualWidth), 0, 1);
            _ = AppRuntime.I.Media.SeekAsync(TimeSpan.FromSeconds(track.Duration.TotalSeconds * ratio));
            e.Handled = true;
        };
        _seek.Cursor = Cursors.Hand;
        seekRow.Children.Add(_seek);
        middle.Children.Add(seekRow);

        var times = new Grid();
        times.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        times.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _position = IslandPalette.Txt("0:00", 9.5, IslandPalette.Text3, FontWeights.Medium);
        Grid.SetColumn(_position, 0);
        times.Children.Add(_position);
        _duration = IslandPalette.Txt("0:00", 9.5, IslandPalette.Text3, FontWeights.Medium);
        Grid.SetColumn(_duration, 1);
        times.Children.Add(_duration);
        middle.Children.Add(times);
        right.Children.Add(middle);

        _transport = new Grid { Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        var prev = IslandUi.IconButton(IslandGlyphs.Prev, () => { _ = AppRuntime.I.Media.PreviousAsync(); }, 34, 14);
        _playGlyph = new Grid { Width = 18, Height = 18 };
        _playGlyph.Children.Add(IslandGlyphs.Filled(IslandGlyphs.Play, 18, IslandPalette.Text));
        var play = new IslandButton(_playGlyph, () => { _ = AppRuntime.I.Media.PlayPauseAsync(); }, 42, true, IslandPalette.Alpha(Colors.White, 0.1));
        var next = IslandUi.IconButton(IslandGlyphs.Next, () => { _ = AppRuntime.I.Media.NextAsync(); }, 34, 14);
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        prev.Margin = new Thickness(0, 0, 10, 0);
        play.Margin = new Thickness(0, 0, 10, 0);
        row.Children.Add(prev);
        row.Children.Add(play);
        row.Children.Add(next);

        var volRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(22, 0, 0, 0) };
        var volIcon = IslandGlyphs.Icon(IslandGlyphs.Volume, 14, IslandPalette.Text2, 1.3);
        volIcon.Margin = new Thickness(0, 0, 8, 0);
        volRow.Children.Add(volIcon);
        _volume = new UsageMeter { Width = 96, Height = 4, Thickness = 4, CornerRadius = 2, ShowMarker = false };
        _volume.Cursor = Cursors.Hand;
        _volume.MouseLeftButtonDown += (_, e) =>
        {
            double ratio = Math.Clamp(e.GetPosition(_volume).X / Math.Max(1, _volume.ActualWidth), 0, 1);
            AppRuntime.I.Toggles.SetVolume((int)Math.Round(ratio * 100));
            IslandActions.Current?.ShowHud(HudKind.Volume, ratio * 100);
            e.Handled = true;
        };
        volRow.Children.Add(_volume);
        _volumeText = IslandPalette.Txt("50%", 10, IslandPalette.Text3, FontWeights.Medium);
        _volumeText.Margin = new Thickness(8, 0, 0, 0);
        volRow.Children.Add(_volumeText);
        row.Children.Add(volRow);
        _transport.Children.Add(row);
        right.Children.Add(_transport);
        _visualizer = new Visualizer { Height = 54, Margin = new Thickness(0, 24, 0, 0) };
        right.Children.Add(_visualizer);

        Grid.SetColumn(right, 1);
        _view.Children.Add(right);
    }

    public void Activate() => Refresh(AppRuntime.I);
    public void Deactivate() { }

    public void Refresh(AppRuntime rt)
    {
        var track = rt.Media.Current;
        if (track.HasTrack)
        {
            _title.Text = track.Title;
            _artist.Text = string.IsNullOrWhiteSpace(track.Artist) ? "" : track.Artist;
            _app.Text = string.IsNullOrWhiteSpace(track.App) ? "" : track.App;
            if (track.Art != null) _art.Background = new ImageBrush(track.Art) { Stretch = Stretch.UniformToFill };
            else _art.Background = IslandPalette.Track;
            double progress = track.Duration.TotalSeconds > 0.5 ? Math.Clamp(track.Position.TotalSeconds / track.Duration.TotalSeconds, 0, 1) : 0;
            _seek.Present(progress * 100);
            _position.Text = Fmt(track.Position);
            _duration.Text = Fmt(track.Duration);
        }
        else
        {
            _title.Text = "Nothing playing";
            _artist.Text = "Start something in Spotify, Apple Music or your browser";
            _app.Text = "";
            _art.Background = IslandPalette.Track;
            _seek.Present(0);
            _position.Text = "0:00";
            _duration.Text = "0:00";
        }

        _visualizer.Playing = track.Playing;
        _volume.Present(rt.Toggles.Muted ? 0 : rt.Toggles.Volume);
        _volumeText.Text = rt.Toggles.Muted ? "muted" : rt.Toggles.Volume + "%";

        // play/pause glyph follows state
        _playGlyph.Children.Clear();
        _playGlyph.Children.Add(IslandGlyphs.Filled(track.Playing ? IslandGlyphs.Pause : IslandGlyphs.Play, 18, IslandPalette.Text));
    }

    private static string Fmt(TimeSpan span) =>
        span.TotalHours >= 1 ? span.ToString(@"h\:mm\:ss") : span.ToString(@"m\:ss");
}

// ---------------------------------------------------------------------------------------------
// Focus (pomodoro + timer + stopwatch)
// ---------------------------------------------------------------------------------------------

public sealed class FocusPage : IIslandPage
{
    private readonly Grid _view;
    private readonly RingGauge _ring;
    private readonly TextBlock _time;
    private readonly TextBlock _phase;
    private readonly TextBlock _round;
    private readonly Border _startButton;
    private readonly TextBlock _startText;
    private readonly TextBlock _stopwatch;
    private readonly TextBlock _timerText;

    public string Id => "focus";
    public string Title => "Focus";
    public string Glyph => IslandGlyphs.Timer;
    public double PreferredHeight => 360;
    public FrameworkElement View => _view;

    public FocusPage()
    {
        _view = new Grid();
        _view.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _view.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var ringHost = new Grid { Width = 158, Height = 158, Margin = new Thickness(2, 4, 24, 0), VerticalAlignment = VerticalAlignment.Top };
        _ring = new RingGauge { Width = 158, Height = 158, Stroke = 8, ShowValue = false };
        ringHost.Children.Add(_ring);
        var centre = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        _time = IslandPalette.Num("25:00", 30, IslandPalette.Text);
        _time.HorizontalAlignment = HorizontalAlignment.Center;
        _phase = IslandPalette.Txt("focus", 9.5, IslandPalette.Text3, FontWeights.SemiBold);
        _phase.HorizontalAlignment = HorizontalAlignment.Center;
        centre.Children.Add(_time);
        centre.Children.Add(_phase);
        ringHost.Children.Add(centre);
        Grid.SetColumn(ringHost, 0);
        _view.Children.Add(ringHost);

        var right = new StackPanel { VerticalAlignment = VerticalAlignment.Top };
        var header = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        header.Children.Add(IslandPalette.Txt("Pomodoro", 15, IslandPalette.Text, FontWeights.SemiBold));
        _round = IslandPalette.Txt("1 / 4", 10.5, IslandPalette.Text3, FontWeights.Medium);
        _round.Margin = new Thickness(8, 0, 0, 0);
        header.Children.Add(_round);
        right.Children.Add(header);

        var controls = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
        _startText = IslandPalette.Txt("Start", 12, Brushes.White, FontWeights.SemiBold);
        _startButton = IslandPalette.Chip(_startText, IslandPalette.Accent, 999, new Thickness(18, 7, 18, 7));
        _startButton.Cursor = Cursors.Hand;
        _startButton.MouseLeftButtonDown += (_, e) => { e.Handled = true; TimeHub.PomoToggle(AppRuntime.I.Now); Refresh(AppRuntime.I); };
        _startButton.Margin = new Thickness(0, 0, 8, 0);
        controls.Children.Add(_startButton);
        controls.Children.Add(IslandUi.RoundButton("Skip", IslandPalette.Alpha(Colors.White, 0.08), IslandPalette.Text, () => { TimeHub.PomoSkip(AppRuntime.I.Now); Refresh(AppRuntime.I); }, 31, 14));
        var reset = IslandUi.RoundButton("Reset", IslandPalette.Alpha(Colors.White, 0.08), IslandPalette.Text, () => { TimeHub.PomoReset(); Refresh(AppRuntime.I); }, 31, 14);
        reset.Margin = new Thickness(8, 0, 0, 0);
        controls.Children.Add(reset);
        right.Children.Add(controls);

        var presets = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        var presetsLabel = IslandPalette.Section("LENGTH");
        presetsLabel.Margin = new Thickness(0, 0, 9, 0);
        presets.Children.Add(presetsLabel);
        foreach (var minutes in new[] { 15, 25, 45, 60 })
        {
            int captured = minutes;
            var chip = IslandUi.RoundButton(captured + "m", IslandPalette.Alpha(Colors.White, 0.07), IslandPalette.Text2,
                () => { TimeHub.PomoSetLengths(captured, 5, TimeHub.Rounds); TimeHub.PomoReset(); Refresh(AppRuntime.I); }, 24, 10);
            chip.Margin = new Thickness(0, 0, 5, 0);
            presets.Children.Add(chip);
        }
        right.Children.Add(presets);

        var secondary = IslandPalette.Surface(null, 13, 11);
        var secondaryStack = new StackPanel();
        secondary.Child = secondaryStack;
        secondary.Margin = new Thickness(0, 16, 0, 0);

        var stopRow = new Grid();
        stopRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        stopRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var stopLabel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        stopLabel.Children.Add(IslandPalette.Txt("Stopwatch", 11.5, IslandPalette.Text2, FontWeights.Medium));
        _stopwatch = IslandPalette.Num("0:00.0", 13, IslandPalette.Text);
        _stopwatch.Margin = new Thickness(10, 0, 0, 0);
        stopLabel.Children.Add(_stopwatch);
        Grid.SetColumn(stopLabel, 0);
        stopRow.Children.Add(stopLabel);
        var stopButtons = new StackPanel { Orientation = Orientation.Horizontal };
        stopButtons.Children.Add(IslandUi.RoundButton("Start", IslandPalette.Alpha(Colors.White, 0.08), IslandPalette.Text, () => { TimeHub.SwToggle(AppRuntime.I.Now); Refresh(AppRuntime.I); }, 25, 11));
        Grid.SetColumn(stopButtons, 1);
        stopRow.Children.Add(stopButtons);
        secondaryStack.Children.Add(stopRow);

        var divider = IslandPalette.Divider(1);
        divider.Margin = new Thickness(0, 10, 0, 10);
        secondaryStack.Children.Add(divider);

        var timerRow = new Grid();
        timerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        timerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var timerLabel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        timerLabel.Children.Add(IslandPalette.Txt("Timer", 11.5, IslandPalette.Text2, FontWeights.Medium));
        _timerText = IslandPalette.Num("5:00", 13, IslandPalette.Text);
        _timerText.Margin = new Thickness(10, 0, 0, 0);
        timerLabel.Children.Add(_timerText);
        Grid.SetColumn(timerLabel, 0);
        timerRow.Children.Add(timerLabel);
        var timerButtons = new StackPanel { Orientation = Orientation.Horizontal };
        timerButtons.Children.Add(IslandUi.RoundButton("+1m", IslandPalette.Alpha(Colors.White, 0.08), IslandPalette.Text, () => { TimeHub.TimerSet((int)TimeHub.TimerLeft(AppRuntime.I.Now) + 60); Refresh(AppRuntime.I); }, 25, 11));
        var timerStart = IslandUi.RoundButton("Start", IslandPalette.Alpha(Colors.White, 0.08), IslandPalette.Text, () => { TimeHub.TimerToggle(AppRuntime.I.Now); Refresh(AppRuntime.I); }, 25, 11);
        timerStart.Margin = new Thickness(6, 0, 0, 0);
        timerButtons.Children.Add(timerStart);
        Grid.SetColumn(timerButtons, 1);
        timerRow.Children.Add(timerButtons);
        secondaryStack.Children.Add(timerRow);

        right.Children.Add(secondary);
        Grid.SetColumn(right, 1);
        _view.Children.Add(right);
    }

    public void Activate() => Refresh(AppRuntime.I);
    public void Deactivate() { }

    public void Refresh(AppRuntime rt)
    {
        var now = rt.Now;
        double left = TimeHub.PomoLeft(now);
        _time.Text = TimeSpan.FromSeconds(Math.Max(0, left)).ToString(@"mm\:ss");
        _phase.Text = TimeHub.OnBreak ? "break" : "focus";
        _round.Text = $"round {TimeHub.Round} / {TimeHub.Rounds}";
        _ring.Present(TimeHub.PomoProgress(now) * 100);
        _startText.Text = TimeHub.PomoRunning ? "Pause" : "Start";
        _startButton.Background = TimeHub.PomoRunning ? IslandPalette.Alpha(Colors.White, 0.12) : IslandPalette.Accent;
        _startText.Foreground = TimeHub.PomoRunning ? IslandPalette.Text : Brushes.White;

        _stopwatch.Text = TimeHub.StopwatchText(TimeHub.SwElapsed(now).TotalSeconds, true);
        _timerText.Text = TimeHub.MMSS(Math.Max(0, TimeHub.TimerLeft(now)));
    }
}
