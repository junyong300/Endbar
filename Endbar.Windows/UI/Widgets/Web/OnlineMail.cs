using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Controls.Primitives;
using Endbar.Core;
using Endbar.UI.Controls;

namespace Endbar.UI.Widgets;

// ---------------------------------------------------------------------------
//  Online & mail tiles: GitHub Activity, GitHub, GitHub Overview, LeetCode
// ---------------------------------------------------------------------------

internal static class OnlineMail
{
    public static void Register(WidgetRegistry r)
    {
        r.Register(() => new GithubActivityWidget());
        r.Register(() => new GithubWidget());
        r.Register(() => new GithubOverviewWidget());
        r.Register(() => new LeetcodeStatsWidget());
    }
}

internal static class WebStat
{
    /// <summary>Small "12 today" style pair: bold number + muted label.</summary>
    public static StackPanel Pair(string number, string label, double numSize = 7.9, double labelSize = 6.9)
    {
        var num = WebKit.Num(number, numSize, WebKit.B("Eb.Text"));
        num.FontFamily = Ui.NumFont;
        var lab = WebKit.Label(label, labelSize);
        lab.Margin = new Thickness(1.5, 0, 0, 0);
        var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        sp.Children.Add(num);
        sp.Children.Add(lab);
        return sp;
    }

    public static StackPanel Group(StackPanel pair, double gap, FrameworkElement? before = null)
    {
        pair.Margin = new Thickness(gap, 0, 0, 0);
        var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        if (before is not null)
        {
            before.Margin = new Thickness(gap, 0, 4, 0);
            sp.Children.Add(before);
        }
        sp.Children.Add(pair);
        return sp;
    }
}

internal sealed class GithubActivityWidget : WidgetBase
{
    public override string Id => "github-activity";
    public override string Category => "online";
    public override string DisplayName => "GitHub Activity";
    public override double Aspect => 2.67;
    public override Color? Tint => Color.FromRgb(0x30, 0xD1, 0x58);

    private readonly TextBlock _today;
    private readonly TextBlock _week;
    private readonly TextBlock _streak;
    private readonly WebKit.LevelGrid _grid;

    public GithubActivityWidget()
    {
        var s = WebStatsStore.I;
        _today = WebKit.Num("6", 7.7, WebKit.B("Eb.Text"));
        _today.FontFamily = Ui.NumFont;
        _week = WebKit.Num("37", 7.7, WebKit.B("Eb.Text"));
        _week.FontFamily = Ui.NumFont;
        _streak = WebKit.Num("23", 7.7, WebKit.B("Eb.Text"));
        _streak.FontFamily = Ui.NumFont;

        var header = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(6.0, 5.4, 0, 0)
        };
        header.Children.Add(WebKit.Inline(_today, WebKit.Label(" today", 6.8)));
        ((TextBlock)((StackPanel)header.Children[0]).Children[1]).Margin = new Thickness(1.2, 0, 0, 0);
        var week = WebKit.Inline(_week, WebKit.Label(" week", 6.6));
        week.Margin = new Thickness(7.0, 0, 0, 0);
        ((TextBlock)week.Children[1]).Margin = new Thickness(1.4, 0, 0, 0);
        header.Children.Add(week);
        var streak = WebKit.Inline(WebIcons.Flame(7.0), _streak, WebKit.Label(" streak", 6.6));
        streak.Margin = new Thickness(7.6, 0, 0, 0);
        ((TextBlock)streak.Children[1]).Margin = new Thickness(3.2, 0, 0, 0);
        ((TextBlock)streak.Children[2]).Margin = new Thickness(1.4, 0, 0, 0);
        header.Children.Add(streak);

        _grid = new WebKit.LevelGrid
        {
            Columns = 13,
            Rows = 3,
            Cell = 5.9,
            Gap = 2.4,
            GapY = 1.9,
            Radius = 1.6,
            Levels = WebStatsStore.GitHubLevels,
            Palette = WebStatsStore.GitHubPalette(),
            Width = 13 * 5.9 + 12 * 2.4,
            Height = 3 * 5.9 + 2 * 1.9,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(6.2, 18.3, 0, 0),
            IsHitTestVisible = false
        };

        var root = new Grid();
        header.VerticalAlignment = VerticalAlignment.Top;
        root.Children.Add(header);
        root.Children.Add(_grid);
        Content = root;

        _ = s;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var s = WebStatsStore.I;
            _today.Text = s.GitHubToday.ToString();
            _week.Text = s.GitHubWeek.ToString();
            _streak.Text = s.GitHubStreak.ToString();
            var palette = WebStatsStore.GitHubPalette();
            if (!ReferenceEquals(_grid.Palette, palette)) _grid.Palette = palette;
        }
        catch { }
    }

    public override bool HasBadge => true;
    public override double CardWidth => 372;
    public override FrameworkElement? CreateCard() => new GithubActivityCard();
}

internal sealed class GithubWidget : WidgetBase
{
    public override string Id => "github";
    public override string Category => "online";
    public override string DisplayName => "GitHub";
    public override double Aspect => 2.98;

    private readonly TextBlock _value;
    private readonly TextBlock _sub;

    public GithubWidget()
    {
        _value = WebKit.Num("7", WebKit.ValueSize + 0.4, WebKit.B("Eb.Text"));
        _value.FontFamily = Ui.NumFont;
        _sub = WebKit.Label("Unread – yourname", 7.0);
        var text = WebKit.Lines(_value, _sub);
        text.Margin = new Thickness(11.7, 0, 0, 0);
        text.VerticalAlignment = VerticalAlignment.Center;

        var badge = WebIcons.GitHubInverse(13.9, WebKit.W(0.22));

        var root = new Grid();
        var left = new Grid();
        left.Children.Add(text);
        root.Children.Add(left);
        badge.HorizontalAlignment = HorizontalAlignment.Right;
        badge.VerticalAlignment = VerticalAlignment.Top;
        badge.Margin = new Thickness(0, 7.1, 7.1, 0);
        root.Children.Add(badge);
        Content = root;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var s = WebStatsStore.I;
            _value.Text = s.GitHubUnread.ToString();
            _sub.Text = "Unread – " + s.GitHubUser;
        }
        catch { }
    }

    public override bool HasBadge => true;
    public override double CardWidth => 360;
    public override FrameworkElement? CreateCard() => new GithubCard();
}

internal sealed class GithubOverviewWidget : WidgetBase
{
    public override string Id => "github-overview";
    public override string Category => "online";
    public override string DisplayName => "GitHub Overview";
    public override double Aspect => 2.83;

    private readonly TextBlock _unread;
    private readonly TextBlock _prs;
    private readonly TextBlock _stars;

    public GithubOverviewWidget()
    {
        var tile = WebKit.Brand(WebKit.HexB("#0D0D0D"), WebIcons.GitHubBadge(18.6), 33, 7.8);

        var rows = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        rows.Children.Add(Row("Unread", "7", out _unread));
        rows.Children.Add(Row("PRs", "3", out _prs));
        rows.Children.Add(Row("Stars", "248", out _stars));
        foreach (FrameworkElement el in rows.Children) el.Margin = new Thickness(0, 0.9, 0, 0.9);

        Content = WebKit.StatRow(tile, rows);
    }

    private static Grid Row(string label, string value, out TextBlock valueText)
    {
        var g = new Grid { Height = 8.4 };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var l = WebKit.Label(label, 6.7);
        valueText = WebKit.Num(value, 8.4, WebKit.B("Eb.Text"));
        valueText.HorizontalAlignment = HorizontalAlignment.Right;
        Grid.SetColumn(l, 0);
        Grid.SetColumn(valueText, 1);
        g.Children.Add(l);
        g.Children.Add(valueText);
        return g;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var s = WebStatsStore.I;
            _unread.Text = s.GhovUnread.ToString();
            _prs.Text = s.GhovPrs.ToString();
            _stars.Text = s.GhovStars.ToString();
        }
        catch { }
    }

    public override double CardWidth => 348;
    public override FrameworkElement? CreateCard() => new GithubOverviewCard();
}

internal sealed class LeetcodeStatsWidget : WidgetBase
{
    public override string Id => "leetcode-stats";
    public override string Category => "online";
    public override string DisplayName => "LeetCode Stats";
    public override double Aspect => 2.83;
    public override Color? Tint => Color.FromRgb(0xFF, 0xA1, 0x16);

    private readonly TextBlock _solved;
    private readonly TextBlock _streak;
    private readonly WebKit.LevelGrid _dots;

    public LeetcodeStatsWidget()
    {
        _solved = WebKit.Num("412", 7.8, WebKit.B("Eb.Text"));
        _solved.FontFamily = Ui.NumFont;
        _streak = WebKit.Num("14", 7.8, WebKit.B("Eb.Text"));
        _streak.FontFamily = Ui.NumFont;

        var left = WebKit.Inline(_solved, WebKit.Label(" solved", 6.8));
        ((TextBlock)left.Children[1]).Margin = new Thickness(1.6, 0, 0, 0);
        left.HorizontalAlignment = HorizontalAlignment.Left;
        left.Margin = new Thickness(6.0, 5.6, 0, 0);
        left.VerticalAlignment = VerticalAlignment.Top;

        var right = WebKit.Inline(WebIcons.Flame(7.0), _streak, WebKit.Label(" streak", 6.8));
        ((TextBlock)right.Children[1]).Margin = new Thickness(3.4, 0, 0, 0);
        ((TextBlock)right.Children[2]).Margin = new Thickness(1.6, 0, 0, 0);
        right.HorizontalAlignment = HorizontalAlignment.Right;
        right.Margin = new Thickness(0, 5.6, 6.3, 0);
        right.VerticalAlignment = VerticalAlignment.Top;

        _dots = new WebKit.LevelGrid
        {
            Columns = 13,
            Rows = 3,
            Cell = 5.7,
            GapX = 3.15,
            GapY = 1.2,
            Dots = true,
            Levels = WebStatsStore.LeetCodeLevels,
            Palette = WebStatsStore.LeetCodePalette(),
            Width = 13 * 5.7 + 12 * 3.2,
            Height = 3 * 5.7 + 2 * 1.3,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(6.75, 19.1, 0, 0),
            IsHitTestVisible = false
        };

        var root = new Grid();
        root.Children.Add(left);
        root.Children.Add(right);
        root.Children.Add(_dots);
        Content = root;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var s = WebStatsStore.I;
            _solved.Text = s.LeetCodeSolved.ToString();
            _streak.Text = s.LeetCodeStreak.ToString();
            var palette = WebStatsStore.LeetCodePalette();
            if (!ReferenceEquals(_dots.Palette, palette)) _dots.Palette = palette;
        }
        catch { }
    }

    public override double CardWidth => 348;
    public override FrameworkElement? CreateCard() => new LeetcodeCard();
}

// ---------------------------------------------------------------------------
//  Cards
// ---------------------------------------------------------------------------

internal sealed class GithubActivityCard : Border
{
    public GithubActivityCard()
    {
        var s = WebStatsStore.I;
        var col = new StackPanel();
        col.Children.Add(WebKit.Header("GitHub Activity", WebKit.Pill("@yourname")));
        col.Children.Add(WebKit.Line(12, 12));

        var stats = new Grid();
        for (int i = 0; i < 3; i++) stats.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        ResendCard.AddCell(stats, 0, s.GitHubToday.ToString(), "Today", null);
        ResendCard.AddCell(stats, 1, s.GitHubWeek.ToString(), "This week", null);
        ResendCard.AddCell(stats, 2, s.GitHubStreak.ToString(), "Day streak", Color.FromRgb(0xFF, 0x9F, 0x0A));
        col.Children.Add(stats);

        var grid = new WebKit.LevelGrid
        {
            Columns = 20,
            Rows = 5,
            Cell = 12.4,
            Gap = 3.2,
            Radius = 2.4,
            Levels = BigLevels(WebStatsStore.GitHubLevels, 100),
            Palette = WebStatsStore.GitHubPalette(),
            Width = 20 * 12.4 + 19 * 3.2,
            Height = 5 * 12.4 + 4 * 3.2,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 14, 0, 0)
        };
        col.Children.Add(grid);

        var legend = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
        legend.Children.Add(WebKit.Label("Less", 9.5));
        var palette = WebStatsStore.GitHubPalette();
        for (int i = 0; i < palette.Length; i++)
        {
            var cell = new Border
            {
                Width = 9,
                Height = 9,
                CornerRadius = new CornerRadius(2),
                Background = palette[i],
                Margin = new Thickness(i == 0 ? 6 : 3, 0, 0, 0)
            };
            legend.Children.Add(cell);
        }
        var more = WebKit.Label("More", 9.5);
        more.Margin = new Thickness(6, 0, 0, 0);
        legend.Children.Add(more);
        col.Children.Add(legend);

        col.Children.Add(WebKit.Line(12, 10));
        col.Children.Add(WebKit.SectionLabel("Recent commits"));
        foreach (var c in new (string Repo, string Message, string Time)[]
                 {
                     ("endbar/app", "fix: dock magnification on 4K", "12m"),
                     ("endbar/core", "feat: glass refraction pass", "1h"),
                     ("endbar/site", "docs: widget table", "3h"),
                     ("endbar/app", "refactor: widget slot host", "5h")
                 })
            col.Children.Add(WebKit.Row3(WebKit.IconSquare(Color.FromRgb(0x24, 0x29, 0x2E), "G", 18, 0.5),
                c.Message, c.Repo, c.Time, null, 28));

        Child = col;
        Width = 372;
        Padding = new Thickness(14);
        UseLayoutRounding = true;
    }

    private static int[] BigLevels(int[] source, int count)
    {
        var result = new int[count];
        for (int i = 0; i < count; i++) result[i] = source[(i * 7 + 3) % source.Length];
        return result;
    }
}

internal sealed class GithubCard : Border
{
    public GithubCard()
    {
        var s = WebStatsStore.I;
        var col = new StackPanel();
        var filter = new StackPanel { Orientation = Orientation.Horizontal };
        filter.Children.Add(WebKit.Pill("Unread", WebKit.W(0.12), WebKit.B("Eb.Text"), 10));
        var all = WebKit.Pill("All", null, WebKit.B("Eb.Text2"), 10);
        all.Margin = new Thickness(5, 0, 0, 0);
        filter.Children.Add(all);
        col.Children.Add(WebKit.Header("GitHub", filter));
        col.Children.Add(WebKit.Line(12, 10));

        col.Children.Add(WebKit.SectionLabel($"{s.GitHubUnread} unread notifications"));
        foreach (var n in s.GithubNotifications)
        {
            var dot = n.Unread ? Color.FromRgb(0x0A, 0x84, 0xFF) : Color.FromRgb(0x6E, 0x6E, 0x76);
            col.Children.Add(WebKit.Row3(WebKit.IconSquare(Color.FromRgb(0x24, 0x29, 0x2E), "G", 18, 0.5),
                n.Title, n.Repo + " · " + n.Reason, n.Time, null, 30, dot));
        }

        col.Children.Add(WebKit.Line(12, 10));
        col.Children.Add(WebKit.SectionLabel("Pull requests"));
        foreach (var repo in s.Repos)
        {
            col.Children.Add(WebKit.Row3(WebKit.IconSquare(repo.Accent, "P", 18, 0.55),
                repo.Name, repo.Pulls + " open pull request" + (repo.Pulls == 1 ? "" : "s"), repo.Stars + " ★", null, 28));
        }

        Child = col;
        Width = 360;
        Padding = new Thickness(14);
        UseLayoutRounding = true;
    }
}

internal sealed class GithubOverviewCard : Border
{
    public GithubOverviewCard()
    {
        var s = WebStatsStore.I;
        var col = new StackPanel();
        col.Children.Add(WebKit.Header("GitHub Overview", WebKit.Pill("@" + s.GitHubUser)));
        col.Children.Add(WebKit.Line(12, 10));

        var tiles = new Grid();
        for (int i = 0; i < 3; i++) tiles.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        ResendCard.AddCell(tiles, 0, s.GhovUnread.ToString(), "Unread", null);
        ResendCard.AddCell(tiles, 1, s.GhovPrs.ToString(), "Open PRs", Color.FromRgb(0x0A, 0x84, 0xFF));
        ResendCard.AddCell(tiles, 2, s.GhovStars.ToString(), "Stars", Color.FromRgb(0xFF, 0xD6, 0x0A));
        col.Children.Add(tiles);

        col.Children.Add(WebKit.Line(12, 10));
        col.Children.Add(WebKit.SectionLabel("Notifications"));
        foreach (var n in s.GithubNotifications)
        {
            var dot = n.Unread ? Color.FromRgb(0x0A, 0x84, 0xFF) : Color.FromRgb(0x6E, 0x6E, 0x76);
            col.Children.Add(WebKit.Row3(WebKit.IconSquare(Color.FromRgb(0x24, 0x29, 0x2E), "G", 18, 0.5),
                n.Title, n.Repo + " · " + n.Reason, n.Time, null, 30, dot));
        }

        col.Children.Add(WebKit.Line(12, 10));
        col.Children.Add(WebKit.SectionLabel("Pull requests"));
        foreach (var repo in s.Repos)
            col.Children.Add(WebKit.Row3(WebKit.IconSquare(repo.Accent, "P", 18, 0.55),
                repo.Name, repo.Pulls + " open", "+" + (repo.Stars % 9 + 1) + " today", null, 26));

        col.Children.Add(WebKit.Line(12, 10));
        col.Children.Add(WebKit.SectionLabel("Stars"));
        var stars = WebKit.Inline(WebKit.Num(s.GhovStars.ToString(), 20, WebKit.B("Eb.Text")),
            WebKit.DeltaGap(WebKit.Delta("+" + s.StarsThisWeek + " this week", true, 10), 8));
        col.Children.Add(stars);
        var chart = WebKit.Chart(WebStatsStore.StarSeries, Color.FromRgb(0xFF, 0xD6, 0x0A), 64, null, null, true,
            WebStatsStore.MonthLabel(13), WebStatsStore.MonthLabel(7), WebStatsStore.MonthLabel(0));
        chart.Margin = new Thickness(0, 8, 0, 0);
        col.Children.Add(chart);

        Child = col;
        Width = 348;
        Padding = new Thickness(14);
        UseLayoutRounding = true;
    }
}

internal sealed class LeetcodeCard : Border
{
    public LeetcodeCard()
    {
        var s = WebStatsStore.I;
        var orange = Color.FromRgb(0xFF, 0xA1, 0x16);
        var col = new StackPanel();
        col.Children.Add(WebKit.Header("LeetCode Stats", WebKit.Pill("@" + s.GitHubUser)));
        col.Children.Add(WebKit.Line(12, 12));

        var top = new Grid();
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var ring = new Ring
        {
            Value = s.LeetCodeSolved * 100.0 / s.LeetCodeTotal,
            Thickness = 6,
            RingBrush = new SolidColorBrush(orange),
            TrackBrush = WebKit.W(0.10),
            Width = 76,
            Height = 76,
            Margin = new Thickness(0, 0, 14, 0)
        };
        var ringText = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        ringText.Children.Add(WebKit.Num(s.LeetCodeSolved.ToString(), 18, WebKit.B("Eb.Text")));
        ringText.Children.Add(WebKit.Label("solved", 9.5));
        ring.Content = ringText;
        Grid.SetColumn(ring, 0);
        top.Children.Add(ring);

        var right = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        right.Children.Add(WebKit.Inline(WebKit.Label("Streak", 10.5),
            WebKit.Gap(WebKit.Num(s.LeetCodeStreak + " days", 12, WebKit.B("Eb.Text")), 6)));
        foreach (var d in new (string Name, string Value, Color C)[]
                 {
                     ("Easy", "148 / 190", Color.FromRgb(0x30, 0xD1, 0x58)),
                     ("Medium", "212 / 330", Color.FromRgb(0xFF, 0xD6, 0x0A)),
                     ("Hard", "52 / 120", Color.FromRgb(0xFF, 0x45, 0x3A))
                 })
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            row.Children.Add(new System.Windows.Shapes.Ellipse
            {
                Width = 6,
                Height = 6,
                Fill = new SolidColorBrush(d.C),
                Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            row.Children.Add(WebKit.Label(d.Name, 10.5));
            row.Children.Add(WebKit.Gap(WebKit.Num(d.Value, 10.5, WebKit.B("Eb.Text")), 6));
            right.Children.Add(row);
        }
        Grid.SetColumn(right, 1);
        top.Children.Add(right);
        col.Children.Add(top);

        col.Children.Add(WebKit.Line(12, 10));
        col.Children.Add(WebKit.SectionLabel("Recent submissions"));
        foreach (var sub in new (string Title, string Diff, string Time)[]
                 {
                     ("Two Sum", "Easy", "2h ago"), ("LRU Cache", "Medium", "1d ago"),
                     ("Median of Two Sorted Arrays", "Hard", "2d ago"),
                     ("Valid Parentheses", "Easy", "3d ago")
                 })
        {
            var c = sub.Diff switch
            {
                "Easy" => Color.FromRgb(0x30, 0xD1, 0x58),
                "Medium" => Color.FromRgb(0xFF, 0xD6, 0x0A),
                _ => Color.FromRgb(0xFF, 0x45, 0x3A)
            };
            col.Children.Add(WebKit.Row3(WebKit.IconSquare(orange, "L", 18, 0.55), sub.Title, sub.Diff, sub.Time, null, 26, c));
        }

        Child = col;
        Width = 348;
        Padding = new Thickness(14);
        UseLayoutRounding = true;
    }
}

