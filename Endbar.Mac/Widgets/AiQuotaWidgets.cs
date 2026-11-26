using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Endbar.Core.Accounts;

namespace Endbar.Mac.Widgets;

public sealed record QuotaRow(string Label, double Percent, string Value, string Reset);

/// <summary>
/// Compact live quota tile: brand mark, the narrowest limit window and its percentage.
/// Clicking opens the detailed card with every reported window.
/// </summary>
public abstract class AiQuotaWidgetBase : MacWidget
{
    private readonly TextBlock _label;
    private readonly TextBlock _value;
    private readonly TextBlock _word;
    private readonly Meter _meter;

    protected abstract string Brand { get; }
    protected abstract string Glyph { get; }
    protected abstract string Title { get; }
    protected abstract string Status { get; }
    protected abstract IReadOnlyList<QuotaRow> Rows();
    protected abstract void Refresh();

    public override string Category => "ai";
    /// <summary>Matched to the Windows tiles so the dock keeps the same proportions.</summary>
    public override double Aspect => 2.74;

    /// <summary>Brand tint for bars; near-white brands borrow the theme text colour so they stay visible.</summary>
    protected IBrush BrandFill
    {
        get
        {
            var c = Col(Brand);
            return c.R > 200 && c.G > 200 && c.B > 200 ? Res("Lb.Text") : MacUi.A(c, 1);
        }
    }

    protected AiQuotaWidgetBase()
    {
        var brandColor = Col(Brand);
        var lightBrand = brandColor.R > 200 && brandColor.G > 200 && brandColor.B > 200;
        var badge = new Border
        {
            Width = 22,
            Height = 22,
            CornerRadius = new CornerRadius(6),
            Background = lightBrand ? MacUi.A(Colors.White, 0.92) : MacUi.A(brandColor, 0.20),
            Child = new TextBlock
            {
                Text = Glyph,
                FontSize = 12.5,
                FontWeight = FontWeight.SemiBold,
                Foreground = lightBrand ? MacUi.A(Color.Parse("#101014"), 1) : MacUi.A(brandColor, 1),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            },
            VerticalAlignment = VerticalAlignment.Center
        };

        _label = MacUi.Text("", 8.4, Res("Lb.Text3"));
        _value = MacUi.Number("-", 11.5, Res("Lb.Text"));
        _word = MacUi.Text(Core.AiMeasure.Caption, 7.4, Res("Lb.Text3"), align: TextAlignment.Right);
        _meter = new Meter { Height = 3, FillBrush = BrandFill, Radius = 1.5, Margin = new Thickness(0, 3, 0, 0) };

        var text = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Spacing = 0,
            VerticalAlignment = VerticalAlignment.Center
        };
        text.Children.Add(_label);
        text.Children.Add(_meter);

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        Grid.SetColumn(badge, 0);
        Grid.SetColumn(text, 1);
        var right = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Spacing = 0,
            VerticalAlignment = VerticalAlignment.Center
        };
        right.Children.Add(_value);
        right.Children.Add(_word);
        Grid.SetColumn(right, 2);
        text.Margin = new Thickness(6, 0, 6, 0);
        grid.Children.Add(badge);
        grid.Children.Add(text);
        grid.Children.Add(right);

        Content = new Border { Child = grid, Padding = new Thickness(6, 0, 6, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();

    private void Update()
    {
        var rows = Rows();
        var known = rows.Where(r => r.Percent >= 0).ToList();
        var pick = known.Count > 0 ? known.OrderBy(r => r.Percent).First() : null;

        _label.Text = pick?.Label ?? Title;
        _value.Text = pick is null ? "-" : pick.Value;
        _word.Text = Core.AiMeasure.Caption;
        _value.Foreground = pick is null ? Res("Lb.Text3") : Res("Lb.Text");
        _meter.Value = pick?.Percent ?? 0;
        _meter.FillBrush = BrandFill;
        _meter.Opacity = pick is null ? 0.25 : 1;
    }

    public override Control CreateCard()
    {        var root = new StackPanel { Spacing = 12, Width = 330 };

        var title = MacUi.Text(Title, 15, Res("Lb.Text"), FontWeight.SemiBold);
        var status = MacUi.Text(Status, 10.5, Res("Lb.Text3"));
        status.TextWrapping = TextWrapping.Wrap;
        status.MaxWidth = 300;
        root.Children.Add(new StackPanel { Spacing = 2, Children = { title, status } });

        var rows = new StackPanel { Spacing = 10 };

        // "Used" / "Left" switch — flips the global AI measure and every AI tile with it.
        Button? usedButton = null;
        Button? leftButton = null;
        var modeRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        usedButton = MeasureButton("Used", () => Core.AiUsageMeasure.Used, ApplyMode);
        leftButton = MeasureButton("Left", () => Core.AiUsageMeasure.Remaining, ApplyMode);
        modeRow.Children.Add(usedButton);
        modeRow.Children.Add(leftButton);
        root.Children.Add(modeRow);
        root.Children.Add(rows);

        var footer = new StackPanel { Spacing = 8 };
        var refresh = MacUi.Flat("Refresh", () => { Refresh(); Build(); });
        footer.Children.Add(MacUi.Row(8, refresh, MacUi.Text(Hint, 10, Res("Lb.Text3"))));
        root.Children.Add(footer);

        Build();

        return new Border
        {
            Padding = new Thickness(16),
            CornerRadius = new CornerRadius(14),
            Background = Res("Lb.Panel"),
            BorderBrush = Res("Lb.Line"),
            BorderThickness = new Thickness(1),
            Child = root
        };

        void Build()
        {
            rows.Children.Clear();
            var data = Rows();
            if (data.Count == 0)
            {
                var hint = MacUi.Text(EmptyHint, 11, Res("Lb.Text3"));
                hint.TextWrapping = TextWrapping.Wrap;
                hint.MaxWidth = 300;
                rows.Children.Add(hint);
            }
            foreach (var row in data)
            {
                rows.Children.Add(RowView(row));
            }
            status.Text = Status;
            if (usedButton is not null) StyleMeasureButton(usedButton, "Used", Core.AiUsageMeasure.Used);
            if (leftButton is not null) StyleMeasureButton(leftButton, "Left", Core.AiUsageMeasure.Remaining);
        }

        void ApplyMode()
        {
            Build();
            Refresh();
        }

        Button MeasureButton(string text, Func<Core.AiUsageMeasure> mode, Action after) => BuildMeasureButton(text, mode, after);
    }

    /// <summary>One half of the "Used / Left" switch.</summary>
    private static Button BuildMeasureButton(string text, Func<Core.AiUsageMeasure> mode, Action after)
    {
        var button = new Button
        {
            Content = MacUi.Text(text, 10.5, Res("Lb.Text2")),
            Padding = new Thickness(10, 4, 10, 4),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(7),
            Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand)
        };
        button.Click += (_, _) =>
        {
            var target = mode();
            if (Core.AiMeasure.Mode != target) Core.AiMeasure.Set(target);
            after();
        };
        return button;
    }

    private static void StyleMeasureButton(Button button, string text, Core.AiUsageMeasure mode)
    {
        var active = Core.AiMeasure.Mode == mode;
        button.Background = active ? MacUi.Accent(0.85) : Res("Lb.Hover");
        if (button.Content is TextBlock label)
        {
            label.Text = text;
            label.Foreground = active ? Brushes.White : Res("Lb.Text2");
        }
    }

    protected virtual string Hint => "Live from this Mac";

    /// <summary>Row for a reader that reports consumed quota.</summary>
    protected static QuotaRow Used(string label, double used, DateTimeOffset? reset)
    {
        var display = Core.AiMeasure.FromUsed(used);
        return new QuotaRow(label, display, Core.AiMeasure.Number(display), ClaudeQuotaWidget.Reset(reset));
    }

    /// <summary>Row for a reader that reports quota still available.</summary>
    protected static QuotaRow Remaining(string label, double remaining, DateTimeOffset? reset)
    {
        var display = Core.AiMeasure.FromRemaining(remaining);
        return new QuotaRow(label, display, Core.AiMeasure.Number(display), ClaudeQuotaWidget.Reset(reset));
    }

    /// <summary>Shown instead of an empty meter when the provider has no data.</summary>
    protected virtual string EmptyHint => "No usage reported for this account yet.";

    /// <summary>Narrow column layout: brand mark above the percentage.</summary>
    public override Control? CreateCompact()
    {
        var badge = new Border
        {
            Width = 18,
            Height = 18,
            CornerRadius = new CornerRadius(5),
            HorizontalAlignment = HorizontalAlignment.Center,
            Child = new TextBlock
            {
                Text = Glyph,
                FontSize = 10.5,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = Res("Lb.Text")
            }
        };
        var color = Col(Brand);
        var light = color.R > 200 && color.G > 200 && color.B > 200;
        badge.Background = light ? MacUi.A(Colors.White, 0.92) : MacUi.A(color, 0.20);
        if (badge.Child is TextBlock glyph) glyph.Foreground = light ? MacUi.A(Color.Parse("#101014"), 1) : MacUi.A(color, 1);

        var rows = Rows().Where(r => r.Percent >= 0).ToList();
        var pick = rows.Count > 0 && rows.Count < Rows().Count ? rows[0] : null;
        var value = new TextBlock
        {
            Text = pick?.Value ?? "-",
            FontSize = 9.4,
            FontFamily = MacUi.NumFont,
            HorizontalAlignment = HorizontalAlignment.Center,
            Foreground = pick is null ? Res("Lb.Text3") : Res("Lb.Text")
        };

        var stack = new StackPanel
        {
            Spacing = 2,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            Children = { badge, value }
        };
        return new Border { Child = stack, Padding = new Thickness(0, 3, 0, 3) };
    }

    private Control RowView(QuotaRow row)
    {
        var label = MacUi.Text(row.Label, 10.5, Res("Lb.Text2"));
        var value = MacUi.Text(row.Percent < 0 ? "-" : row.Value + " " + Core.AiMeasure.Word, 11, Res("Lb.Text"), FontWeight.Medium);
        var reset = MacUi.Text(row.Reset, 9.5, Res("Lb.Text3"), align: TextAlignment.Right);
        var meter = new Meter { Height = 4, Value = Math.Max(0, row.Percent), FillBrush = BrandFill, Radius = 2 };

        var head = new Grid();
        head.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        head.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
        head.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        Grid.SetColumn(label, 0);
        Grid.SetColumn(meter, 1);
        Grid.SetColumn(value, 2);
        meter.Margin = new Thickness(8, 0, 8, 0);
        meter.VerticalAlignment = VerticalAlignment.Center;
        head.Children.Add(label);
        head.Children.Add(meter);
        head.Children.Add(value);

        var stack = new StackPanel { Spacing = 3, Children = { head } };
        if (row.Reset.Length > 0) stack.Children.Add(reset);
        return stack;
    }
}

public sealed class ClaudeQuotaWidget : AiQuotaWidgetBase
{
    public override double Aspect => 2.74;
    public override string Id => "claude-usage";
    public override string DisplayName => "Claude Usage";
    protected override string Brand => "claude";
    protected override string Glyph => "✳";
    protected override string Title => "Claude";
    protected override string Status
    {
        get
        {
            var s = MacRuntime.I.ClaudeUsage.Snapshot;
            return s.Ok ? $"Live · {s.Plan}" : "Not connected · sign in with Claude Code";
        }
    }

    protected override void Refresh() => MacRuntime.I.ClaudeUsage.Poll(true);

    protected override IReadOnlyList<QuotaRow> Rows()
    {
        var s = MacRuntime.I.ClaudeUsage.Snapshot;
        if (!s.Ok) return Array.Empty<QuotaRow>();
        return new[]
        {
            Used("Session", s.SessionPercent, s.SessionReset),
            Used("Weekly", s.WeeklyPercent, s.WeeklyReset)
        };
    }

    internal static string Pct(double v) => Math.Round(Math.Clamp(v, 0, 100)).ToString("0") + "%";

    internal static string Reset(DateTimeOffset? reset)
    {
        if (reset is not { } r) return "";
        var left = r - DateTimeOffset.Now;
        if (left.TotalSeconds <= 0) return "resets now";
        if (left.TotalMinutes < 60) return $"resets in {Math.Max(1, (int)left.TotalMinutes)}m";
        if (left.TotalHours < 24) return $"resets in {(int)left.TotalHours}h {left.Minutes:00}m";
        return "resets " + r.LocalDateTime.ToString("ddd d MMM");
    }
}

public sealed class ChatGptQuotaWidget : AiQuotaWidgetBase
{
    public override double Aspect => 4.584;
    public override string Id => "chatgpt-usage";
    public override string DisplayName => "ChatGPT Usage";
    protected override string Brand => "chatgpt";
    protected override string Glyph => "◎";
    protected override string Title => "ChatGPT";
    protected override string Status
    {
        get
        {
            var s = MacRuntime.I.ChatGptUsage.Snapshot;
            return s.Ok ? $"Live · {(string.IsNullOrWhiteSpace(s.Plan) ? "Codex" : s.Plan)}" : "Not connected · sign in with Codex";
        }
    }

    protected override void Refresh() => MacRuntime.I.ChatGptUsage.Poll(true);

    protected override IReadOnlyList<QuotaRow> Rows()
    {
        var s = MacRuntime.I.ChatGptUsage.Snapshot;
        if (!s.Ok) return Array.Empty<QuotaRow>();
        var rows = new List<QuotaRow>
        {
            Used(Window(s.PrimaryWindowSeconds, "Session"), s.PrimaryPercent, s.PrimaryReset)
        };
        if (s.HasSecondary)
        {
            rows.Add(Used(Window(s.SecondaryWindowSeconds, "Weekly"), s.SecondaryPercent, s.SecondaryReset));
        }
        return rows;
    }

    private static string Window(int seconds, string fallback)
    {
        if (seconds <= 0) return fallback;
        if (seconds >= 6 * 86400) return "Weekly";
        if (seconds >= 86400) return seconds / 86400 + "d";
        return Math.Max(1, seconds / 3600) + "h";
    }
}

public sealed class OpenCodeQuotaWidget : AiQuotaWidgetBase
{
    public override double Aspect => 4.532;
    public override string Id => "opencode-plan-usage";
    public override string DisplayName => "OpenCode Plan Usage";
    protected override string Brand => "opencode";
    protected override string Glyph => "❯";
    protected override string Title => "OpenCode";
    protected override string Status => MacRuntime.I.OpenCodeUsage.Snapshot.Ok ? "Live" : "Not connected · add an OpenCode key";
    protected override string Hint => "Live from opencode.ai";
    protected override string EmptyHint => "Add your OpenCode key in Settings to read live usage.";

    protected override void Refresh() => MacRuntime.I.OpenCodeUsage.Poll(true);

    protected override IReadOnlyList<QuotaRow> Rows()
    {
        var s = MacRuntime.I.OpenCodeUsage.Snapshot;
        if (!s.Ok) return Array.Empty<QuotaRow>();
        return new[]
        {
            Used("Rolling", s.RollingPercent, s.RollingReset),
            Used("Weekly", s.WeeklyPercent, s.WeeklyReset),
            Used("Monthly", s.MonthlyPercent, s.MonthlyReset)
        };
    }
}

public sealed class GeminiQuotaWidget : AiQuotaWidgetBase
{
    public override double Aspect => 4.584;
    public override string Id => "gemini-usage";
    public override string DisplayName => "Gemini Usage";
    protected override string Brand => "gemini";
    protected override string Glyph => "✦";
    protected override string Title => "Gemini";
    protected override string Hint => "Live · Antigravity CLI";
    protected override string EmptyHint => "Install the Antigravity CLI and run `agy` once to sign in.";

    protected override string Status
    {
        get
        {
            var s = MacRuntime.I.AntigravityUsage.Snapshot;
            return s.Status;
        }
    }

    protected override void Refresh() => MacRuntime.I.AntigravityUsage.Poll(true);

    protected override IReadOnlyList<QuotaRow> Rows()
    {
        var snapshot = MacRuntime.I.AntigravityUsage.Snapshot;
        return snapshot.Rows
            .Where(r => r.Id is "gemini-5h" or "gemini-weekly")
            .OrderBy(r => r.Id == "gemini-weekly" ? 1 : 0)
            .Select(r => Remaining(r.Id == "gemini-weekly" ? "Weekly" : "5h", r.RemainingPercent, r.ResetAt))
            .ToArray();
    }
}









