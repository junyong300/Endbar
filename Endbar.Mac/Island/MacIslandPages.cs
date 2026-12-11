using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Endbar.Core;
using Endbar.Core.Island;
using Endbar.UI.Widgets;

namespace Endbar.Mac.Island;

public interface IMacIslandPage
{
    string Id { get; }
    string Title { get; }
    string Glyph { get; }
    double PreferredHeight { get; }
    Control View { get; }
    void Activate();
    void Deactivate();
    void Refresh();
}

/// <summary>What a page may ask the shell to do.</summary>
public interface IMacIslandActions
{
    void ShowPage(string id);
    void ShowHud(IslandHudKind kind, double value, string? text = null);
    void Toast(string title, string subtitle);
}

public enum IslandHudKind { Volume, Brightness, Battery, Note }

public static class MacIslandActions
{
    public static IMacIslandActions? Current { get; set; }
}

// ---------------------------------------------------------------------------------------------
// Home
// ---------------------------------------------------------------------------------------------

public sealed class MacHomePage : IMacIslandPage
{
    private readonly Grid _view;
    private readonly TextBlock _greeting;
    private readonly TextBlock _date;
    private readonly TextBlock _battery;
    private readonly TextBlock _cpu;
    private readonly StackPanel _live;
    private readonly StackPanel _next;
    private readonly StackPanel _tasks;
    private readonly TextBlock _screenTime;
    private readonly TextBlock _aiText;
    private readonly TextBlock _tasksCount;
    private readonly MacMeter _aiMeter;
    private readonly TextBlock _weatherTemp;
    private readonly TextBlock _weatherNote;

    public string Id => "home";
    public string Title => "Home";
    public string Glyph => "M3.2 9.6 L10 3.4 L16.8 9.6 M5 8.6 V16.2 H15 V8.6 M8.4 16.2 V11.6 H11.6 V16.2";
    public double PreferredHeight => 398;
    public Control View => _view;

    public MacHomePage()
    {
        _view = new Grid();
        _view.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _view.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _view.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var head = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var greet = new StackPanel();
        _greeting = MacIslandUi.Text("Good evening", 19, MacIslandPalette.Text, FontWeight.SemiBold);
        _date = MacIslandUi.Text("", 11, MacIslandPalette.Text2, FontWeight.Medium);
        greet.Children.Add(_greeting);
        greet.Children.Add(_date);
        Grid.SetColumn(greet, 0);
        head.Children.Add(greet);

        var chips = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        _battery = MacIslandUi.Text("AC", 11.5, MacIslandPalette.Text, FontWeight.SemiBold);
        _cpu = MacIslandUi.Text("0%", 11.5, MacIslandPalette.Text, FontWeight.SemiBold);
        chips.Children.Add(StatChip("M2.6 6.4 H14.4 V13.6 H2.6 Z M16.6 8.6 V11.4", _battery));
        chips.Children.Add(StatChip("M5.6 5.6 H14.4 V14.4 H5.6 Z M8.2 8.2 H11.8 V11.8 H8.2 Z", _cpu));
        Grid.SetColumn(chips, 1);
        head.Children.Add(chips);
        _view.Children.Add(head);

        var body = new Grid { Margin = new Thickness(0, 12, 0, 0), ColumnDefinitions = new ColumnDefinitions("*,196") };
        var left = new StackPanel();
        _live = new StackPanel();
        left.Children.Add(SectionCard("LIVE", _live));
        _next = new StackPanel();
        var nextCard = SectionCard("UP NEXT", _next);
        nextCard.Margin = new Thickness(0, 8, 0, 0);
        left.Children.Add(nextCard);
        _tasks = new StackPanel();
        _tasksCount = MacIslandUi.Text("", 9.5, MacIslandPalette.Text3, FontWeight.Medium);
        _tasksCount.HorizontalAlignment = HorizontalAlignment.Right;
        var tasksCard = SectionCard("TOP TASKS", _tasks, _tasksCount);
        tasksCard.Margin = new Thickness(0, 8, 0, 0);
        left.Children.Add(tasksCard);
        Grid.SetColumn(left, 0);
        body.Children.Add(left);

        var right = new StackPanel { Margin = new Thickness(10, 0, 0, 0) };
        var screen = MacIslandUi.Surface(null, 13, 11);
        var screenStack = new StackPanel();
        screen.Child = screenStack;
        screenStack.Children.Add(MacIslandUi.Section("SCREEN TIME"));
        _screenTime = MacIslandUi.Num("0m", 17, MacIslandPalette.Text);
        _screenTime.Margin = new Thickness(0, 3, 0, 0);
        screenStack.Children.Add(_screenTime);
        right.Children.Add(screen);

        var weather = MacIslandUi.Surface(null, 13, 11);
        weather.Margin = new Thickness(0, 8, 0, 0);
        var weatherStack = new StackPanel();
        weather.Child = weatherStack;
        weatherStack.Children.Add(MacIslandUi.Section("WEATHER"));
        var weatherRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        _weatherTemp = MacIslandUi.Num("—", 18, MacIslandPalette.Text);
        weatherRow.Children.Add(_weatherTemp);
        var weatherMeta = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        _weatherNote = MacIslandUi.Text("No weather", 10, MacIslandPalette.Text2, FontWeight.Medium);
        weatherMeta.Children.Add(_weatherNote);
        weatherRow.Children.Add(weatherMeta);
        weatherStack.Children.Add(weatherRow);
        right.Children.Add(weather);

        var ai = MacIslandUi.Surface(null, 13, 11);
        ai.Margin = new Thickness(0, 8, 0, 0);
        var aiStack = new StackPanel();
        ai.Child = aiStack;
        aiStack.Children.Add(MacIslandUi.Section("AI USAGE"));
        _aiText = MacIslandUi.Num("—", 16, MacIslandPalette.Text);
        _aiText.Margin = new Thickness(0, 3, 0, 0);
        aiStack.Children.Add(_aiText);
        _aiMeter = new MacMeter(5) { Margin = new Thickness(0, 7, 0, 0) };
        aiStack.Children.Add(_aiMeter);
        ai.Cursor = new Cursor(StandardCursorType.Hand);
        ai.PointerPressed += (_, _) => MacIslandActions.Current?.ShowPage("ai");
        right.Children.Add(ai);

        var todo = MacIslandUi.Surface(null, 13, 11);
        todo.Margin = new Thickness(0, 8, 0, 0);
        var todoStack = new StackPanel();
        todo.Child = todoStack;
        todoStack.Children.Add(MacIslandUi.Section("OPEN TASKS"));
        var open = MacIslandUi.Num("0", 17, MacIslandPalette.Text);
        open.Margin = new Thickness(0, 3, 0, 0);
        todoStack.Children.Add(open);
        right.Children.Add(todo);
        Grid.SetColumn(right, 1);
        body.Children.Add(right);
        Grid.SetRow(body, 1);
        _view.Children.Add(body);

        var footer = new Grid { Margin = new Thickness(0, 12, 0, 0), ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        footer.Children.Add(MacIslandUi.Text("Ctrl+Alt+K in the palette menu", 9.5, MacIslandPalette.Text3, FontWeight.Medium));
        var quick = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        quick.Children.Add(MacIslandUi.RoundIcon(TimerGlyph, () => MacIslandActions.Current?.ShowPage("focus"), 30, 15, null, "Focus timer"));
        quick.Children.Add(MacIslandUi.RoundIcon(BoltGlyph, () =>
        {
            MacKeepAwake.Toggle();
            MacIslandActions.Current?.Toast("Keep awake", MacKeepAwake.Label);
        }, 30, 15, null, "Keep awake"));
        quick.Children.Add(MacIslandUi.RoundIcon(FolderGlyph, () => MacIslandActions.Current?.ShowPage("shelf"), 30, 15, null, "File shelf"));
        Grid.SetColumn(quick, 1);
        footer.Children.Add(quick);
        Grid.SetRow(footer, 2);
        _view.Children.Add(footer);

        // keep a reference for the open-task count line
        todoStack.Tag = open;
    }

    private const string TimerGlyph = "M10 4.2 A6.2 6.2 0 1 1 3.8 10.4 A6.2 6.2 0 1 1 10 4.2 Z M10 6.8 V10.6 L12.8 12.4 M7.6 1.8 H12.4";
    private const string BoltGlyph = "M11.6 2.4 L5.2 11.2 H9.4 L8.4 17.6 L14.8 8.8 H10.6 Z";
    private const string FolderGlyph = "M3.2 6.2 A1 1 0 0 1 4.2 5.2 H7.6 L9.2 7 H15.8 A1 1 0 0 1 16.8 8 V14.6 A1 1 0 0 1 15.8 15.6 H4.2 A1 1 0 0 1 3.2 14.6 Z";

    private static Border StatChip(string glyph, TextBlock text)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(MacIslandUi.Icon(glyph, 13, MacIslandPalette.Text2, 1.3));
        row.Children.Add(text);
        return MacIslandUi.Chip(row, MacIslandPalette.Card, 9, new Thickness(9, 4, 9, 4));
    }

    private static Border SectionCard(string title, StackPanel content, TextBlock? right = null)
    {
        var stack = new StackPanel();
        var head = new Grid { Margin = new Thickness(0, 0, 0, 5) };
        head.Children.Add(MacIslandUi.Section(title));
        if (right != null) head.Children.Add(right);
        stack.Children.Add(head);
        stack.Children.Add(content);
        return MacIslandUi.Surface(stack, 13, 11);
    }

    public void Activate() => Refresh();
    public void Deactivate() { }

    public void Refresh()
    {
        var now = DateTime.Now;
        _greeting.Text = now.Hour switch { < 5 => "Still up", < 12 => "Good morning", < 18 => "Good afternoon", < 22 => "Good evening", _ => "Good night" };
        _date.Text = now.ToString("dddd · MMM d");

        var battery = MacSystemService.I.BatteryPercent;
        _battery.Text = battery >= 0 ? battery + "%" : "AC";
        _cpu.Text = Math.Round(MacSystemService.I.CpuPercent) + "%";

        RefreshLive();
        RefreshNext(now);
        RefreshTasks();
        RefreshGlance();
    }

    private void RefreshLive()
    {
        _live.Children.Clear();
        var track = MacMediaService.I.Current;
        if (track is { Title.Length: > 0 })
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 9 };
            row.Children.Add(MacIslandUi.Icon("M7.4 14.2 V5.6 L16 3.8 V12.4", 16, MacIslandPalette.Accent, 1.5));
            var texts = new StackPanel();
            texts.Children.Add(MacIslandUi.Text(track.Title, 12, MacIslandPalette.Text, FontWeight.SemiBold));
            texts.Children.Add(MacIslandUi.Text(string.IsNullOrWhiteSpace(track.Artist) ? track.App : track.Artist, 10.5, MacIslandPalette.Text2));
            row.Children.Add(texts);
            _live.Children.Add(Clickable(row, "music"));
        }
        if (MacFocusState.Running)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 9 };
            row.Children.Add(MacIslandUi.Icon(TimerGlyph, 15, MacIslandPalette.Accent, 1.5));
            var texts = new StackPanel();
            texts.Children.Add(MacIslandUi.Text("Focus session", 12, MacIslandPalette.Text, FontWeight.SemiBold));
            texts.Children.Add(MacIslandUi.Text(MacFocusState.RemainingText, 10.5, MacIslandPalette.Text2));
            row.Children.Add(texts);
            _live.Children.Add(Clickable(row, "focus"));
        }
        if (_live.Children.Count == 0)
            _live.Children.Add(MacIslandUi.Text("Nothing running", 11.5, MacIslandPalette.Text3));
    }

    private static Border Clickable(Control content, string page)
    {
        var border = new Border
        {
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(0, 2, 0, 2),
            Child = content,
            Background = Brushes.Transparent,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        border.PointerEntered += (_, _) => border.Background = MacIslandPalette.Hover;
        border.PointerExited += (_, _) => border.Background = Brushes.Transparent;
        border.PointerPressed += (_, _) => MacIslandActions.Current?.ShowPage(page);
        return border;
    }

    private void RefreshNext(DateTime now)
    {
        _next.Children.Clear();
        var events = MacCalendarService.I.Today(now).Where(e => e.End >= now).OrderBy(e => e.Start).Take(2).ToList();
        if (events.Count == 0)
        {
            _next.Children.Add(MacIslandUi.Text("Nothing else today", 11, MacIslandPalette.Text3));
            return;
        }
        foreach (var evt in events)
        {
            var row = new Grid { Margin = new Thickness(0, 0, 0, 4), ColumnDefinitions = new ColumnDefinitions("3,Auto,*,Auto") };
            var stripe = new Border { Background = new SolidColorBrush(evt.Color), CornerRadius = new CornerRadius(2), Margin = new Thickness(0, 2, 0, 2) };
            Grid.SetColumn(stripe, 0);
            row.Children.Add(stripe);
            var time = MacIslandUi.Text(evt.AllDay ? "All day" : evt.Start.ToString("HH:mm"), 10.5, MacIslandPalette.Text2, FontWeight.Medium);
            time.Margin = new Thickness(9, 0, 9, 0);
            Grid.SetColumn(time, 1);
            row.Children.Add(time);
            var title = MacIslandUi.Text(evt.Title, 11, MacIslandPalette.Text, FontWeight.Medium);
            Grid.SetColumn(title, 2);
            row.Children.Add(title);
            var left = evt.Start - now;
            var countdown = MacIslandUi.Text(left.TotalMinutes < 1 ? "now" : left.TotalHours < 1 ? (int)left.TotalMinutes + "m" : (int)left.TotalHours + "h " + left.Minutes + "m",
                9.5, MacIslandPalette.Text3, FontWeight.Medium);
            Grid.SetColumn(countdown, 3);
            row.Children.Add(countdown);
            _next.Children.Add(row);
        }
    }

    private void RefreshTasks()
    {
        _tasks.Children.Clear();
        var todo = MacRuntime.I.Todos;
        _tasksCount.Text = todo.OpenCount + " open";
        var open = todo.Items.Where(t => !t.Done).Take(2).ToList();
        if (open.Count == 0)
        {
            _tasks.Children.Add(MacIslandUi.Text("All clear", 11, MacIslandPalette.Text3));
            return;
        }
        foreach (var item in open)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 0, 0, 4) };
            var box = new Border
            {
                Width = 13,
                Height = 13,
                CornerRadius = new CornerRadius(4),
                BorderBrush = MacTheme.Alpha(Colors.White, 0.28),
                BorderThickness = new Thickness(1.2),
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = new Cursor(StandardCursorType.Hand)
            };
            var captured = item;
            box.PointerPressed += (_, _) =>
            {
                MacRuntime.I.Todos.Toggle(captured.Id);
                RefreshTasks();
            };
            row.Children.Add(box);
            row.Children.Add(MacIslandUi.Text(item.Text, 11, MacIslandPalette.Text2, FontWeight.Medium));
            _tasks.Children.Add(row);
        }
    }

    private void RefreshGlance()
    {
        _screenTime.Text = MacScreenTimeService.Format(MacScreenTimeService.I.ActiveToday);
        try
        {
            var weather = Endbar.UI.Widgets.WeatherService.I;
            if (weather.IsLive)
            {
                _weatherTemp.Text = weather.TempText;
                _weatherNote.Text = weather.Condition + " · " + weather.City;
            }
            else
            {
                _weatherTemp.Text = "—";
                _weatherNote.Text = "set a city in Settings";
            }
        }
        catch { }
        var readings = MacUsageFeed.I.Readings.Count > 0 ? MacUsageFeed.I.Readings : MacUsageFeed.I.Build();
        var top = readings.Where(r => r.Connected).OrderByDescending(r => r.Consumed).FirstOrDefault();
        if (top is null)
        {
            _aiText.Text = "—";
            _aiMeter.Jump(0);
            return;
        }
        double display = AiMeasure.FromUsed(top.Consumed);
        _aiText.Text = top.Provider.Split(' ')[0] + " " + AiMeasure.Number(display);
        _aiMeter.CurrentBrand = top.Brand;
        _aiMeter.FillBrush = MacIslandPalette.ProviderFill(top.Brand);
        _aiMeter.Present(Math.Clamp(display, 0, 100));
    }
}

/// <summary>The island's own pomodoro, kept simple and shared by the Home and Focus pages.</summary>
public static class MacFocusState
{
    public static int FocusMinutes = 25;
    public static bool Running;
    public static DateTime EndsAt;
    public static double LeftSeconds = FocusMinutes * 60;

    public static double Remaining
    {
        get
        {
            if (Running) return Math.Max(0, (EndsAt - DateTime.Now).TotalSeconds);
            return LeftSeconds;
        }
    }

    public static string RemainingText => TimeSpan.FromSeconds(Remaining).ToString(@"mm\:ss");

    public static void Toggle()
    {
        if (Running)
        {
            LeftSeconds = Remaining;
            Running = false;
        }
        else
        {
            if (LeftSeconds <= 0.5) LeftSeconds = FocusMinutes * 60;
            EndsAt = DateTime.Now.AddSeconds(LeftSeconds);
            Running = true;
        }
    }

    public static void Reset()
    {
        Running = false;
        LeftSeconds = FocusMinutes * 60;
    }

    public static void SetLength(int minutes)
    {
        FocusMinutes = minutes;
        Reset();
    }
}

// ---------------------------------------------------------------------------------------------
// AI usage
// ---------------------------------------------------------------------------------------------

public sealed class MacAiPage : IMacIslandPage
{
    private readonly ScrollViewer _view;
    private readonly StackPanel _list;
    private string _signature = "";
    private readonly List<(string Key, MacMeter Meter, TextBlock Percent, TextBlock Reset)> _rows = new();

    public string Id => "ai";
    public string Title => "AI usage";
    public string Glyph => "M10 2.6 C10.7 6.2 12.4 8 16 8.7 C12.4 9.4 10.7 11.2 10 14.8 C9.3 11.2 7.6 9.4 4 8.7 C7.6 8 9.3 6.2 10 2.6 Z";
    public double PreferredHeight => 398;
    public Control View => _view;

    public MacAiPage()
    {
        _list = new StackPanel();
        _view = new ScrollViewer { Content = _list, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
    }

    public void Activate() => Refresh();
    public void Deactivate() { }

    public void Refresh()
    {
        var readings = MacUsageFeed.I.Readings.Count > 0 ? MacUsageFeed.I.Readings : MacUsageFeed.I.Build();
        if (readings.Count == 0)
        {
            if (_rows.Count > 0) return;
            _list.Children.Clear();
            var empty = new StackPanel { Margin = new Thickness(0, 30, 0, 0) };
            empty.Children.Add(MacIslandUi.Text("No AI account connected", 14, MacIslandPalette.Text, FontWeight.SemiBold));
            empty.Children.Add(MacIslandUi.Text("Sign in to Claude Code, Codex or Antigravity — the island picks the windows up on its own.",
                11, MacIslandPalette.Text3));
            var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 12, 0, 0) };
            actions.Children.Add(MacIslandUi.Button("Open Settings…", MacIslandPalette.Accent, Brushes.White,
                () => MacSettingsWindow.ShowSingleton(), 28, 14));
            empty.Children.Add(actions);
            _list.Children.Add(empty);
            return;
        }

        var signature = string.Join("|", readings.Select(r => r.Key));
        if (signature != _signature)
        {
            _signature = signature;
            _list.Children.Clear();
            _rows.Clear();
            foreach (var group in readings.GroupBy(r => r.Provider))
                _list.Children.Add(BuildProvider(group.Key, group.ToList()));
        }

        foreach (var row in _rows)
        {
            var reading = readings.FirstOrDefault(r => r.Key == row.Key);
            if (reading is null) continue;
            double display = AiMeasure.FromUsed(reading.Consumed);
            row.Meter.Present(Math.Clamp(display, 0, 100));
            row.Percent.Text = AiMeasure.Text(display);
            row.Reset.Text = string.IsNullOrWhiteSpace(reading.Reset) ? "" : "resets in " + reading.Reset;
        }
    }

    private Control BuildProvider(string provider, List<UsageReading> readings)
    {
        var card = MacIslandUi.Surface(null, 16, 13);
        card.Margin = new Thickness(0, 0, 0, 8);
        var stack = new StackPanel();
        card.Child = stack;

        var header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 0, 0, 9) };
        var badge = new Border
        {
            Width = 22,
            Height = 22,
            CornerRadius = new CornerRadius(6),
            Background = MacIslandPalette.ProviderBrush(readings[0].Brand)
        };
        header.Children.Add(badge);
        header.Children.Add(MacIslandUi.Text(provider, 12.5, MacIslandPalette.Text, FontWeight.SemiBold));
        stack.Children.Add(header);

        foreach (var reading in readings)
        {
            var row = new Grid { Margin = new Thickness(0, 0, 0, 8), ColumnDefinitions = new ColumnDefinitions("78,*,Auto") };
            var label = MacIslandUi.Text(reading.Window, 11.5, MacIslandPalette.Text2, FontWeight.Medium);
            Grid.SetColumn(label, 0);
            row.Children.Add(label);

            var middle = new StackPanel { Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
            var meter = new MacMeter(7) { CurrentBrand = reading.Brand, FillBrush = MacIslandPalette.ProviderFill(reading.Brand) };
            meter.Jump(Math.Clamp(AiMeasure.FromUsed(reading.Consumed), 0, 100));
            middle.Children.Add(meter);
            var reset = MacIslandUi.Text(string.IsNullOrWhiteSpace(reading.Reset) ? "" : "resets in " + reading.Reset, 9.5, MacIslandPalette.Text3, FontWeight.Medium);
            reset.Margin = new Thickness(0, 4, 0, 0);
            middle.Children.Add(reset);
            Grid.SetColumn(middle, 1);
            row.Children.Add(middle);

            var right = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var percent = MacIslandUi.Num(AiMeasure.Text(AiMeasure.FromUsed(reading.Consumed)), 12.5, MacIslandPalette.Text);
            percent.HorizontalAlignment = HorizontalAlignment.Right;
            right.Children.Add(percent);
            var spark = new MacSpark
            {
                Values = AiUsageSeries(reading),
                Stroke = MacIslandPalette.ProviderBrush(reading.Brand),
                Width = 58,
                Height = 13
            };
            right.Children.Add(spark);
            Grid.SetColumn(right, 2);
            row.Children.Add(right);

            stack.Children.Add(row);
            _rows.Add((reading.Key, meter, percent, reset));
        }
        return card;
    }

    private static double[] AiUsageSeries(UsageReading reading)
    {
        var shape = reading.Shape.Length > 1 ? reading.Shape : UsageShapes.Session;
        double scale = Math.Clamp(AiMeasure.FromUsed(reading.Consumed), 8, 100);
        return shape.Select(v => Math.Round(v * scale, 1)).ToArray();
    }
}

// ---------------------------------------------------------------------------------------------
// Music
// ---------------------------------------------------------------------------------------------

public sealed class MacMusicPage : IMacIslandPage
{
    private readonly Grid _view;
    private readonly Border _art;
    private readonly TextBlock _title;
    private readonly TextBlock _artist;
    private readonly TextBlock _app;
    private readonly TextBlock _volumeText;
    private readonly MacMeter _volume;
    private readonly MacMeter _progress;

    public string Id => "music";
    public string Title => "Now playing";
    public string Glyph => "M7.4 14.2 V5.6 L16 3.8 V12.4 M7.4 14.2 A2.4 2.4 0 1 1 2.6 14.2 A2.4 2.4 0 1 1 7.4 14.2 Z";
    public double PreferredHeight => 330;
    public Control View => _view;

    public MacMusicPage()
    {
        _view = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        _art = new Border
        {
            Width = 132,
            Height = 132,
            CornerRadius = new CornerRadius(22),
            Background = MacIslandPalette.Track,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 6, 20, 0)
        };
        Grid.SetColumn(_art, 0);
        _view.Children.Add(_art);

        var right = new StackPanel();
        _title = MacIslandUi.Text("Nothing playing", 17, MacIslandPalette.Text, FontWeight.SemiBold);
        _artist = MacIslandUi.Text("", 12, MacIslandPalette.Text2, FontWeight.Medium);
        _artist.Margin = new Thickness(0, 3, 0, 0);
        _app = MacIslandUi.Text("", 10, MacIslandPalette.Text3);
        right.Children.Add(_title);
        right.Children.Add(_artist);
        right.Children.Add(_app);

        _progress = new MacMeter(4) { Margin = new Thickness(0, 26, 0, 0), ShowGhost = false };
        right.Children.Add(_progress);

        var transport = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 14, Margin = new Thickness(0, 16, 0, 0) };
        transport.Children.Add(MacIslandUi.RoundIcon("M14.8 4.4 L7.4 10 L14.8 15.6 Z M5.2 4.4 V15.6", () => MacMediaControl.Previous(), 32, 14, null, "Previous"));
        transport.Children.Add(MacIslandUi.RoundIcon("M6.4 4.2 L15.4 10 L6.4 15.8 Z", () => MacMediaControl.PlayPause(), 40, 18,
            MacTheme.Alpha(Colors.White, 0.1), "Play / pause"));
        transport.Children.Add(MacIslandUi.RoundIcon("M5.2 4.4 L12.6 10 L5.2 15.6 Z M14.8 4.4 V15.6", () => MacMediaControl.Next(), 32, 14, null, "Next"));

        var volume = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(18, 0, 0, 0) };
        volume.Children.Add(MacIslandUi.Icon("M4 8.2 H6.6 L10.4 4.8 V15.2 L6.6 11.8 H4 Z M12.8 7.4 A3.6 3.6 0 0 1 12.8 12.6", 14, MacIslandPalette.Text2, 1.3));
        _volume = new MacMeter(4) { Width = 96, ShowGhost = false };
        _volume.PointerPressed += (_, e) =>
        {
            var point = e.GetPosition(_volume);
            int value = (int)Math.Round(Math.Clamp(point.X / Math.Max(1, _volume.Bounds.Width), 0, 1) * 100);
            MacVolumeService.I.Set(value);
            MacIslandActions.Current?.ShowHud(IslandHudKind.Volume, value);
        };
        volume.Children.Add(_volume);
        _volumeText = MacIslandUi.Text("—", 10, MacIslandPalette.Text3, FontWeight.Medium);
        volume.Children.Add(_volumeText);
        transport.Children.Add(volume);
        right.Children.Add(transport);
        Grid.SetColumn(right, 1);
        _view.Children.Add(right);
    }

    public void Activate() => Refresh();
    public void Deactivate() { }

    public void Refresh()
    {
        var track = MacMediaService.I.Current;
        if (track is { Title.Length: > 0 })
        {
            _title.Text = track.Title;
            _artist.Text = track.Artist ?? "";
            _app.Text = track.App ?? "";
        }
        else
        {
            _title.Text = "Nothing playing";
            _artist.Text = "Start something in Music or Spotify";
            _app.Text = "";
        }
        int volume = MacVolumeService.I.Volume;
        _volume.Jump(Math.Max(0, volume));
        _volumeText.Text = MacVolumeService.I.Muted ? "muted" : volume >= 0 ? volume + "%" : "—";
        _progress.Present(0);
    }
}

/// <summary>Media transport on macOS via AppleScript / media keys.</summary>
public static class MacMediaControl
{
    public static void PlayPause() => Run("tell application \"Music\" to playpause");
    public static void Next() => Run("tell application \"Music\" to next track");
    public static void Previous() => Run("tell application \"Music\" to previous track");

    private static void Run(string script)
    {
        try
        {
            if (!OperatingSystem.IsMacOS()) return;
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("osascript", "-e \"" + script + "\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            });
        }
        catch { }
    }
}

// ---------------------------------------------------------------------------------------------
// Focus
// ---------------------------------------------------------------------------------------------

public sealed class MacFocusPage : IMacIslandPage
{
    private readonly Grid _view;
    private readonly MacRing _ring;
    private readonly TextBlock _time;
    private readonly Border _startButton;
    private readonly TextBlock _startText;

    public string Id => "focus";
    public string Title => "Focus";
    public string Glyph => "M10 4.2 A6.2 6.2 0 1 1 3.8 10.4 A6.2 6.2 0 1 1 10 4.2 Z M10 6.8 V10.6 L12.8 12.4 M7.6 1.8 H12.4";
    public double PreferredHeight => 340;
    public Control View => _view;

    public MacFocusPage()
    {
        _view = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        var ringHost = new Grid { Width = 156, Height = 156, Margin = new Thickness(4, 6, 22, 0), VerticalAlignment = VerticalAlignment.Top };
        _ring = new MacRing { Width = 150, Height = 150, StrokeWidth = 8, Unit = "", LabelSize = 28 };
        ringHost.Children.Add(_ring);
        _time = MacIslandUi.Num("25:00", 26, MacIslandPalette.Text);
        _time.HorizontalAlignment = HorizontalAlignment.Center;
        _time.VerticalAlignment = VerticalAlignment.Center;
        _ring.IsVisible = true;
        ringHost.Children.Add(new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            Children = { _time, MacIslandUi.Text("focus", 9.5, MacIslandPalette.Text3, FontWeight.SemiBold) }
        });
        Grid.SetColumn(ringHost, 0);
        _view.Children.Add(ringHost);

        var right = new StackPanel { VerticalAlignment = VerticalAlignment.Top };
        right.Children.Add(MacIslandUi.Text("Pomodoro", 15, MacIslandPalette.Text, FontWeight.SemiBold));

        var controls = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 14, 0, 0) };
        _startText = MacIslandUi.Text("Start", 12, Brushes.White, FontWeight.SemiBold);
        _startButton = MacIslandUi.Chip(_startText, MacIslandPalette.Accent, 999, new Thickness(18, 7, 18, 7));
        _startButton.Cursor = new Cursor(StandardCursorType.Hand);
        _startButton.PointerPressed += (_, _) => { MacFocusState.Toggle(); Refresh(); };
        controls.Children.Add(_startButton);
        controls.Children.Add(MacIslandUi.Button("Reset", MacTheme.Alpha(Colors.White, 0.08), MacIslandPalette.Text, () => { MacFocusState.Reset(); Refresh(); }, 30, 12));
        right.Children.Add(controls);

        var presets = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 16, 0, 0) };
        presets.Children.Add(MacIslandUi.Section("LENGTH"));
        foreach (var minutes in new[] { 15, 25, 45, 60 })
        {
            int captured = minutes;
            presets.Children.Add(MacIslandUi.Button(captured + "m", MacTheme.Alpha(Colors.White, 0.07), MacIslandPalette.Text2,
                () => { MacFocusState.SetLength(captured); Refresh(); }, 24, 10));
        }
        right.Children.Add(presets);

        var note = MacIslandUi.Surface(new TextBlock
        {
            Text = "Focus time is not tracked on this platform yet; the session still keeps the timer in the pill so you can see it while you work.",
            FontSize = 10.5,
            Foreground = MacIslandPalette.Text3,
            TextWrapping = TextWrapping.Wrap
        }, 13, 11);
        note.Margin = new Thickness(0, 18, 0, 0);
        right.Children.Add(note);
        Grid.SetColumn(right, 1);
        _view.Children.Add(right);
    }

    public void Activate() => Refresh();
    public void Deactivate() { }

    public void Refresh()
    {
        double left = MacFocusState.Remaining;
        _time.Text = TimeSpan.FromSeconds(left).ToString(@"mm\:ss");
        _ring.Present(MacFocusState.Running ? left / (MacFocusState.FocusMinutes * 60.0) * 100 : left / (MacFocusState.FocusMinutes * 60.0) * 100);
        _startText.Text = MacFocusState.Running ? "Pause" : "Start";
        _startButton.Background = MacFocusState.Running ? MacTheme.Alpha(Colors.White, 0.12) : MacIslandPalette.Accent;
        _startText.Foreground = MacFocusState.Running ? MacIslandPalette.Text : Brushes.White;
    }
}

// ---------------------------------------------------------------------------------------------
// Clipboard
// ---------------------------------------------------------------------------------------------

public sealed class MacClipboardPage : IMacIslandPage
{
    private readonly Grid _view;
    private readonly TextBox _search;
    private readonly StackPanel _list;
    private string _signature = "";

    public string Id => "clipboard";
    public string Title => "Clipboard";
    public string Glyph => "M7 4.4 H5.4 A1 1 0 0 0 4.4 5.4 V15.8 A1 1 0 0 0 5.4 16.8 H14.6 A1 1 0 0 0 15.6 15.8 V5.4 A1 1 0 0 0 14.6 4.4 H13 M7 4.4 V3.4 A0.9 0.9 0 0 1 7.9 2.5 H12.1 A0.9 0.9 0 0 1 13 3.4 V4.4 Z";
    public double PreferredHeight => 398;
    public Control View => _view;

    public MacClipboardPage()
    {
        _view = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
        _search = new TextBox
        {
            Watermark = "Search history",
            Height = 30,
            FontSize = 12,
            Background = MacIslandPalette.Card,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(10, 0, 10, 0),
            VerticalContentAlignment = VerticalAlignment.Center
        };
        _search.TextChanged += (_, _) => Rebuild(true);
        _search.Margin = new Thickness(0, 0, 0, 8);
        _view.Children.Add(_search);

        _list = new StackPanel();
        var scroll = new ScrollViewer { Content = _list, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
        Grid.SetRow(scroll, 1);
        _view.Children.Add(scroll);
    }

    public void Activate() => Rebuild(true);
    public void Deactivate() { }
    public void Refresh() => Rebuild(false);

    private void Rebuild(bool force)
    {
        var items = MacClipboardHistory.I.Search(_search.Text ?? "").Take(40).ToList();
        var signature = string.Join("|", items.Select(i => i.Text.GetHashCode() + (i.Pinned ? "p" : "")));
        if (!force && signature == _signature) return;
        _signature = signature;
        _list.Children.Clear();
        if (items.Count == 0)
        {
            _list.Children.Add(new TextBlock
            {
                Text = "Copy something and it lands here",
                FontSize = 12,
                Foreground = MacIslandPalette.Text3,
                Margin = new Thickness(0, 30, 0, 0)
            });
            return;
        }
        foreach (var item in items)
        {
            var card = MacIslandUi.Surface(null, 11, 9);
            card.Margin = new Thickness(0, 0, 0, 5);
            card.Cursor = new Cursor(StandardCursorType.Hand);
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            var texts = new StackPanel();
            var preview = MacIslandUi.Text(item.Preview, 11.5, MacIslandPalette.Text, FontWeight.Medium);
            preview.MaxLines = 2;
            preview.TextWrapping = TextWrapping.Wrap;
            texts.Children.Add(preview);
            var meta = MacIslandUi.Text(item.Subtitle + " · " + item.At.ToString("HH:mm"), 9.5, MacIslandPalette.Text3, FontWeight.Medium);
            meta.Margin = new Thickness(0, 2, 0, 0);
            texts.Children.Add(meta);
            Grid.SetColumn(texts, 0);
            row.Children.Add(texts);

            var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
            buttons.Children.Add(MacIslandUi.RoundIcon("M10 3.4 L16.6 10 M12.4 5.8 L7.2 11 L4 14.2 M9 10.4 L6.6 13",
                () => { MacClipboardHistory.I.TogglePin(item); Rebuild(true); }, 24, 11));
            buttons.Children.Add(MacIslandUi.RoundIcon("M5 5 L15 15 M15 5 L5 15",
                () => { MacClipboardHistory.I.Delete(item); Rebuild(true); }, 24, 10));
            Grid.SetColumn(buttons, 1);
            row.Children.Add(buttons);
            card.Child = row;

            var captured = item;
            card.PointerPressed += (_, _) =>
            {
                _ = MacClipboardHistory.I.CopyAsync(captured);
                MacIslandActions.Current?.Toast("Copied", captured.Preview.Length > 40 ? captured.Preview[..40] + "…" : captured.Preview);
            };
            _list.Children.Add(card);
        }
    }
}

// ---------------------------------------------------------------------------------------------
// System
// ---------------------------------------------------------------------------------------------

public sealed class MacSystemPage : IMacIslandPage
{
    private readonly Grid _view;
    private readonly MacRing _cpu;
    private readonly MacRing _ram;
    private readonly MacRing _battery;
    private readonly TextBlock _disk;
    private readonly TextBlock _diskDetail;
    private readonly TextBlock _net;
    private readonly TextBlock _top;

    public string Id => "system";
    public string Title => "System";
    public string Glyph => "M3.4 14.6 A7.4 7.4 0 1 1 16.6 14.6 M10 10.4 L13.4 7.2 M3.4 14.6 H16.6";
    public double PreferredHeight => 398;
    public Control View => _view;

    public MacSystemPage()
    {
        _view = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*") };

        var rings = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*") };
        _cpu = new MacRing { FillBrush = MacIslandPalette.Accent, Unit = "CPU" };
        _ram = new MacRing { FillBrush = new SolidColorBrush(Color.Parse("#BF5AF2")), Unit = "RAM" };
        _battery = new MacRing { FillBrush = new SolidColorBrush(Color.Parse("#30D158")), Unit = "BAT" };
        rings.Children.Add(RingCell(_cpu, 0));
        rings.Children.Add(RingCell(_ram, 1));
        rings.Children.Add(RingCell(_battery, 2));
        _view.Children.Add(rings);

        var details = new Grid { Margin = new Thickness(0, 12, 0, 0), ColumnDefinitions = new ColumnDefinitions("*,*") };
        var diskCard = MacIslandUi.Surface(null, 13, 11);
        var diskStack = new StackPanel();
        diskCard.Child = diskStack;
        diskStack.Children.Add(MacIslandUi.Section("DISK"));
        _disk = MacIslandUi.Num("—", 16, MacIslandPalette.Text);
        _disk.Margin = new Thickness(0, 4, 0, 0);
        diskStack.Children.Add(_disk);
        _diskDetail = MacIslandUi.Text("", 10, MacIslandPalette.Text2, FontWeight.Medium);
        diskStack.Children.Add(_diskDetail);
        diskCard.Margin = new Thickness(0, 0, 5, 0);
        Grid.SetColumn(diskCard, 0);
        details.Children.Add(diskCard);

        var netCard = MacIslandUi.Surface(null, 13, 11);
        var netStack = new StackPanel();
        netCard.Child = netStack;
        netStack.Children.Add(MacIslandUi.Section("NETWORK"));
        _net = MacIslandUi.Num("—", 16, MacIslandPalette.Text);
        _net.Margin = new Thickness(0, 4, 0, 0);
        netStack.Children.Add(_net);
        netCard.Margin = new Thickness(5, 0, 0, 0);
        Grid.SetColumn(netCard, 1);
        details.Children.Add(netCard);
        Grid.SetRow(details, 1);
        _view.Children.Add(details);

        var lower = new StackPanel { Margin = new Thickness(0, 12, 0, 0), VerticalAlignment = VerticalAlignment.Top };
        lower.Children.Add(MacIslandUi.Section("TOP PROCESSES"));
        _top = MacIslandUi.Text("—", 11.5, MacIslandPalette.Text2, FontWeight.Medium);
        _top.Margin = new Thickness(0, 4, 0, 0);
        lower.Children.Add(_top);
        Grid.SetRow(lower, 2);
        _view.Children.Add(lower);
    }

    private static Control RingCell(MacRing ring, int column)
    {
        var host = new Grid { Height = 94 };
        ring.Width = 82;
        ring.Height = 82;
        ring.HorizontalAlignment = HorizontalAlignment.Center;
        ring.VerticalAlignment = VerticalAlignment.Center;
        host.Children.Add(ring);
        Grid.SetColumn(host, column);
        return host;
    }

    public void Activate() => Refresh();
    public void Deactivate() { }

    public void Refresh()
    {
        var system = MacSystemService.I;
        _cpu.Present(Math.Clamp(system.CpuPercent, 0, 100));
        _ram.Present(system.RamTotalGb > 0 ? Math.Clamp(system.RamUsedGb / system.RamTotalGb * 100, 0, 100) : 0);
        _battery.Present(system.BatteryPercent >= 0 ? system.BatteryPercent : 0);

        var disk = MacSystemDeepService.I;
        if (disk.DiskTotalGb > 0)
        {
            double used = disk.DiskTotalGb - disk.DiskUsedGb;
            _disk.Text = Math.Round(disk.DiskUsedGb / disk.DiskTotalGb * 100) + "% used";
            _diskDetail.Text = $"{used:0} GB free of {disk.DiskTotalGb:0} GB";
        }
        _net.Text = $"{system.DownKbps:0.0} / {system.UpKbps:0.0} KB/s";

        var top = disk.TopCpu.Take(3).Select(p => p.Command + " · " + Math.Round(p.Cpu) + "%").ToList();
        _top.Text = top.Count == 0 ? "—" : string.Join("\n", top);
    }
}

// ---------------------------------------------------------------------------------------------
// Notes
// ---------------------------------------------------------------------------------------------

public sealed class MacNotesPage : IMacIslandPage
{
    private readonly Grid _view;
    private readonly StackPanel _list;
    private readonly TextBox _title;
    private readonly TextBox _body;
    private Note? _current;
    private bool _suppress;

    public string Id => "notes";
    public string Title => "Notes";
    public string Glyph => "M5.2 3.6 H14.8 V16.4 H5.2 Z M7.6 7.2 H12.4 M7.6 10.2 H12.4 M7.6 13.2 H10.4";
    public double PreferredHeight => 398;
    public Control View => _view;

    public MacNotesPage()
    {
        _view = new Grid { ColumnDefinitions = new ColumnDefinitions("168,*") };
        var left = new Grid { RowDefinitions = new RowDefinitions("Auto,*"), Margin = new Thickness(0, 0, 12, 0) };
        var add = MacIslandUi.Button("+ New note", MacTheme.Alpha(Colors.White, 0.07), MacIslandPalette.Text, () =>
        {
            var note = NotesStore.I.Create();
            NotesStore.I.Save();
            Show(note);
            Rebuild();
        }, 27, 10);
        left.Children.Add(add);
        _list = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        var scroll = new ScrollViewer { Content = _list };
        Grid.SetRow(scroll, 1);
        left.Children.Add(scroll);
        Grid.SetColumn(left, 0);
        _view.Children.Add(left);

        var editor = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto"), Margin = new Thickness(0, 2, 0, 0) };
        _title = new TextBox
        {
            Watermark = "Title",
            FontSize = 15,
            FontWeight = FontWeight.SemiBold,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0)
        };
        _title.TextChanged += (_, _) => Flush();
        editor.Children.Add(_title);
        _body = new TextBox
        {
            Watermark = "Write something…",
            FontSize = 12,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            Margin = new Thickness(0, 8, 0, 0)
        };
        _body.TextChanged += (_, _) => Flush();
        Grid.SetRow(_body, 1);
        editor.Children.Add(_body);
        var stamp = MacIslandUi.Text("", 9.5, MacIslandPalette.Text3);
        stamp.Margin = new Thickness(0, 6, 0, 0);
        Grid.SetRow(stamp, 2);
        editor.Children.Add(stamp);
        Grid.SetColumn(editor, 1);
        _view.Children.Add(editor);
    }

    public void Activate()
    {
        Rebuild();
        var latest = NotesStore.I.Latest;
        if (latest != null) Show(latest);
    }

    public void Deactivate() => Flush();
    public void Refresh() { }

    private void Rebuild()
    {
        _list.Children.Clear();
        foreach (var note in NotesStore.I.Notes.OrderByDescending(n => n.UpdatedAt).Take(20))
        {
            var card = new Border
            {
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(9, 6, 9, 6),
                Margin = new Thickness(0, 0, 0, 4),
                Background = ReferenceEquals(note, _current) ? MacTheme.Alpha(MacIslandPalette.AccentColor, 0.2) : MacIslandPalette.Card,
                Cursor = new Cursor(StandardCursorType.Hand)
            };
            var stack = new StackPanel();
            stack.Children.Add(MacIslandUi.Text(note.Title, 11.5, MacIslandPalette.Text, FontWeight.SemiBold));
            stack.Children.Add(MacIslandUi.Text(string.IsNullOrWhiteSpace(note.Body) ? "empty" : note.Body.Replace('\n', ' '), 9.5, MacIslandPalette.Text3));
            card.Child = stack;
            var captured = note;
            card.PointerPressed += (_, _) => { Flush(); Show(captured); Rebuild(); };
            _list.Children.Add(card);
        }
    }

    private void Show(Note note)
    {
        _current = note;
        _suppress = true;
        _title.Text = note.Title;
        _body.Text = note.Body;
        _suppress = false;
    }

    private void Flush()
    {
        if (_suppress || _current == null) return;
        _current.Title = string.IsNullOrWhiteSpace(_title.Text) ? "Untitled note" : _title.Text;
        _current.Body = _body.Text ?? "";
        _current.UpdatedAt = DateTime.Now;
        NotesStore.I.Touch(_current);
    }
}

// ---------------------------------------------------------------------------------------------
// Calendar
// ---------------------------------------------------------------------------------------------

public sealed class MacCalendarPage : IMacIslandPage
{
    private readonly ScrollViewer _view;
    private readonly StackPanel _list;
    private string _signature = "";

    public string Id => "calendar";
    public string Title => "Calendar";
    public string Glyph => "M4.2 5.4 H15.8 V16.4 H4.2 Z M4.2 8.6 H15.8 M7.2 3.4 V6.2 M12.8 3.4 V6.2 M7.4 11.6 H9.4 M11 11.6 H13";
    public double PreferredHeight => 398;
    public Control View => _view;

    public MacCalendarPage()
    {
        _list = new StackPanel();
        _view = new ScrollViewer { Content = _list };
    }

    public void Activate() => Refresh();
    public void Deactivate() { }

    public void Refresh()
    {
        var now = DateTime.Now;
        var events = MacCalendarService.I.Events.Where(e => e.End >= now.Date).OrderBy(e => e.Start).Take(12).ToList();
        var signature = string.Join("|", events.Select(e => e.Title + e.Start.Ticks));
        if (signature == _signature) return;
        _signature = signature;
        _list.Children.Clear();
        if (events.Count == 0)
        {
            _list.Children.Add(MacIslandUi.Text("No events scheduled", 11.5, MacIslandPalette.Text3));
            return;
        }
        foreach (var evt in events)
        {
            var card = MacIslandUi.Surface(null, 10, 9);
            card.Margin = new Thickness(0, 0, 0, 5);
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("46,3,*,Auto") };
            var time = MacIslandUi.Text(evt.AllDay ? "All day" : evt.Start.ToString("HH:mm"), 11, MacIslandPalette.Text2, FontWeight.SemiBold);
            Grid.SetColumn(time, 0);
            row.Children.Add(time);
            var stripe = new Border { Background = new SolidColorBrush(evt.Color), CornerRadius = new CornerRadius(2), Margin = new Thickness(0, 1, 8, 1) };
            Grid.SetColumn(stripe, 1);
            row.Children.Add(stripe);
            var title = MacIslandUi.Text(evt.Title, 11.5, MacIslandPalette.Text, FontWeight.Medium);
            title.Margin = new Thickness(8, 0, 0, 0);
            Grid.SetColumn(title, 2);
            row.Children.Add(title);
            var source = MacIslandUi.Text(evt.Source, 9.5, MacIslandPalette.Text3);
            Grid.SetColumn(source, 3);
            row.Children.Add(source);
            card.Child = row;
            _list.Children.Add(card);
        }
    }
}

// ---------------------------------------------------------------------------------------------
// Shelf
// ---------------------------------------------------------------------------------------------

public sealed class MacShelfPage : IMacIslandPage
{
    private readonly Grid _view;
    private readonly WrapPanel _files;
    private readonly TextBlock _empty;
    private int _count = -1;

    public string Id => "shelf";
    public string Title => "Shelf";
    public string Glyph => "M3.2 6.2 A1 1 0 0 1 4.2 5.2 H7.6 L9.2 7 H15.8 A1 1 0 0 1 16.8 8 V14.6 A1 1 0 0 1 15.8 15.6 H4.2 A1 1 0 0 1 3.2 14.6 Z";
    public double PreferredHeight => 300;
    public Control View => _view;

    public MacShelfPage()
    {
        _view = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
        var head = new Grid { Margin = new Thickness(0, 0, 0, 8), ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        head.Children.Add(MacIslandUi.Section("DROP FILES ON THE ISLAND"));
        var clear = MacIslandUi.Button("Clear", MacTheme.Alpha(Colors.White, 0.07), MacIslandPalette.Text2, () =>
        {
            MacShelf.I.Clear();
            _count = -1;
            Refresh();
        }, 24, 10);
        Grid.SetColumn(clear, 1);
        head.Children.Add(clear);
        _view.Children.Add(head);

        var zone = new Border
        {
            CornerRadius = new CornerRadius(14),
            BorderBrush = MacTheme.Alpha(Colors.White, 0.14),
            BorderThickness = new Thickness(1),
            Background = MacTheme.Alpha(Colors.White, 0.02),
            Padding = new Thickness(10)
        };
        var inner = new Grid();
        _files = new WrapPanel();
        inner.Children.Add(_files);
        _empty = MacIslandUi.Text("Drag files here to keep them handy", 11.5, MacIslandPalette.Text3);
        _empty.HorizontalAlignment = HorizontalAlignment.Center;
        _empty.VerticalAlignment = VerticalAlignment.Center;
        _empty.Margin = new Thickness(0, 26, 0, 26);
        inner.Children.Add(_empty);
        zone.Child = inner;
        Grid.SetRow(zone, 1);
        _view.Children.Add(zone);
    }

    public void Activate() => Refresh();
    public void Deactivate() { }

    public void Refresh()
    {
        var items = MacShelf.I.Items;
        if (items.Count == _count) return;
        _count = items.Count;
        _files.Children.Clear();
        _empty.IsVisible = items.Count == 0;
        foreach (var item in items)
        {
            var stack = new StackPanel { Width = 96, Margin = new Thickness(4) };
            stack.Children.Add(MacIslandUi.Icon("M3.2 6.2 A1 1 0 0 1 4.2 5.2 H7.6 L9.2 7 H15.8 A1 1 0 0 1 16.8 8 V14.6 A1 1 0 0 1 15.8 15.6 H4.2 A1 1 0 0 1 3.2 14.6 Z",
                30, MacIslandPalette.Accent, 1.4));
            var name = MacIslandUi.Text(item.Name, 9.5, MacIslandPalette.Text, FontWeight.Medium);
            name.TextAlignment = TextAlignment.Center;
            name.TextWrapping = TextWrapping.Wrap;
            name.MaxLines = 2;
            name.Margin = new Thickness(0, 5, 0, 0);
            stack.Children.Add(name);
            var kind = MacIslandUi.Text(item.IsDir ? "folder" : "file", 8.5, MacIslandPalette.Text3);
            kind.TextAlignment = TextAlignment.Center;
            stack.Children.Add(kind);
            var card = new Border
            {
                CornerRadius = new CornerRadius(11),
                Background = MacIslandPalette.Card,
                Padding = new Thickness(6, 7, 6, 6),
                Child = stack,
                Cursor = new Cursor(StandardCursorType.Hand)
            };
            var captured = item;
            card.PointerPressed += (_, _) => MacShelf.I.Open(captured);
            ToolTip.SetTip(card, item.Path);
            _files.Children.Add(card);
        }
    }
}

// ---------------------------------------------------------------------------------------------
// Apps
// ---------------------------------------------------------------------------------------------

public sealed class MacAppsPage : IMacIslandPage
{
    private readonly ScrollViewer _view;
    private readonly WrapPanel _grid;
    private string _signature = "";

    public string Id => "apps";
    public string Title => "Apps";
    public string Glyph => "M4 4 H8.6 V8.6 H4 Z M11.4 4 H16 V8.6 H11.4 Z M4 11.4 H8.6 V16 H4 Z M11.4 11.4 H16 V16 H11.4 Z";
    public double PreferredHeight => 398;
    public Control View => _view;

    public MacAppsPage()
    {
        _grid = new WrapPanel();
        _view = new ScrollViewer { Content = _grid };
    }

    public void Activate() => Refresh();
    public void Deactivate() { }

    public void Refresh()
    {
        var apps = MacAppsService.I.Apps.Take(36).ToList();
        var signature = string.Join("|", apps.Select(a => a.Path));
        if (signature == _signature) return;
        _signature = signature;
        _grid.Children.Clear();
        if (apps.Count == 0)
        {
            _grid.Children.Add(MacIslandUi.Text("No applications found", 11.5, MacIslandPalette.Text3));
            return;
        }
        foreach (var app in apps) _grid.Children.Add(Tile(app));
    }

    private static Control Tile(MacAppsEntry app)
    {
        var stack = new StackPanel { Width = 74 };
        var art = new Border
        {
            Width = 40,
            Height = 40,
            CornerRadius = new CornerRadius(10),
            Background = MacIslandPalette.Card,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        try
        {
            if (!string.IsNullOrEmpty(app.IconPath) && File.Exists(app.IconPath))
                art.Background = new Avalonia.Media.ImageBrush(new Avalonia.Media.Imaging.Bitmap(app.IconPath)) { Stretch = Stretch.Uniform };
        }
        catch { }
        stack.Children.Add(art);
        var name = MacIslandUi.Text(app.Name, 9.5, MacIslandPalette.Text2, FontWeight.Medium);
        name.TextAlignment = TextAlignment.Center;
        name.Margin = new Thickness(0, 5, 0, 0);
        stack.Children.Add(name);

        var tile = new Border
        {
            CornerRadius = new CornerRadius(13),
            Padding = new Thickness(5, 8, 5, 8),
            Margin = new Thickness(3),
            Background = Brushes.Transparent,
            Child = stack,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        ToolTip.SetTip(tile, app.Name);
        tile.PointerEntered += (_, _) => tile.Background = MacIslandPalette.Hover;
        tile.PointerExited += (_, _) => tile.Background = Brushes.Transparent;
        tile.PointerPressed += (_, _) => MacAppsService.Launch(app);
        return tile;
    }
}