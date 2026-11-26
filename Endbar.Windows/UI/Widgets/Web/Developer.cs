using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Endbar.Core;
using Endbar.UI.Controls;

namespace Endbar.UI.Widgets;

// ---------------------------------------------------------------------------
//  Developer tiles: Resend, Linear, Supabase  (category "online")
// ---------------------------------------------------------------------------

internal sealed class ResendWidget : WidgetBase
{
    public override string Id => "resend";
    public override string Category => "online";
    public override string DisplayName => "Resend";
    public override double Aspect => 3.69;

    private readonly TextBlock _value;
    private readonly TextBlock _delta;

    public ResendWidget()
    {
        var tile = WebKit.Brand(WebKit.HexB("#000000"), WebIcons.Resend(19.0), 33, 7.8);

        _value = WebKit.Num("1,248", WebKit.ValueSize, WebKit.B("Lb.Text"));
        _value.FontFamily = Ui.NumFont;
        var delta = WebKit.Delta("12%", true, 7.0);
        _delta = (TextBlock)((StackPanel)delta).Children[1];
        var first = WebKit.ValueRow(_value, delta, 5.4);
        var second = WebKit.Label("emails · 7 days", 6.6);
        var text = WebKit.Lines(first, second);

        var spark = WebKit.Spark(WebStatsStore.ResendEmails, WebKit.B("Lb.Green"));
        Content = WebKit.StatRow(tile, text, spark);
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var s = WebStatsStore.I;
            _value.Text = s.ResendText;
            _delta.Text = s.ResendDelta + "%";
        }
        catch { }
    }

    public override double CardWidth => 360;
    public override FrameworkElement? CreateCard() => new ResendCard();
}

internal sealed class LinearWidget : WidgetBase
{
    public override string Id => "linear";
    public override string Category => "online";
    public override string DisplayName => "Linear";
    public override double Aspect => 3.84;
    public override Color? Tint => Color.FromRgb(0x5E, 0x6A, 0xD2);

    private readonly TextBlock _value;
    private readonly TextBlock _sub;

    public LinearWidget()
    {
        var tile = WebKit.Brand(WebKit.HexB("#5D6AD3"), WebIcons.Linear(19.1), 33, 7.8);

        _value = WebKit.Num("6", WebKit.ValueSize, WebKit.B("Lb.Text"));
        _value.FontFamily = Ui.NumFont;
        _sub = WebKit.Label("assigned · 2 in progress", 6.6);
        var text = WebKit.Lines(_value, _sub);

        var spark = WebKit.Spark(WebStatsStore.LinearSeries, WebKit.B("Lb.Text3"), null, WebKit.SparkW, WebKit.SparkH, true, false, 1.5);
        Content = WebKit.StatRow(tile, text, spark);
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var s = WebStatsStore.I;
            _value.Text = s.LinearAssigned.ToString();
            _sub.Text = $"assigned · {s.LinearInProgress} in progress";
        }
        catch { }
    }

    public override double CardWidth => 360;
    public override FrameworkElement? CreateCard() => new LinearCard();
}

internal sealed class SupabaseWidget : WidgetBase
{
    public override string Id => "supabase";
    public override string Category => "online";
    public override string DisplayName => "Supabase";
    public override double Aspect => 3.81;
    public override Color? Tint => Color.FromRgb(0x3E, 0xCF, 0x8E);

    private readonly TextBlock _value;
    private readonly TextBlock _delta;

    public SupabaseWidget()
    {
        var tile = WebKit.Brand(WebKit.HexB("#1C1C1C"), WebIcons.Supabase(18.8), 33, 7.8);

        _value = WebKit.Num("41.8K", WebKit.ValueSize, WebKit.B("Lb.Text"));
        _value.FontFamily = Ui.NumFont;
        var delta = WebKit.Delta("7%", true, 7.0);
        _delta = (TextBlock)((StackPanel)delta).Children[1];
        var first = WebKit.ValueRow(_value, delta, 5.6);
        var second = WebKit.Label("API requests · 24 hours", 6.6);
        var text = WebKit.Lines(first, second);

        var spark = WebKit.Spark(WebStatsStore.Supabase24, WebKit.B("Lb.Green"), null, WebKit.SparkW + 1, WebKit.SparkH);
        Content = WebKit.StatRow(tile, text, spark);
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var s = WebStatsStore.I;
            _value.Text = s.SupabaseText;
            _delta.Text = s.SupabaseDelta + "%";
        }
        catch { }
    }

    public override double CardWidth => 372;
    public override FrameworkElement? CreateCard() => new SupabaseCard();
}

// ---------------------------------------------------------------------------
//  Developer cards
// ---------------------------------------------------------------------------

internal sealed class ResendCard : Border
{
    public ResendCard()
    {
        var s = WebStatsStore.I;
        var green = Color.FromRgb(0x30, 0xD1, 0x58);
        var col = new StackPanel();
        col.Children.Add(WebKit.Header("Resend", WebKit.Pill("Last 7 days")));
        col.Children.Add(WebKit.Line(12, 12));

        var big = WebKit.Num(s.ResendText, 26, WebKit.B("Lb.Text"));
        big.FontFamily = Ui.NumFont;
        col.Children.Add(big);
        col.Children.Add(WebKit.Inline(WebKit.T("Emails sent", 10.5, WebKit.B("Lb.Text2"), FontWeights.Medium),
            WebKit.DeltaGap(WebKit.Delta(s.ResendDelta + "%", true, 10.5), 7)));

        var chart = WebKit.Chart(WebStatsStore.ResendEmails, green, 82, null, null, true,
            WebStatsStore.MonthLabel(13), WebStatsStore.MonthLabel(7), WebStatsStore.MonthLabel(0));
        chart.Margin = new Thickness(0, 12, 0, 0);
        col.Children.Add(chart);

        var breakdown = new Grid { Margin = new Thickness(0, 14, 0, 0) };
        for (int i = 0; i < 3; i++) breakdown.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        AddCell(breakdown, 0, WebStatsStore.Comma(s.ResendDelivered), "Delivered", null);
        AddCell(breakdown, 1, WebStatsStore.Comma(s.ResendOpened), "Opened", null);
        AddCell(breakdown, 2, WebStatsStore.Comma(s.ResendBounced), "Bounced", Color.FromRgb(0xFF, 0x45, 0x3A));
        col.Children.Add(breakdown);

        col.Children.Add(WebKit.Line(12, 10));
        col.Children.Add(WebKit.SectionLabel("Recent emails"));
        foreach (var mail in s.ResendRecent)
            col.Children.Add(WebKit.Row3(WebKit.IconSquare(Color.FromRgb(0x24, 0x29, 0x2E), "R", 18, 0.55),
                mail.Subject, mail.Sender, mail.Time, mail.Snippet, 28));

        Child = col;
        Width = 360;
        Padding = new Thickness(14);
        UseLayoutRounding = true;
    }

    internal static void AddCell(Grid host, int col, string value, string label, Color? tint)
    {
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var v = WebKit.Num(value, 15, tint is { } c ? new SolidColorBrush(c) : WebKit.B("Lb.Text"));
        sp.Children.Add(v);
        sp.Children.Add(WebKit.Label(label, 10));
        Grid.SetColumn(sp, col);
        host.Children.Add(sp);
    }
}

internal sealed class LinearCard : Border
{
    public LinearCard()
    {
        var s = WebStatsStore.I;
        var purple = Color.FromRgb(0x5D, 0x6A, 0xD3);
        var col = new StackPanel();
        col.Children.Add(WebKit.Header("Linear", WebKit.Pill("LUM team")));
        col.Children.Add(WebKit.Line(12, 10));

        var stats = new Grid();
        stats.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        stats.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        stats.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        ResendCard.AddCell(stats, 0, s.LinearAssigned.ToString(), "Assigned", null);
        ResendCard.AddCell(stats, 1, s.LinearInProgress.ToString(), "In progress", purple);
        ResendCard.AddCell(stats, 2, "1", "In review", Color.FromRgb(0xFF, 0x9F, 0x0A));
        col.Children.Add(stats);
        col.Children.Add(WebKit.Line(12, 10));

        col.Children.Add(WebKit.SectionLabel("Your issues"));
        foreach (var issue in s.LinearIssues)
        {
            var state = issue.State switch
            {
                "In progress" => Color.FromRgb(0xFF, 0x9F, 0x0A),
                "Review" => Color.FromRgb(0x30, 0xD1, 0x58),
                _ => Color.FromRgb(0xA1, 0xA1, 0xA8)
            };
            col.Children.Add(WebKit.Row3(WebKit.IconSquare(purple, "L", 18, 0.55),
                issue.Title, issue.Key + " · " + issue.Team, issue.State, null, 30, state));
        }

        Child = col;
        Width = 372;
        Padding = new Thickness(14);
        UseLayoutRounding = true;
    }
}

internal sealed class SupabaseCard : Border
{
    public SupabaseCard()
    {
        var s = WebStatsStore.I;
        var green = Color.FromRgb(0x3E, 0xCF, 0x8E);
        var col = new StackPanel();
        col.Children.Add(WebKit.Header("Supabase", WebKit.Pill("24 hours")));
        col.Children.Add(WebKit.Line(12, 12));

        var big = WebKit.Num(s.SupabaseText, 26, WebKit.B("Lb.Text"));
        big.FontFamily = Ui.NumFont;
        col.Children.Add(big);
        col.Children.Add(WebKit.Inline(WebKit.T("API requests", 10.5, WebKit.B("Lb.Text2"), FontWeights.Medium),
            WebKit.DeltaGap(WebKit.Delta(s.SupabaseDelta + "%", true, 10.5), 7),
            WebKit.Gap(WebKit.Label("· last 24 hours", 10.5), 6)));

        var chart = WebKit.Chart(WebStatsStore.Supabase24, Color.FromRgb(0x3E, 0xCF, 0x8E), 80, null, null, true,
            "00:00", "12:00", "23:00");
        chart.Margin = new Thickness(0, 12, 0, 0);
        col.Children.Add(chart);

        col.Children.Add(WebKit.Line(12, 10));
        col.Children.Add(WebKit.SectionLabel("Most requested tables"));
        foreach (var t in s.SupabaseTables)
            col.Children.Add(WebKit.Row3(WebKit.IconSquare(Color.FromRgb(0x1C, 0x1C, 0x1C), "S", 18, 0.55),
                t.Page, "", WebStatsStore.Comma(t.Value), (t.Share * 100).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "%", 28));

        Child = col;
        Width = 372;
        Padding = new Thickness(14);
        UseLayoutRounding = true;
    }
}

public static partial class WidgetCatalog
{
    static partial void RegisterDeveloper(WidgetRegistry r)
    {
        r.Register(() => new ResendWidget());
        r.Register(() => new LinearWidget());
        r.Register(() => new SupabaseWidget());
        OnlineMail.Register(r);
    }
}
