using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Endbar.Core;

namespace Endbar.Mac.Widgets;

/// <summary>Next calendar event from the iCal feeds configured in settings.</summary>
public sealed class CalendarWidget : MacWidget
{
    private readonly TextBlock _time;
    private readonly TextBlock _title;
    private readonly Border _dot;

    public override string Id => "calendar";
    public override string Category => "productivity";
    public override string DisplayName => "Calendar";
    public override double Aspect => 2.65;
    public override double VerticalAspect => 1.9;
    public override bool HasVerticalLayout => true;

    public CalendarWidget()
    {
        _dot = new Border { Width = 6, Height = 6, CornerRadius = new CornerRadius(3), Background = MacUi.Accent() };
        _time = MacUi.Text("", 10, Res("Lb.Text2"));
        _title = MacUi.Text("No events", 10.5, Res("Lb.Text"), FontWeight.Medium);
        _title.MaxWidth = 104;

        var head = MacUi.Row(6, _dot, _time);
        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(head);
        stack.Children.Add(_title);
        Content = new Border { Child = stack, Padding = new Thickness(6, 0, 6, 0) };

        MacCalendarService.I.Changed += Update;
        Update();
    }

    public override void OnTick(MacRuntime rt)
    {
        MacCalendarService.I.Refresh();
        Update();
    }

    public override Control? CreateCompact()
    {
        var dot = Compact.Value("•", 10);
        var when = Compact.Caption("calendar", 7.4);
        var column = Compact.Column(1);
        column.Children.Add(dot);
        column.Children.Add(when);
        return Live(Compact.Wrap(column), () =>
        {
            var next = MacCalendarService.I.Next(DateTime.Now);
            dot.Foreground = next is null ? MacTheme.Brush("Lb.Text3") : MacUi.A(next.Color, 1);
            when.Text = next is null
                ? "none"
                : next.AllDay ? "all day" : next.Start.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);
        });
    }

    private void Update()
    {
        try
        {
            var now = DateTime.Now;
            var next = MacCalendarService.I.Next(now);
            _dot.Background = next is null ? Res("Lb.Text3") : MacUi.A(next.Color, 1);
            _time.Text = next is null
                ? SettingsStore.Current.Calendars.Count == 0 ? "Calendar" : "Today"
                : next.AllDay ? "All day" : next.Start.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);
            _title.Text = next?.Title ?? (SettingsStore.Current.Calendars.Count == 0 ? "No feeds" : "No events");
        }
        catch { }
    }

    public override Control CreateCard()
    {
        var root = new StackPanel { Spacing = 10, Width = 300 };
        root.Children.Add(MacUi.Text("Today", 14, Res("Lb.Text"), FontWeight.SemiBold));

        var list = new StackPanel { Spacing = 8 };
        root.Children.Add(list);

        void Build()
        {
            list.Children.Clear();
            var today = MacCalendarService.I.Today(DateTime.Now).ToList();
            if (SettingsStore.Current.Calendars.Count == 0)
            {
                list.Children.Add(MacUi.Text("Add an iCal feed in Settings to see events.", 11, Res("Lb.Text3")));
                return;
            }
            if (today.Count == 0)
            {
                list.Children.Add(MacUi.Text("Nothing scheduled today.", 11, Res("Lb.Text3")));
                return;
            }
            foreach (var item in today)
            {
                var when = item.AllDay ? "All day" : item.Start.ToString("HH:mm");
                var row = new StackPanel { Spacing = 2 };
                row.Children.Add(MacUi.Row(6,
                    MacUi.Dot(6, MacUi.A(item.Color, 1)),
                    MacUi.Text(when, 10, Res("Lb.Text3")),
                    MacUi.Text(item.Title, 11.5, Res("Lb.Text"), FontWeight.Medium)));
                if (item.Source.Length > 0) row.Children.Add(MacUi.Text(item.Source, 9.5, Res("Lb.Text3")));
                list.Children.Add(row);
            }
        }

        Build();
        MacCalendarService.I.Refresh();

        var refresh = MacUi.Flat("Refresh", () => { MacCalendarService.I.Refresh(true); Build(); });
        root.Children.Add(MacUi.Row(8, refresh, MacUi.Text("Updates every 10 min", 9.5, Res("Lb.Text3"))));

        return new Border
        {
            Padding = new Thickness(16),
            CornerRadius = new CornerRadius(14),
            Background = Res("Lb.Panel"),
            BorderBrush = Res("Lb.Line"),
            BorderThickness = new Thickness(1),
            Child = root
        };
    }
}

/// <summary>Open to-dos and the next item, backed by the shared todos.json.</summary>
public sealed class TodosWidget : MacWidget
{
    private readonly TextBlock _count;
    private readonly TextBlock _next;
    private readonly Meter _progress;

    public override string Id => "todos";
    public override string Category => "productivity";
    public override string DisplayName => "To-dos";
    public override double Aspect => 2.3;

    public TodosWidget()
    {
        _count = MacUi.Text("0 open", 9.5, Res("Lb.Text3"));
        _next = MacUi.Text("No to-dos", 10.5, Res("Lb.Text"), FontWeight.Medium);
        _next.MaxWidth = 130;
        _progress = new Meter { Height = 3, Radius = 1.5, FillBrush = MacUi.Accent() };

        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(_count);
        stack.Children.Add(_next);
        stack.Children.Add(_progress);
        Content = new Border { Child = stack, Padding = new Thickness(6, 0, 6, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();

    private void Update()
    {
        var todos = MacRuntime.I.Todos;
        if (todos.Items.Count == 0)
        {
            _count.Text = "To-dos";
            _next.Text = "Nothing yet";
            _progress.Value = 0;
            return;
        }
        _count.Text = todos.OpenCount == 0 ? "All done" : todos.OpenCount + " open";
        _next.Text = todos.Next?.Text ?? "All done";
        _progress.Value = todos.Progress;
    }

    public override Control CreateCard()
    {
        var root = new StackPanel { Spacing = 10, Width = 300 };
        root.Children.Add(MacUi.Text("To-dos", 14, Res("Lb.Text"), FontWeight.SemiBold));

        var list = new StackPanel { Spacing = 6 };
        root.Children.Add(list);

        void Build()
        {
            list.Children.Clear();
            var todos = MacRuntime.I.Todos;
            if (todos.Items.Count == 0)
            {
                list.Children.Add(MacUi.Text("Nothing on the list.", 11, Res("Lb.Text3")));
                return;
            }
            foreach (var todo in todos.Items.ToList())
            {
                var text = MacUi.Text(todo.Text, 11.5, todo.Done ? Res("Lb.Text3") : Res("Lb.Text"));
                text.TextDecorations = todo.Done ? TextDecorations.Strikethrough : null;
                var row = new CheckBox { Content = text, IsChecked = todo.Done };
                row.IsCheckedChanged += (_, _) =>
                {
                    todos.Toggle(todo.Id);
                    Build();
                };
                list.Children.Add(row);
            }
        }

        Build();

        var entry = new TextBox { Watermark = "Add a to-do and press Enter", FontSize = 11.5 };
        entry.KeyDown += (_, e) =>
        {
            if (e.Key != Avalonia.Input.Key.Enter) return;
            var text = entry.Text?.Trim() ?? "";
            if (text.Length == 0) return;
            MacRuntime.I.Todos.Add(text);
            entry.Text = "";
            Build();
        };
        root.Children.Add(entry);

        return new Border
        {
            Padding = new Thickness(16),
            CornerRadius = new CornerRadius(14),
            Background = Res("Lb.Panel"),
            BorderBrush = Res("Lb.Line"),
            BorderThickness = new Thickness(1),
            Child = root
        };
    }
}



