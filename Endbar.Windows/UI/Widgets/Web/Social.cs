using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Endbar.Core;
using Endbar.UI.Controls;

namespace Endbar.UI.Widgets;

// ---------------------------------------------------------------------------
//  Social tiles: X, TikTok, YouTube, Instagram, Gmail
// ---------------------------------------------------------------------------

internal static class SocialStat
{
    /// <summary>Shared 3-column social tile: brand squircle / value + handle.</summary>
    public static Grid Tile(Border brand, string value, string sub, bool delta = false)
    {
        var v = WebKit.Num(value, WebKit.ValueSize, WebKit.B("Eb.Text"));
        v.FontFamily = Ui.NumFont;
        var s = WebKit.Label(sub, 6.6);
        var text = WebKit.Lines(v, s);
        return WebKit.StatRow(brand, text);
    }
}

internal sealed class XProfileWidget : WidgetBase
{
    public override string Id => "x-profile";
    public override string Category => "social";
    public override string DisplayName => "X Profile";
    public override double Aspect => 2.83;

    private readonly TextBlock _value;

    public XProfileWidget()
    {
        var tile = WebKit.Brand(WebKit.HexB("#000000"), WebIcons.XMark(18.0), 33, 7.8);
        _value = WebKit.Num("2.4K", WebKit.ValueSize, WebKit.B("Eb.Text"));
        _value.FontFamily = Ui.NumFont;
        var text = WebKit.Lines(_value, WebKit.Label("followers", 6.6));
        Content = WebKit.StatRow(tile, text);
    }

    public override void OnTick(AppRuntime rt)
    {
        try { _value.Text = WebStatsStore.I.XFollowersText; } catch { }
    }

    public override double CardWidth => 348;
    public override FrameworkElement? CreateCard() => SocialCard.For(
        "X Profile", WebStatsStore.I.XName, WebStatsStore.I.XHandle, WebStatsStore.I.XFollowersText,
        "followers", WebStatsStore.XFollowers, Color.FromRgb(0xFF, 0xFF, 0xFF), WebIcons.XMark(15), Brushes.Black,
        WebStatsStore.I.XPosts);
}

internal sealed class TiktokWidget : WidgetBase
{
    public override string Id => "tiktok";
    public override string Category => "social";
    public override string DisplayName => "TikTok";
    public override double Aspect => 2.83;

    private readonly TextBlock _value;
    private readonly TextBlock _sub;

    public TiktokWidget()
    {
        var tile = WebKit.Brand(WebKit.HexB("#000000"), WebIcons.TikTok(17.8), 33, 7.8);
        _value = WebKit.Num("8.9K", WebKit.ValueSize, WebKit.B("Eb.Text"));
        _value.FontFamily = Ui.NumFont;
        _sub = WebKit.Label("@yourname", 6.8);
        var text = WebKit.Lines(_value, _sub);
        Content = WebKit.StatRow(tile, text);
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var s = WebStatsStore.I;
            _value.Text = s.TikTokText;
            _sub.Text = s.TikTokHandle;
        }
        catch { }
    }

    public override double CardWidth => 348;
    public override FrameworkElement? CreateCard() => SocialCard.For(
        "TikTok", WebStatsStore.I.TikTokName, WebStatsStore.I.TikTokHandle, WebStatsStore.I.TikTokText,
        "followers", WebStatsStore.TikTokFollowers, Color.FromRgb(0x25, 0xF4, 0xEE), WebIcons.TikTok(15), Brushes.Black,
        WebStatsStore.I.TikTokPosts);
}

internal sealed class YouTubeWidget : WidgetBase
{
    public override string Id => "youtube";
    public override string Category => "social";
    public override string DisplayName => "YouTube";
    public override double Aspect => 2.83;
    public override Color? Tint => Color.FromRgb(0xFF, 0x00, 0x00);

    private readonly TextBlock _value;
    private readonly TextBlock _sub;

    public YouTubeWidget()
    {
        var tile = WebKit.Brand(WebKit.HexB("#FF0000"), WebIcons.YouTube(18.9, 13.4), 33, 7.8);
        _value = WebKit.Num("12.4K", WebKit.ValueSize, WebKit.B("Eb.Text"));
        _value.FontFamily = Ui.NumFont;
        _sub = WebKit.Label("@yourchannel", 6.8);
        var text = WebKit.Lines(_value, _sub);
        Content = WebKit.StatRow(tile, text);
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var s = WebStatsStore.I;
            _value.Text = s.YouTubeText;
            _sub.Text = s.YouTubeHandle;
        }
        catch { }
    }

    public override double CardWidth => 348;
    public override FrameworkElement? CreateCard() => SocialCard.For(
        "YouTube", WebStatsStore.I.YouTubeName, WebStatsStore.I.YouTubeHandle, WebStatsStore.I.YouTubeText,
        "subscribers", WebStatsStore.YouTubeSubs, Color.FromRgb(0xFF, 0x00, 0x00), WebIcons.YouTube(16, 11.3), WebKit.HexB("#FF0000"),
        WebStatsStore.I.YouTubeVideos);
}

internal sealed class InstagramWidget : WidgetBase
{
    public override string Id => "instagram";
    public override string Category => "social";
    public override string DisplayName => "Instagram";
    public override double Aspect => 2.81;
    public override Color? Tint => Color.FromRgb(0xE1, 0x30, 0x6C);

    private readonly TextBlock _value;
    private readonly TextBlock _sub;

    public InstagramWidget()
    {
        var tile = WebKit.Brand(WebIcons.InstagramBrush(), WebIcons.Instagram(19.1), 33, 7.8);
        _value = WebKit.Num("21.7K", WebKit.ValueSize, WebKit.B("Eb.Text"));
        _value.FontFamily = Ui.NumFont;
        _sub = WebKit.Label("@northwind.studio", 6.8);
        var text = WebKit.Lines(_value, _sub);
        Content = WebKit.StatRow(tile, text);
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var s = WebStatsStore.I;
            _value.Text = s.InstagramText;
            _sub.Text = s.InstagramHandle;
        }
        catch { }
    }

    public override double CardWidth => 348;
    public override FrameworkElement? CreateCard() => SocialCard.For(
        "Instagram", WebStatsStore.I.InstagramName, WebStatsStore.I.InstagramHandle, WebStatsStore.I.InstagramText,
        "followers", WebStatsStore.InstagramFollowers, Color.FromRgb(0xE1, 0x30, 0x6C), WebIcons.Instagram(15),
        WebIcons.InstagramBrush(), WebStatsStore.I.InstagramPosts);
}

internal sealed class GmailWidget : WidgetBase
{
    public override string Id => "gmail";
    public override string Category => "social";
    public override string DisplayName => "Gmail";
    public override double Aspect => 2.83;
    public override Color? Tint => Color.FromRgb(0x0B, 0x6F, 0xEE);

    private readonly TextBlock _value;
    private readonly TextBlock _sub;

    public GmailWidget()
    {
        var tile = WebKit.Brand(WebIcons.GmailBrush(), WebIcons.Gmail(23.0), 33, 7.8);
        _value = WebKit.Num("12", WebKit.ValueSize, WebKit.B("Eb.Text"));
        _value.FontFamily = Ui.NumFont;
        _sub = WebKit.Label("Unread · +4 today", 6.8);
        var text = WebKit.Lines(_value, _sub);
        Content = WebKit.StatRow(tile, text);
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var s = WebStatsStore.I;
            _value.Text = s.GmailUnread.ToString();
            _sub.Text = $"Unread · +{s.GmailToday} today";
        }
        catch { }
    }

    public override bool HasBadge => true;
    public override double CardWidth => 372;
    public override FrameworkElement? CreateCard() => new GmailCard();
}

// ---------------------------------------------------------------------------
//  Social cards
// ---------------------------------------------------------------------------

internal sealed class SocialCard : Border
{
    private SocialCard(
        string title,
        string name,
        string handle,
        string countText,
        string unit,
        double[] series,
        Color accent,
        FrameworkElement mark,
        Brush brandFill,
        IReadOnlyList<PostRow> posts)
    {
        var col = new StackPanel();

        var brand = WebKit.Brand(brandFill, WebKit.Box(mark, 15), 24, 6.2);
        brand.Margin = new Thickness(0, 0, 9, 0);
        var nameCol = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        nameCol.Children.Add(WebKit.T(name, 12.5, WebKit.B("Eb.Text"), FontWeights.SemiBold));
        nameCol.Children.Add(WebKit.Label(handle, 10.5));
        var head = new StackPanel { Orientation = Orientation.Horizontal };
        head.Children.Add(brand);
        head.Children.Add(nameCol);

        int gained = (int)Math.Max(0, series[^1] - series[6]);
        col.Children.Add(WebKit.Header(title, WebKit.Pill("+" + WebStatsStore.Comma(gained) + " this week", WebKit.W(0.08), null, 10.5)));
        col.Children.Add(WebKit.Line(10, 10));

        var big = WebKit.Num(countText, 26, WebKit.B("Eb.Text"));
        big.FontFamily = Ui.NumFont;
        col.Children.Add(big);
        col.Children.Add(WebKit.Inline(WebKit.T(unit, 10.5, WebKit.B("Eb.Text2"), FontWeights.Medium),
            WebKit.DeltaGap(WebKit.Delta("+" + WebStatsStore.Comma(gained), true, 10.5), 7),
            WebKit.Gap(WebKit.Label("this week · " + handle, 10.5), 6)));

        var chart = WebKit.Chart(series, accent, 78, null, null, true,
            WebStatsStore.MonthLabel(13), WebStatsStore.MonthLabel(7), WebStatsStore.MonthLabel(0));
        chart.Margin = new Thickness(0, 12, 0, 0);
        col.Children.Add(chart);

        col.Children.Add(WebKit.Line(12, 10));
        col.Children.Add(WebKit.SectionLabel("Recent posts"));
        foreach (var p in posts)
        {
            var row = new Grid { Height = 34 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var mid = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            mid.Children.Add(WebKit.T(p.Title, 11.5, WebKit.B("Eb.Text"), FontWeights.Medium));
            mid.Children.Add(WebKit.Label(p.Meta + " · " + p.Time, 9.8));
            Grid.SetColumn(mid, 0);
            row.Children.Add(mid);
            var right = WebKit.Inline(WebKit.Dot(5, WebKit.W(0.25)), WebKit.Gap(WebKit.Label(p.Likes, 10), 5));
            right.HorizontalAlignment = HorizontalAlignment.Right;
            Grid.SetColumn(right, 1);
            row.Children.Add(right);
            col.Children.Add(row);
        }

        col.Children.Add(WebKit.Line(12, 8));
        var footer = new Grid();
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var note = WebKit.Label("Connected · sample data", 9.8);
        Grid.SetColumn(note, 0);
        footer.Children.Add(note);
        var pill = WebKit.Pill("Open profile", WebKit.W(0.09), WebKit.B("Eb.Text"), 10.5);
        Grid.SetColumn(pill, 1);
        footer.Children.Add(pill);
        col.Children.Add(footer);

        Child = col;
        Width = 348;
        Padding = new Thickness(14);
        UseLayoutRounding = true;
    }

    public static SocialCard For(string title, string name, string handle, string countText, string unit,
        double[] series, Color accent, FrameworkElement mark, Brush brandFill, IReadOnlyList<PostRow> posts) =>
        new(title, name, handle, countText, unit, series, accent, mark, brandFill, posts);
}

internal sealed class GmailCard : Border
{
    public GmailCard()
    {
        var s = WebStatsStore.I;
        var col = new StackPanel();
        col.Children.Add(WebKit.Header("Gmail", WebKit.Pill(s.GmailUnread + " unread")));
        col.Children.Add(WebKit.Line(12, 10));

        foreach (var m in s.Inbox)
        {
            var row = new Grid { Height = 46 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var avatar = new Border
            {
                Width = 24,
                Height = 24,
                CornerRadius = new CornerRadius(12),
                Background = new SolidColorBrush(m.Avatar),
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 4, 10, 0)
            };
            var initial = WebKit.T(m.Sender.Substring(0, 1).ToUpperInvariant(), 11, Brushes.White, FontWeights.SemiBold, TextAlignment.Center);
            initial.HorizontalAlignment = HorizontalAlignment.Center;
            initial.VerticalAlignment = VerticalAlignment.Center;
            avatar.Child = initial;
            Grid.SetColumn(avatar, 0);
            row.Children.Add(avatar);

            var mid = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 2, 8, 0) };
            var topLine = new StackPanel { Orientation = Orientation.Horizontal };
            var sender = WebKit.T(m.Sender, 11.5, WebKit.B("Eb.Text"), m.Unread ? FontWeights.SemiBold : FontWeights.Medium);
            topLine.Children.Add(sender);
            if (m.Unread)
            {
                var dot = new System.Windows.Shapes.Ellipse
                {
                    Width = 5,
                    Height = 5,
                    Fill = WebKit.B("Eb.Blue"),
                    Margin = new Thickness(5, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                topLine.Children.Add(dot);
            }
            mid.Children.Add(topLine);
            mid.Children.Add(WebKit.T(m.Subject, 11.5, m.Unread ? WebKit.B("Eb.Text") : WebKit.B("Eb.Text2"), m.Unread ? FontWeights.Medium : FontWeights.Normal));
            var snippet = WebKit.Label(m.Snippet, 9.8);
            snippet.Margin = new Thickness(0, 1, 0, 0);
            mid.Children.Add(snippet);
            Grid.SetColumn(mid, 1);
            row.Children.Add(mid);

            var time = WebKit.Label(m.Time, 9.8);
            time.VerticalAlignment = VerticalAlignment.Top;
            time.Margin = new Thickness(0, 3, 0, 0);
            Grid.SetColumn(time, 2);
            row.Children.Add(time);
            col.Children.Add(row);
        }

        col.Children.Add(WebKit.Line(12, 8));
        var footer = new Grid();
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var note = WebKit.Label(s.GmailToday + " new since midnight", 9.8);
        Grid.SetColumn(note, 0);
        footer.Children.Add(note);
        var pill = WebKit.Pill("Open Gmail", WebKit.W(0.09), WebKit.B("Eb.Text"), 10.5);
        Grid.SetColumn(pill, 1);
        footer.Children.Add(pill);
        col.Children.Add(footer);

        Child = col;
        Width = 372;
        Padding = new Thickness(14);
        UseLayoutRounding = true;
    }
}

public static partial class WidgetCatalog
{
    static partial void RegisterSocial(WidgetRegistry r)
    {
        r.Register(() => new XProfileWidget());
        r.Register(() => new TiktokWidget());
        r.Register(() => new YouTubeWidget());
        r.Register(() => new InstagramWidget());
        r.Register(() => new GmailWidget());
    }
}
