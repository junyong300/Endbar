using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Endbar.Core;

namespace Endbar.UI.Widgets;

/// <summary>Calendar: your next event and how soon it starts.</summary>
public sealed class CalendarTile : WidgetBase
{
    private readonly TextBlock _dow;
    private readonly TextBlock _day;
    private readonly Border _dateBlock;
    private readonly FrameworkElement _calIcon;
    private readonly TextBlock _title;
    private readonly TextBlock _when;
    private readonly StackPanel _sources;
    private CalendarEvent? _shown;

    public override string Id => "calendar";
    public override string Category => "productivity";
    public override string DisplayName => "Calendar";
    public override double Aspect => 3.99;
    public override Color? Tint => Theme.ColorOf("Lb.Blue");
    public override double CardWidth => 420;

    // portrait (vertical dock): date chip, event title over two lines, "in 23 min"
    private readonly Grid _landscape;
    private readonly StackPanel _portrait;
    private readonly TextBlock _vDow;
    private readonly TextBlock _vDay;
    private readonly TextBlock _vTitle;
    private readonly TextBlock _vWhen;
    public override bool HasVerticalLayout => true;
    public override double VerticalAspect => 44.0 / 70;
    public override void OnDockOrientationChanged(bool vertical) => Content = vertical ? _portrait : _landscape;

    public CalendarTile()
    {
        var root = new Grid();
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        _dateBlock = new Border
        {
            Width = 26,
            Height = 26,
            CornerRadius = new CornerRadius(7),
            Background = Ui.A(Colors.White, 0.07),
            Margin = new Thickness(8, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        var dateStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        _dow = ProdKit.T("TUE", 5.4, Theme.Brush("Lb.Red"), FontWeights.Bold, TextAlignment.Center);
        _dow.HorizontalAlignment = HorizontalAlignment.Center;
        _day = ProdKit.T("20", 12.5, Theme.Brush("Lb.Text"), FontWeights.SemiBold, TextAlignment.Center);
        _day.HorizontalAlignment = HorizontalAlignment.Center;
        _day.FontFamily = Ui.NumFont;
        _day.Margin = new Thickness(0, -1, 0, 0);
        dateStack.Children.Add(_dow);
        dateStack.Children.Add(_day);
        _dateBlock.Child = dateStack;
        Grid.SetColumn(_dateBlock, 0);
        root.Children.Add(_dateBlock);

        _calIcon = CalIcon(9.6);
        _calIcon.Margin = new Thickness(8, 1, 0, 0);
        _calIcon.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(_calIcon, 1);
        root.Children.Add(_calIcon);

        var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(5.5, 0, 3, 0) };
        _title = ProdKit.T("Design review", 8.8, Theme.Brush("Lb.Text"), FontWeights.SemiBold);
        _when = ProdKit.T("4:05 PM · in 23 min", 6.2, Theme.Brush("Lb.Text2"), FontWeights.Medium);
        _when.Margin = new Thickness(0, 1, 0, 0);
        col.Children.Add(_title);
        col.Children.Add(_when);
        Grid.SetColumn(col, 2);
        root.Children.Add(col);

        _sources = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0)
        };
        Grid.SetColumn(_sources, 3);
        root.Children.Add(_sources);

        _landscape = root;
        _portrait = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 5, 4, 5) };
        var chip = new Border
        {
            Width = 26,
            Height = 26,
            CornerRadius = new CornerRadius(7),
            Background = Ui.A(Colors.White, 0.07),
            HorizontalAlignment = HorizontalAlignment.Center
        };
        var chipStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        _vDow = ProdKit.T("TUE", 5.4, Theme.Brush("Lb.Red"), FontWeights.Bold, TextAlignment.Center);
        _vDow.HorizontalAlignment = HorizontalAlignment.Center;
        _vDay = ProdKit.T("20", 12.5, Theme.Brush("Lb.Text"), FontWeights.SemiBold, TextAlignment.Center);
        _vDay.HorizontalAlignment = HorizontalAlignment.Center;
        _vDay.FontFamily = Ui.NumFont;
        _vDay.Margin = new Thickness(0, -1, 0, 0);
        chipStack.Children.Add(_vDow);
        chipStack.Children.Add(_vDay);
        chip.Child = chipStack;
        _portrait.Children.Add(chip);
        _vTitle = ProdKit.T("Design review", 6.6, Theme.Brush("Lb.Text"), FontWeights.SemiBold, TextAlignment.Center);
        _vTitle.TextWrapping = TextWrapping.Wrap;
        _vTitle.TextTrimming = TextTrimming.CharacterEllipsis;
        _vTitle.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        _vTitle.LineHeight = 8.4;
        _vTitle.MaxHeight = 16.9;   // two lines
        _vTitle.Margin = new Thickness(0, 4, 0, 0);
        _portrait.Children.Add(_vTitle);
        _vWhen = ProdKit.T("in 23 min", 5.6, Theme.Brush("Lb.Text2"), FontWeights.Medium, TextAlignment.Center);
        _vWhen.TextTrimming = TextTrimming.CharacterEllipsis;
        _vWhen.Margin = new Thickness(0, 1.5, 0, 0);
        _portrait.Children.Add(_vWhen);

        OnDockOrientationChanged(SettingsStore.Current.IsVertical);
    }

    /// <summary>Mirror the landscape texts into the portrait; the time part is dropped for width.</summary>
    private void SyncPortrait()
    {
        _vDow.Text = _dow.Text;
        _vDay.Text = _day.Text;
        _vTitle.Text = _title.Text;
        var when = _when.Text ?? "";
        int dot = when.IndexOf('·');
        _vWhen.Text = dot >= 0 ? when[(dot + 1)..].Trim() : when;
    }

    /// <summary>Blue rounded-square calendar glyph used on the tile and in the card.</summary>
    public static FrameworkElement CalIcon(double size, Color? color = null)
    {
        var fill = new SolidColorBrush(color ?? Color.FromRgb(0x0A, 0x84, 0xFF));
        var body = new Border { Width = size, Height = size, CornerRadius = new CornerRadius(size * 0.26), Background = fill };
        var g = new Grid();
        g.Children.Add(new Border
        {
            Height = size * 0.3,
            VerticalAlignment = VerticalAlignment.Top,
            Background = new SolidColorBrush(Color.FromArgb(0x66, 0xFF, 0xFF, 0xFF)),
            CornerRadius = new CornerRadius(size * 0.26, size * 0.26, 0, 0)
        });
        var dots = new UniformGrid { Rows = 2, Columns = 2, Margin = new Thickness(size * 0.2, size * 0.42, size * 0.2, size * 0.12) };
        for (int i = 0; i < 4; i++)
            dots.Children.Add(new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0xDD, 0xFF, 0xFF, 0xFF)),
                CornerRadius = new CornerRadius(size * 0.07),
                Margin = new Thickness(0.6)
            });
        g.Children.Add(dots);
        body.Child = g;
        return body;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var now = rt.Now;
            var ev = ProdData.NextEvent(now);
            if (ev == null)
            {
                _title.Text = "No events";
                _when.Text = "Calendar not connected";
                _dow.Text = "TODAY";
                _day.Text = now.Day.ToString();
                return;
            }
            _dow.Text = ev.Start.Date == now.Date
                ? "TODAY"
                : ev.Start.ToString("ddd", System.Globalization.CultureInfo.InvariantCulture).ToUpperInvariant();
            _day.Text = ev.Start.Day.ToString();
            _title.Text = ev.Title;
            _when.Text = $"{Hour12(ev.Start)} · {WhenText(ev.Start, now)}";
            if (!ReferenceEquals(ev, _shown))
            {
                _shown = ev;
                RebuildSources(ev);
            }
        }
        catch { }
        finally
        {
            try { SyncPortrait(); } catch { }
        }
    }

    public static string Hour12(DateTime t)
    {
        bool hour12 = SettingsStore.Current.Hour12;
        return hour12
            ? t.ToString("h:mm", System.Globalization.CultureInfo.InvariantCulture) + " " + t.ToString("tt", System.Globalization.CultureInfo.InvariantCulture).ToUpperInvariant()
            : t.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);
    }

    public static string WhenText(DateTime start, DateTime now)
    {
        var d = start - now;
        if (d.TotalMinutes < -1) return "started";
        if (d.TotalMinutes < 1) return "now";
        if (d.TotalMinutes < 60) return $"in {(int)Math.Round(d.TotalMinutes)} min";
        if (d.TotalHours < 24) return $"in {(int)d.TotalHours}h {d.Minutes}m";
        var days = (int)Math.Round(d.TotalDays);
        return days == 1 ? "tomorrow" : $"in {days} days";
    }

    private void RebuildSources(CalendarEvent ev)
    {
        _sources.Children.Clear();
        var keys = new List<string>();
        if (!keys.Contains(ev.Source)) keys.Add(ev.Source);
        foreach (var other in ProdData.AllEvents(DateTime.Now).Where(e => e.End >= DateTime.Now).OrderBy(e => e.Start))
        {
            if (!keys.Contains(other.Source)) keys.Add(other.Source);
            if (keys.Count >= 3) break;
        }
        foreach (var key in keys.Take(3))
        {
            var b = SourceBadge(key, 9);
            b.Margin = new Thickness(3.5, 0, 0, 0);
            _sources.Children.Add(b);
        }
    }

    public static FrameworkElement SourceBadge(string source, double size)
    {
        Color color;
        string glyph;
        switch (source)
        {
            case "Google": color = Color.FromRgb(0x0A, 0x84, 0xFF); glyph = ""; break;
            case "Outlook": color = Color.FromRgb(0x0F, 0x6C, 0xBD); glyph = "O"; break;
            case "iCloud": color = Color.FromRgb(0x8E, 0x8E, 0x93); glyph = ""; break;
            case "Stripe": color = Color.FromRgb(0x63, 0x5B, 0xFF); glyph = "S"; break;
            case "Renewal": color = Color.FromRgb(0xFF, 0x37, 0x5F); glyph = "R"; break;
            case "Payout": color = Color.FromRgb(0xBF, 0x5A, 0xF2); glyph = "$"; break;
            case "Tasks": color = Color.FromRgb(0xFF, 0x9F, 0x0A); glyph = "✓"; break;
            default: color = ProdKit.ColorFor(source); glyph = source.Length > 0 ? source[..1].ToUpperInvariant() : "C"; break;
        }
        if (source == "Google" || source == "iCloud") return CalIcon(size, color);
        var tb = ProdKit.T(glyph, size * 0.56, Brushes.White, FontWeights.Bold, TextAlignment.Center);
        tb.HorizontalAlignment = HorizontalAlignment.Center;
        return new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size / 2),
            Background = new SolidColorBrush(color),
            Child = tb
        };
    }

    public override FrameworkElement? CreateCard() => new CalendarCard();
}

/// <summary>Calendar card: month grid with event dots plus the agenda for the selected day.</summary>
public sealed class CalendarCard : Border
{
    private readonly Grid _grid;
    private readonly StackPanel _agenda;
    private readonly TextBlock _month;
    private readonly TextBlock _agendaTitle;
    private DateTime _monthStart;
    private DateTime _selected;

    public CalendarCard()
    {
        Padding = new Thickness(14);
        Width = 420;
        var now = DateTime.Now;
        _monthStart = new DateTime(now.Year, now.Month, 1);
        _selected = now.Date;

        var root = new StackPanel();
        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.Children.Add(ProdKit.CardTitle("Calendar"));

        var nav = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var today = ProdKit.PillButton("Today", () =>
        {
            _monthStart = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            _selected = DateTime.Now.Date;
            Rebuild();
        });
        today.Margin = new Thickness(0, 0, 8, 0);
        nav.Children.Add(today);
        nav.Children.Add(NavButton("‹", () => { _monthStart = _monthStart.AddMonths(-1); Rebuild(); }));
        nav.Children.Add(NavButton("›", () => { _monthStart = _monthStart.AddMonths(1); Rebuild(); }));
        Grid.SetColumn(nav, 1);
        header.Children.Add(nav);
        root.Children.Add(header);

        _month = ProdKit.T("October 2026", 13, Theme.Brush("Lb.Text"), FontWeights.SemiBold);
        _month.Margin = new Thickness(0, 12, 0, 6);
        root.Children.Add(_month);

        var week = new UniformGrid { Columns = 7, Height = 22 };
        foreach (var letter in new[] { "M", "T", "W", "T", "F", "S", "S" })
        {
            var tb = ProdKit.T(letter, 10, Theme.Brush("Lb.Text3"), FontWeights.SemiBold, TextAlignment.Center);
            tb.HorizontalAlignment = HorizontalAlignment.Center;
            week.Children.Add(tb);
        }
        root.Children.Add(week);
        _grid = new Grid();
        root.Children.Add(_grid);

        root.Children.Add(ProdKit.Line());
        _agendaTitle = ProdKit.SectionLabel("Agenda");
        root.Children.Add(_agendaTitle);
        _agenda = new StackPanel();
        root.Children.Add(_agenda);

        Child = root;
        ProdKit.OnCardTick(this, _ =>
        {
            var now = DateTime.Now;
            if (now.Minute == _builtMinute) return;
            _builtMinute = now.Minute;
            Rebuild();
        });
        Rebuild();
    }

    private int _builtMinute = -1;

    private static Border NavButton(string glyph, Action act)
    {
        var b = new Border
        {
            Width = 26,
            Height = 26,
            CornerRadius = new CornerRadius(7),
            Background = Ui.A(Colors.White, 0.08),
            Margin = new Thickness(0, 0, 4, 0),
            Cursor = System.Windows.Input.Cursors.Hand,
            Child = ProdKit.T(glyph, 13, Theme.Brush("Lb.Text"), FontWeights.SemiBold, TextAlignment.Center)
        };
        ((TextBlock)b.Child).HorizontalAlignment = HorizontalAlignment.Center;
        b.MouseLeftButtonUp += (_, e) => { e.Handled = true; act(); };
        return b;
    }

    private void Rebuild()
    {
        try
        {
            _month.Text = _monthStart.ToString("MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
            var events = ProdData.AllEvents(DateTime.Now);
            var byDay = new Dictionary<DateTime, List<CalendarEvent>>();
            foreach (var ev in events)
            {
                var d = ev.Start.Date;
                if (!byDay.TryGetValue(d, out var list)) byDay[d] = list = new List<CalendarEvent>();
                list.Add(ev);
            }

            _grid.Children.Clear();
            _grid.ColumnDefinitions.Clear();
            _grid.RowDefinitions.Clear();
            for (int c = 0; c < 7; c++) _grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            for (int r = 0; r < 6; r++) _grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            int offset = ((int)_monthStart.DayOfWeek + 6) % 7;
            int days = DateTime.DaysInMonth(_monthStart.Year, _monthStart.Month);
            var today = DateTime.Now.Date;
            for (int i = 0; i < 42; i++)
            {
                var date = _monthStart.AddDays(i - offset);
                var cell = DayCell(date, today, byDay.TryGetValue(date, out var evs) ? evs : null);
                Grid.SetColumn(cell, i % 7);
                Grid.SetRow(cell, i / 7);
                _grid.Children.Add(cell);
            }

            _agendaTitle.Text = _selected.Date == today
                ? "TODAY · " + _selected.ToString("ddd d MMM", System.Globalization.CultureInfo.InvariantCulture).ToUpperInvariant()
                : _selected.ToString("ddd d MMM", System.Globalization.CultureInfo.InvariantCulture).ToUpperInvariant();
            _agenda.Children.Clear();

            var dayEvents = byDay.TryGetValue(_selected, out var list2) ? list2.OrderBy(e => e.Start).ToList() : new List<CalendarEvent>();
            if (dayEvents.Count == 0)
            {
                _agenda.Children.Add(ProdKit.T("Nothing scheduled — enjoy the quiet.", 11.5, Theme.Brush("Lb.Text3")));
                var upcoming = events.Where(e => e.Start >= DateTime.Now).OrderBy(e => e.Start).Take(4).ToList();
                if (upcoming.Count > 0)
                {
                    var cap = ProdKit.T("Upcoming", 9.5, Theme.Brush("Lb.Text3"), FontWeights.SemiBold);
                    cap.Margin = new Thickness(0, 10, 0, 2);
                    _agenda.Children.Add(cap);
                    foreach (var ev in upcoming) _agenda.Children.Add(AgendaRow(ev, true));
                }
            }
            else
            {
                foreach (var ev in dayEvents.Take(6)) _agenda.Children.Add(AgendaRow(ev, false));
            }
        }
        catch { }
    }

    private Border DayCell(DateTime date, DateTime today, List<CalendarEvent>? events)
    {
        bool inMonth = date.Month == _monthStart.Month;
        bool isToday = date == today;
        bool selected = date == _selected;

        var g = new Grid { Height = 32 };
        var bg = new Border
        {
            CornerRadius = new CornerRadius(8),
            Background = selected ? Ui.A(Colors.White, 0.08) : Brushes.Transparent,
            Margin = new Thickness(1)
        };
        g.Children.Add(bg);

        var num = ProdKit.T(date.Day.ToString(), 11.5,
            inMonth ? Theme.Brush("Lb.Text") : Theme.Brush("Lb.Text3"),
            isToday ? FontWeights.SemiBold : FontWeights.Normal, TextAlignment.Center);
        num.HorizontalAlignment = HorizontalAlignment.Center;
        num.VerticalAlignment = VerticalAlignment.Top;
        num.Margin = new Thickness(0, 5, 0, 0);
        if (isToday)
        {
            var circle = new Border
            {
                Width = 21,
                Height = 21,
                CornerRadius = new CornerRadius(10.5),
                Background = Theme.Brush("Lb.Accent"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 2, 0, 0)
            };
            g.Children.Add(circle);
            num.Foreground = Brushes.White;
        }
        else if (selected)
        {
            num.Foreground = Theme.Brush("Lb.Text");
        }
        g.Children.Add(num);

        if (events is { Count: > 0 })
        {
            var dots = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, 4)
            };
            foreach (var ev in events.DistinctBy(e => e.Color).Take(3))
            {
                var d = ProdKit.Dot(4, new SolidColorBrush(ev.Color));
                d.Margin = new Thickness(1, 0, 1, 0);
                dots.Children.Add(d);
            }
            g.Children.Add(dots);
        }

        var hit = new Border { Background = Brushes.Transparent, Cursor = System.Windows.Input.Cursors.Hand };
        hit.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            _selected = date;
            if (date.Month != _monthStart.Month) _monthStart = new DateTime(date.Year, date.Month, 1);
            Rebuild();
        };
        g.Children.Add(hit);

        return new Border { Child = g, Margin = new Thickness(1, 1, 1, 1) };
    }

    private Grid AgendaRow(CalendarEvent ev, bool withDate)
    {
        var g = new Grid { Height = 34 };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var dot = ProdKit.Dot(7, new SolidColorBrush(ev.Color));
        dot.VerticalAlignment = VerticalAlignment.Center;
        dot.Margin = new Thickness(0, 0, 10, 0);
        g.Children.Add(dot);

        var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        col.Children.Add(ProdKit.T(ev.Title, 12, Theme.Brush("Lb.Text"), FontWeights.Medium));
        var sub = withDate
            ? ev.Start.ToString("ddd d MMM · ", System.Globalization.CultureInfo.InvariantCulture) + CalendarTile.Hour12(ev.Start)
            : CalendarTile.Hour12(ev.Start) + (string.IsNullOrEmpty(ev.Location) ? "" : " · " + ev.Location);
        col.Children.Add(ProdKit.T(sub, 10, Theme.Brush("Lb.Text3")));
        Grid.SetColumn(col, 1);
        g.Children.Add(col);

        var src = CalendarTile.SourceBadge(ev.Source, 14);
        src.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(src, 2);
        g.Children.Add(src);
        return g;
    }
}
