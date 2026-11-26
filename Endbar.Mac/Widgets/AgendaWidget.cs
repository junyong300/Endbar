using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Endbar.Mac.Widgets;

/// <summary>The next few events, so the dock shows an agenda rather than just one item.</summary>
public sealed class AgendaWidget : MacWidget
{
    private readonly StackPanel _lines = new() { Spacing = 1 };

    public override string Id => "agenda";
    public override string Category => "productivity";
    public override string DisplayName => "Agenda";
    public override double Aspect => 2.6;

    public AgendaWidget()
    {
        _lines.VerticalAlignment = VerticalAlignment.Center;
        Content = new Border { Child = _lines, Padding = new Thickness(7, 0, 7, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt)
    {
        MacCalendarService.I.Refresh();
        Update();
    }

    private void Update()
    {
        _lines.Children.Clear();
        var now = DateTime.Now;
        var upcoming = MacCalendarService.I.Events
            .Where(e => e.End >= now)
            .OrderBy(e => e.Start)
            .Take(3)
            .ToList();

        if (upcoming.Count == 0)
        {
            _lines.Children.Add(MacUi.Text("No events", 9.6, Res("Lb.Text3")));
            return;
        }

        foreach (var item in upcoming)
        {
            var row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(34)));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            row.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));

            var dot = MacUi.Dot(5, MacUi.A(item.Color, 1));
            dot.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(dot, 1);
            dot.Margin = new Thickness(0, 0, 5, 0);

            var when = MacUi.Text(Relative(item.Start, now), 8.4, Res("Lb.Text3"));
            Grid.SetColumn(when, 0);
            when.VerticalAlignment = VerticalAlignment.Center;

            var title = MacUi.Text(item.Title, 9.4, Res("Lb.Text"));
            title.TextTrimming = TextTrimming.CharacterEllipsis;
            title.MaxWidth = 96;
            Grid.SetColumn(title, 2);

            var time = MacUi.Text(item.AllDay ? "all day" : item.Start.ToString("HH:mm"), 8.4, Res("Lb.Text3"));
            Grid.SetColumn(time, 3);

            row.Children.Add(when);
            row.Children.Add(dot);
            row.Children.Add(title);
            row.Children.Add(time);
            _lines.Children.Add(row);
        }
    }

    /// <summary>Compact relative label used in the narrow first column.</summary>
    internal static string Relative(DateTime start, DateTime now)
    {
        var delta = start - now;
        if (delta <= TimeSpan.Zero) return "now";
        if (delta.TotalMinutes < 60) return "in " + Math.Max(1, (int)delta.TotalMinutes) + "m";
        if (delta.TotalHours < 10) return "in " + (int)delta.TotalHours + "h";
        return start.Date == now.Date
            ? start.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture)
            : start.ToString("ddd", System.Globalization.CultureInfo.InvariantCulture);
    }

    public override Control CreateCard()
    {
        var root = new StackPanel { Spacing = 8, Width = 320 };
        root.Children.Add(MacUi.Text("Agenda", 14, Res("Lb.Text"), FontWeight.SemiBold));
        var list = new StackPanel { Spacing = 6 };
        root.Children.Add(list);

        void Build()
        {
            list.Children.Clear();
            var now = DateTime.Now;
            var events = MacCalendarService.I.Events
                .Where(e => e.End >= now)
                .OrderBy(e => e.Start)
                .Take(8)
                .ToList();

            if (events.Count == 0)
            {
                list.Children.Add(MacUi.Text(
                    Endbar.Core.SettingsStore.Current.Calendars.Count == 0
                        ? "No calendar feeds added yet."
                        : "Nothing upcoming.",
                    11, Res("Lb.Text3")));
                return;
            }

            foreach (var item in events)
            {
                var head = MacUi.Row(6,
                    MacUi.Dot(6, MacUi.A(item.Color, 1)),
                    MacUi.Text(item.AllDay ? "All day" : item.Start.ToString("ddd HH:mm"), 10, Res("Lb.Text3")),
                    MacUi.Text(Relative(item.Start, now), 9.5, Res("Lb.Text3")));
                var title = MacUi.Text(item.Title, 11.5, Res("Lb.Text"), FontWeight.Medium);
                list.Children.Add(new StackPanel { Spacing = 2, Children = { head, title } });
            }
        }

        Build();
        var refresh = MacUi.Flat("Refresh", () => { MacCalendarService.I.Refresh(true); Build(); });
        root.Children.Add(refresh);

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
