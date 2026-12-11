using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Endbar.Core;
using Endbar.UI.Controls;

namespace Endbar.UI.Widgets;

/// <summary>
/// Thin rounded usage bar (track + green fill) used by every AI tile. Horizontal by default;
/// <see cref="Vertical"/> meters fill from the bottom up and stretch to the height they are given.
/// </summary>
public sealed class AiMeter : FrameworkElement
{
    private readonly Brush _track;
    private Brush _fill;
    private readonly bool _autoFill;
    private double _value;

    public bool Vertical { get; }

    public AiMeter(double height = 2.8, Brush? fill = null)
    {
        Height = height;
        MinWidth = 14;   // a shrunk tile keeps a stub of its bar
        _track = Theme.Brush("Eb.Track");
        _autoFill = fill is null;
        _fill = fill ?? MeasureBrush();
        VerticalAlignment = VerticalAlignment.Center;
    }

    private AiMeter(double thickness, bool vertical)
    {
        Vertical = vertical;
        Width = thickness;
        MinHeight = 12;   // a shrunk tile keeps a stub of its meter
        _track = Theme.Brush("Eb.Track");
        _autoFill = true;
        _fill = MeasureBrush();
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Stretch;
    }

    /// <summary>A meter that runs bottom-to-top, for columns in a vertical dock.</summary>
    public static AiMeter Column(double thickness = 3.4) => new(thickness, true);

    /// <summary>Green while "remaining" is shown, red while "used" is.</summary>
    private static Brush MeasureBrush() => Ui.FromHex(AiMeasure.BarHex);

    public double Value
    {
        get => _value;
        set
        {
            if (double.IsNaN(value)) return;
            var v = Math.Clamp(value, 0, 100);
            if (Math.Abs(v - _value) < 0.05) return;
            if (_autoFill) _fill = MeasureBrush();
            _value = v;
            InvalidateVisual();
        }
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (_autoFill) _fill = MeasureBrush();
        RenderCore(dc);
    }

    private void RenderCore(DrawingContext dc)
    {
        double w = ActualWidth > 0.1 ? ActualWidth : Width;
        double h = ActualHeight > 0.1 ? ActualHeight : Height;
        if (double.IsNaN(w) || double.IsNaN(h) || w <= 0.1 || h <= 0.1) return;
        double frac = Math.Clamp(_value, 0, 100) / 100.0;
        if (Vertical)
        {
            double r = w / 2;
            dc.DrawRoundedRectangle(_track, null, new Rect(0, 0, w, h), r, r);
            double fillH = h * frac;
            if (fillH <= 0.3) return;
            double fr = Math.Min(r, fillH / 2);
            dc.DrawRoundedRectangle(_fill, null, new Rect(0, h - fillH, w, fillH), fr, fr);
        }
        else
        {
            double r = h / 2;
            dc.DrawRoundedRectangle(_track, null, new Rect(0, 0, w, h), r, r);
            double fillW = w * frac;
            if (fillW <= 0.3) return;
            dc.DrawRoundedRectangle(_fill, null, new Rect(0, 0, fillW, h), Math.Min(r, fillW / 2), Math.Min(r, fillW / 2));
        }
    }
}

/// <summary>One limit line inside a brand tile: label | bar | reset hint | value.</summary>
public sealed class AiRowLine : Grid
{
    private readonly AiMeter? _meter;
    private readonly TextBlock _label;
    private readonly TextBlock _reset;
    private readonly TextBlock _value;

    public AiRowLine(double labelWidth, bool showBar, double labelSize = 7.8, double valueSize = 8.2, double resetSize = 6.8)
    {
        Height = 11.2;
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(labelWidth) });
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        _label = Ui.Text("", labelSize, Theme.Brush("Eb.Text"), FontWeights.SemiBold);
        _label.FontFamily = Ui.TxtFont;
        _label.TextTrimming = TextTrimming.CharacterEllipsis;
        _label.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(_label, 0);
        Children.Add(_label);

        _meter = showBar ? new AiMeter(2.4) : null;
        if (_meter != null)
        {
            _meter.Margin = new Thickness(0, 0, 4.5, 0);
            Grid.SetColumn(_meter, 1);
            Children.Add(_meter);
        }

        _reset = Ui.Text("", resetSize, Theme.Brush("Eb.Text2"), FontWeights.Medium);
        _reset.FontFamily = Ui.TxtFont;
        _reset.TextAlignment = TextAlignment.Right;
        _reset.HorizontalAlignment = HorizontalAlignment.Right;
        _reset.MinWidth = 26;
        _reset.Margin = new Thickness(0, 0, 4.5, 0);
        Grid.SetColumn(_reset, 2);
        Children.Add(_reset);

        _value = Ui.Num("", valueSize, Theme.Brush("Eb.Text"));
        _value.FontFamily = Ui.NumFont;
        _value.TextAlignment = TextAlignment.Right;
        _value.HorizontalAlignment = HorizontalAlignment.Right;
        _value.MinWidth = 20;
        Grid.SetColumn(_value, 3);
        Children.Add(_value);
    }

    public void Set(AiRow row)
    {
        _label.Text = row.Label;
        _reset.Text = row.Reset;
        _value.Text = row.Value;
        if (_meter != null)
        {
            _meter.Visibility = row.HasBar && row.Percent >= 0 ? Visibility.Visible : Visibility.Hidden;
            if (row.HasBar && row.Percent >= 0) _meter.Value = row.Percent;
        }
    }
}

// =============================================================================================
//  Portrait building blocks (vertical dock). The dock is one tile thick there (44 design px),
//  so limits become side-by-side columns with bottom-up meters instead of stacked rows.
// =============================================================================================

/// <summary>One usage window shown as a column: value on top, meter, short window label below.</summary>
public sealed record AiColumnData(string Label, double Percent, string Value, string? Brand = null);

/// <summary>Side-by-side vertical meters for the narrow portrait dock.</summary>
public sealed class AiColumns : Grid
{
    private readonly List<(TextBlock Value, TextBlock Mode, AiMeter Meter, TextBlock Label)> _cols = new();
    private string _shape = "";

    public void Set(IReadOnlyList<AiColumnData> data)
    {
        var shape = string.Join("|", data.Select(d => d.Brand ?? "-"));
        if (shape != _shape) Build(data);
        for (int i = 0; i < _cols.Count && i < data.Count; i++)
        {
            var (value, mode, meter, label) = _cols[i];
            SetValue(value, mode, data[i].Value, data.Count >= 3);
            meter.Value = data[i].Percent;
            label.Text = data[i].Brand is { } brand ? BrandShort(brand) : Short(data[i].Label);
        }
    }

    private void Build(IReadOnlyList<AiColumnData> data)
    {
        _shape = string.Join("|", data.Select(d => d.Brand ?? "-"));
        Children.Clear();
        ColumnDefinitions.Clear();
        RowDefinitions.Clear();
        _cols.Clear();
        for (int i = 0; i < data.Count; i++)
        {
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var col = new Grid();
            col.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            col.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            col.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            col.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            col.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var value = new TextBlock
            {
                FontFamily = Ui.NumFont,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.Brush("Eb.Text"),
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.NoWrap,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Grid.SetRow(value, 1);
            col.Children.Add(value);

            var mode = Ui.Text("", 4.8, Theme.Brush("Eb.Text2"), FontWeights.Medium);
            mode.FontFamily = Ui.TxtFont;
            mode.HorizontalAlignment = HorizontalAlignment.Center;
            mode.TextAlignment = TextAlignment.Center;
            mode.TextWrapping = TextWrapping.NoWrap;
            Grid.SetRow(mode, 2);
            col.Children.Add(mode);

            var meter = AiMeter.Column(3.6);
            meter.Margin = new Thickness(0, 2, 0, 2);
            Grid.SetRow(meter, 3);
            col.Children.Add(meter);

            var label = Ui.Text("", 6.2, Theme.Brush("Eb.Text2"), FontWeights.SemiBold);
            label.FontFamily = Ui.TxtFont;
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.TextAlignment = TextAlignment.Center;
            label.TextWrapping = TextWrapping.NoWrap;
            label.TextTrimming = TextTrimming.CharacterEllipsis;
            Grid.SetRow(label, 4);
            col.Children.Add(label);

            Grid.SetColumn(col, i);
            Children.Add(col);
            _cols.Add((value, mode, meter, label));
        }
    }

    private static void SetValue(TextBlock value, TextBlock mode, string text, bool narrow)
    {
        var compact = text.Trim();
        var modeText = "";
        if (compact.EndsWith(" left", StringComparison.OrdinalIgnoreCase))
        {
            compact = compact[..^5].TrimEnd();
            modeText = "left";
        }
        else if (compact.EndsWith(" used", StringComparison.OrdinalIgnoreCase))
        {
            compact = compact[..^5].TrimEnd();
            modeText = "used";
        }
        var percent = compact.EndsWith('%');
        var number = percent ? compact[..^1] : compact;
        value.Inlines.Clear();
        value.Inlines.Add(new Run(number) { FontSize = narrow ? 6.6 : 7.3 });
        if (percent) value.Inlines.Add(new Run("%") { FontSize = 4.4, Foreground = Theme.Brush("Eb.Text2") });
        mode.Text = modeText;
    }

    private static string BrandShort(string brand) => brand.ToLowerInvariant() switch
    {
        "claude" => "CL",
        "opencode" => "OC",
        _ => Short(brand)
    };

    /// <summary>Window name short enough for a column: Session → 5H, Weekly → WK, Monthly → MO.</summary>
    public static string Short(string label)
    {
        var l = (label ?? "").Trim();
        var lower = l.ToLowerInvariant();
        if (lower.StartsWith("session") || lower.StartsWith("rolling")) return "5H";
        if (lower.StartsWith("week")) return "WK";
        if (lower.StartsWith("month")) return "MO";
        if (lower.StartsWith("day") || lower == "daily") return "DAY";
        if (l.Length <= 3) return l.ToUpperInvariant();
        return l[..3].ToUpperInvariant();
    }
}

/// <summary>A line for a value without a meter (most used model, balance...): value over label.</summary>
public sealed class AiStatLine : StackPanel
{
    private readonly TextBlock _value;
    private readonly TextBlock _label;

    public AiStatLine(double valueSize = 7.4)
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        Margin = new Thickness(0, 1.5, 0, 0);
        _value = Ui.Num("", valueSize, Theme.Brush("Eb.Text"));
        _value.FontFamily = Ui.NumFont;
        _value.HorizontalAlignment = HorizontalAlignment.Center;
        _value.TextAlignment = TextAlignment.Center;
        _label = Ui.Text("", 5.2, Theme.Brush("Eb.Text2"), FontWeights.Medium);
        _label.FontFamily = Ui.TxtFont;
        _label.HorizontalAlignment = HorizontalAlignment.Center;
        _label.TextAlignment = TextAlignment.Center;
        _label.TextTrimming = TextTrimming.CharacterEllipsis;
        Children.Add(_value);
        Children.Add(_label);
    }

    public void Set(string value, string label)
    {
        _value.Text = value;
        _label.Text = label;
    }
}

/// <summary>Brand badge on top, then the tile's portrait content.</summary>
internal static class AiPortrait
{
    public static Grid Shell(string brand, double badgeSize, out Grid body, double badgeWidth = double.NaN, double radius = -1)
    {
        var root = new Grid { Margin = new Thickness(4, 6, 4, 5) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var badge = AiBrands.Badge(brand, badgeSize, radius);
        if (!double.IsNaN(badgeWidth)) badge.Width = badgeWidth;
        badge.HorizontalAlignment = HorizontalAlignment.Center;
        badge.Margin = new Thickness(0, 0, 0, 4.5);
        root.Children.Add(badge);
        body = new Grid();
        Grid.SetRow(body, 1);
        root.Children.Add(body);
        return root;
    }

    public static Border Divider() => new()
    {
        Height = 0.7,
        Background = Theme.Brush("Eb.Line"),
        Margin = new Thickness(3, 3.5, 3, 1)
    };
}

// =============================================================================================
//  Brand tiles with a list of limit rows
// =============================================================================================

/// <summary>Common shape: square brand badge on the left, a stack of limit lines.</summary>
public class AiBrandRowsTile : WidgetBase
{
    private readonly string _brand;
    private readonly Grid _horizontal;
    private readonly StackPanel _rows;
    private readonly List<AiRowLine> _lines = new();
    private readonly Grid _vertical;
    private readonly AiColumns _columns = new();
    private readonly StackPanel _stats = new();
    private readonly List<AiStatLine> _statLines = new();

    protected double BadgeSize = 32;
    protected double LabelWidth = 46;
    protected double LabelSize = 7.8;
    protected double ValueSize = 8.2;
    protected double ResetSize = 6.8;
    protected double RowHeight = 0;
    protected bool ShowBars = true;
    private int _rowCount = -1;

    public override string Category => "ai";
    public override double Radius => 8.5;
    public override string Id { get; }
    public override string DisplayName { get; }
    public override double Aspect { get; }

    public override bool HasVerticalLayout => true;

    /// <summary>Badge + meter columns (~84 px), plus a line per value that has no meter.</summary>
    public override double VerticalAspect
    {
        get
        {
            int stats = 0;
            try { stats = Plan?.Rows.Count(r => !(ShowBars && r.HasBar)) ?? 0; } catch { }
            return WidgetSlot.DesignHeight / (84 + stats * 17);
        }
    }

    protected AiBrandRowsTile(string id, string name, double aspect, string brand)
    {
        Id = id;
        DisplayName = name;
        Aspect = aspect;
        _brand = brand;

        _horizontal = new Grid { Margin = new Thickness(6, 0, 6, 0) };
        _horizontal.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _horizontal.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var badge = AiBrands.Badge(brand, BadgeSize);
        badge.VerticalAlignment = VerticalAlignment.Center;
        badge.Margin = new Thickness(0, 0, 7, 0);
        Grid.SetColumn(badge, 0);
        _horizontal.Children.Add(badge);

        _rows = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 3) };
        Grid.SetColumn(_rows, 1);
        _horizontal.Children.Add(_rows);

        _vertical = AiPortrait.Shell(brand, 21, out var body);
        body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        body.Children.Add(_columns);
        Grid.SetRow(_stats, 1);
        body.Children.Add(_stats);

        OnDockOrientationChanged(SettingsStore.Current.IsVertical);
    }

    public override void OnDockOrientationChanged(bool vertical) => Content = vertical ? _vertical : _horizontal;

    protected virtual AiPlan? Plan => AiUsageStore.I.PlanFor(_brand);

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var plan = Plan;
            if (plan == null) return;
            if (_rowCount != plan.Rows.Count) Build(plan);
            for (int i = 0; i < _lines.Count && i < plan.Rows.Count; i++) _lines[i].Set(plan.Rows[i]);
            UpdatePortrait(plan);
        }
        catch
        {
            // never let a widget tick bring the dock down
        }
    }

    private void UpdatePortrait(AiPlan plan)
    {
        var metered = plan.Rows.Where(r => ShowBars && r.HasBar).ToList();
        _columns.Set(metered.Select(r => new AiColumnData(r.Label, r.Percent, r.Value)).ToList());

        var other = plan.Rows.Where(r => !(ShowBars && r.HasBar)).ToList();
        if (_statLines.Count != other.Count)
        {
            _stats.Children.Clear();
            _statLines.Clear();
            if (other.Count > 0 && metered.Count > 0) _stats.Children.Add(AiPortrait.Divider());
            foreach (var _ in other)
            {
                var line = new AiStatLine();
                _statLines.Add(line);
                _stats.Children.Add(line);
            }
        }
        for (int i = 0; i < other.Count; i++) _statLines[i].Set(other[i].Value, other[i].Label);
    }

    private void Build(AiPlan plan)
    {
        _rows.Children.Clear();
        _lines.Clear();
        _rowCount = plan.Rows.Count;
        foreach (var _ in plan.Rows)
        {
            var line = new AiRowLine(LabelWidth, ShowBars, LabelSize, ValueSize, ResetSize);
            if (RowHeight > 0) line.Height = RowHeight;
            _lines.Add(line);
            _rows.Children.Add(line);
        }
    }
}

public sealed class ChatGptUsageTile : AiBrandRowsTile
{
    public ChatGptUsageTile() : base("chatgpt-usage", "ChatGPT Usage", 4.58, "chatgpt") { }

    protected override AiPlan? Plan => AiLive.ChatGptRows();

    public override double CardWidth => AiCards.Width;
    public override FrameworkElement? CreateCard() => AiCards.ChatGpt();
}

public sealed class GeminiUsageTile : AiBrandRowsTile
{
    public GeminiUsageTile() : base("gemini-usage", "Gemini Usage", 4.58, "gemini") { }

    protected override AiPlan? Plan => AiLive.GeminiRows();

    public override double CardWidth => AiCards.Width;
    public override FrameworkElement? CreateCard() => AiCards.Gemini();
}

public sealed class GrokUsageTile : AiBrandRowsTile
{
    public GrokUsageTile() : base("grok-usage", "Grok Usage", 4.58, "grok") { }
}

public sealed class GlmUsageTile : AiBrandRowsTile
{
    public GlmUsageTile() : base("glm-usage", "GLM Usage", 4.58, "glm") { }
}

public sealed class CursorUsageTile : AiBrandRowsTile
{
    public CursorUsageTile() : base("cursor-usage", "Cursor Usage", 4.58, "cursor")
    {
        RowHeight = 13;
        LabelSize = 6.8;
        ValueSize = 7.8;
    }
}

public sealed class ClaudePlanUsageTile : AiBrandRowsTile
{
    public ClaudePlanUsageTile() : base("claude-plan-usage", "Claude Plan Usage", 5.07, "claude")
    {
        LabelWidth = 43;
        RowHeight = 10.8;
    }

    public override double CardWidth => AiCards.Width;
    public override FrameworkElement? CreateCard() => AiCards.ClaudePlanUsage();

    protected override AiPlan? Plan => AiLive.ClaudeRows();
}

/// <summary>OpenCode plan usage: Rolling / Weekly / Monthly windows, each with its bar.</summary>
public sealed class OpenCodePlanUsageTile : AiBrandRowsTile
{
    public OpenCodePlanUsageTile() : base("opencode-plan-usage", "OpenCode Plan Usage", 4.53, "opencode")
    {
        LabelWidth = 40;
        RowHeight = 10.6;
    }

    protected override AiPlan? Plan => AiLive.OpenCodeRows();

    public override double CardWidth => AiCards.Width;
    public override FrameworkElement? CreateCard() => AiCards.OpenCode();
}

/// <summary>DeepSeek: three label / value lines, no bars (balance gets the big number).</summary>
public sealed class DeepseekBalanceTile : WidgetBase
{
    private readonly List<TextBlock> _labels = new();
    private readonly List<TextBlock> _values = new();
    private readonly List<AiStatLine> _portraitLines = new();
    private readonly Grid _horizontal;
    private readonly Grid _vertical;

    public override double Radius => 8.5;
    public override string Id => "deepseek-balance";
    public override string Category => "ai";
    public override string DisplayName => "DeepSeek Balance";
    public override double Aspect => 4.58;
    public override bool HasVerticalLayout => true;
    public override double VerticalAspect => 44.0 / 96;

    public DeepseekBalanceTile()
    {
        _horizontal = new Grid { Margin = new Thickness(6, 0, 6, 0) };
        _horizontal.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _horizontal.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var badge = AiBrands.Badge("deepseek", 32);
        badge.VerticalAlignment = VerticalAlignment.Center;
        badge.Margin = new Thickness(0, 0, 7, 0);
        Grid.SetColumn(badge, 0);
        _horizontal.Children.Add(badge);

        var rows = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        for (int i = 0; i < 3; i++)
        {
            var line = new Grid { Height = i == 0 ? 13.5 : 11.5 };
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46) });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var label = Ui.Text("", 7.2, Theme.Brush("Eb.Text"), FontWeights.SemiBold);
            label.FontFamily = Ui.TxtFont;
            Grid.SetColumn(label, 0);
            line.Children.Add(label);
            var value = Ui.Num("", i == 0 ? 9.4 : 8.0, Theme.Brush("Eb.Text"));
            value.FontFamily = Ui.NumFont;
            value.TextAlignment = TextAlignment.Right;
            value.HorizontalAlignment = HorizontalAlignment.Right;
            Grid.SetColumn(value, 1);
            line.Children.Add(value);
            _labels.Add(label);
            _values.Add(value);
            rows.Children.Add(line);
        }
        Grid.SetColumn(rows, 1);
        _horizontal.Children.Add(rows);

        _vertical = AiPortrait.Shell("deepseek", 21, out var body);
        var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        for (int i = 0; i < 3; i++)
        {
            var line = new AiStatLine(i == 0 ? 8.6 : 7.2);
            _portraitLines.Add(line);
            stack.Children.Add(line);
        }
        body.Children.Add(stack);

        OnDockOrientationChanged(SettingsStore.Current.IsVertical);
    }

    public override void OnDockOrientationChanged(bool vertical) => Content = vertical ? _vertical : _horizontal;

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var plan = AiUsageStore.I.DeepSeek;
            for (int i = 0; i < plan.Rows.Count && i < _values.Count; i++)
            {
                _labels[i].Text = plan.Rows[i].Label;
                _values[i].Text = plan.Rows[i].Value;
                _portraitLines[i].Set(plan.Rows[i].Value, plan.Rows[i].Label);
            }
        }
        catch { }
    }
}

// =============================================================================================
//  One-window tiles: badge, the window's percent and its bar
// =============================================================================================

/// <summary>Shared shape of Claude Usage / OpenCode Usage: one window, big percent, one bar.</summary>
public abstract class AiSessionTile : WidgetBase
{
    private readonly AiMeter _meter;
    private readonly TextBlock _label;
    private readonly TextBlock _reset;
    private readonly TextBlock _value;
    private readonly AiMeter _vMeter;
    private readonly TextBlock _vValue;
    private readonly TextBlock _vReset;
    private readonly Grid _horizontal;
    private readonly Grid _vertical;

    public override double Radius => 8.5;
    public override string Category => "ai";
    public override double CardWidth => AiCards.Width;
    public override bool HasVerticalLayout => true;
    public override double VerticalAspect => 0.68;

    /// <summary>Window label, reset hint and percent from the live account snapshot.</summary>
    protected abstract (string Label, string Reset, double Percent) Read();

    protected AiSessionTile(string brand, Func<Border> badgeFactory, Thickness margin, double badgeGap)
    {
        _horizontal = new Grid { Margin = margin };
        _horizontal.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _horizontal.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var badge = badgeFactory();
        badge.VerticalAlignment = VerticalAlignment.Center;
        badge.Margin = new Thickness(0, 0, badgeGap, 0);
        Grid.SetColumn(badge, 0);
        _horizontal.Children.Add(badge);

        var col = new Grid { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 4) };
        col.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        col.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        col.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var top = new Grid();
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _label = Ui.Text("Session", 8.0, Theme.Brush("Eb.Text"), FontWeights.SemiBold);
        _label.FontFamily = Ui.TxtFont;
        Grid.SetColumn(_label, 0);
        top.Children.Add(_label);
        _reset = Ui.Text("", 6.6, Theme.Brush("Eb.Text2"), FontWeights.Medium);
        _reset.FontFamily = Ui.TxtFont;
        _reset.HorizontalAlignment = HorizontalAlignment.Right;
        Grid.SetColumn(_reset, 1);
        top.Children.Add(_reset);
        Grid.SetRow(top, 0);
        col.Children.Add(top);

        _value = Ui.Num("", 9.6, Theme.Brush("Eb.Text"));
        _value.FontFamily = Ui.NumFont;
        _value.Margin = new Thickness(0, 0.5, 0, 0);
        Grid.SetRow(_value, 1);
        col.Children.Add(_value);

        _meter = new AiMeter(2.6);
        Grid.SetRow(_meter, 2);
        col.Children.Add(_meter);

        Grid.SetColumn(col, 1);
        _horizontal.Children.Add(col);

        // portrait: badge, percent, bar, reset countdown
        _vertical = AiPortrait.Shell(brand, 21, out var body);
        var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        _vValue = Ui.Num("", 10.4, Theme.Brush("Eb.Text"));
        _vValue.FontFamily = Ui.NumFont;
        _vValue.HorizontalAlignment = HorizontalAlignment.Center;
        stack.Children.Add(_vValue);
        _vMeter = new AiMeter(2.6) { Margin = new Thickness(2, 2.5, 2, 0) };
        stack.Children.Add(_vMeter);
        _vReset = Ui.Text("", 5.6, Theme.Brush("Eb.Text2"), FontWeights.Medium);
        _vReset.FontFamily = Ui.TxtFont;
        _vReset.HorizontalAlignment = HorizontalAlignment.Center;
        _vReset.Margin = new Thickness(0, 2.5, 0, 0);
        stack.Children.Add(_vReset);
        body.Children.Add(stack);

        OnDockOrientationChanged(SettingsStore.Current.IsVertical);
    }

    public override void OnDockOrientationChanged(bool vertical) => Content = vertical ? _vertical : _horizontal;

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var (label, reset, percent) = Read();
            var text = percent < 0 ? "-" : AiLive.Percent(percent);
            _label.Text = label;
            _reset.Text = reset;
            _value.Text = text;
            _meter.Visibility = percent < 0 ? Visibility.Hidden : Visibility.Visible;
            if (percent >= 0) _meter.Value = percent;
            _vValue.Text = text;
            _vMeter.Visibility = percent < 0 ? Visibility.Hidden : Visibility.Visible;
            if (percent >= 0) _vMeter.Value = percent;
            _vReset.Text = reset;
        }
        catch { }
    }
}

/// <summary>Claude session usage: big orange badge, session percent and bar.</summary>
public sealed class ClaudeUsageTile : AiSessionTile
{
    public override string Id => "claude-usage";
    public override string DisplayName => "Claude Usage";
    public override double Aspect => 2.74;
    public override FrameworkElement? CreateCard() => AiCards.ClaudeUsage();

    public ClaudeUsageTile() : base("claude", () => AiBrands.Badge("claude", 32), new Thickness(6, 0, 6, 0), 7) { }

    protected override (string, string, double) Read() =>
        ("Session", AiLive.ClaudeSessionReset, AiLive.ClaudeSessionPercent);
}

/// <summary>OpenCode Go rolling window: percent and its bar.</summary>
public sealed class OpenCodeUsageTile : AiSessionTile
{
    public override string Id => "opencode-usage";
    public override string DisplayName => "OpenCode Usage";
    public override double Aspect => 2.83;
    public override FrameworkElement? CreateCard() => AiCards.OpenCode();

    public OpenCodeUsageTile() : base("opencode", OpenCodeBadge, new Thickness(8, 0, 7, 0), 8) { }

    private static Border OpenCodeBadge()
    {
        var badge = AiBrands.Badge("opencode", 32, 5);
        badge.Width = 25;
        badge.Height = 32;
        return badge;
    }

    protected override (string, string, double) Read() =>
        ("Rolling", AiLive.OpenCodeRollingReset, AiLive.OpenCodeRollingPercent);
}

// =============================================================================================
//  AI Limits: Claude and OpenCode side by side
// =============================================================================================

/// <summary>AI Limits: Claude and OpenCode, one compact line each (columns in a vertical dock).</summary>
public sealed class AiLimitsTile : WidgetBase
{
    private readonly AiLimitLine _claude;
    private readonly AiLimitLine _openCode;
    private readonly StackPanel _horizontal;
    private readonly Grid _vertical;
    private readonly AiColumns _columns = new();

    public override double Radius => 8.5;
    public override string Id => "ai-limits";
    public override string Category => "ai";
    public override string DisplayName => "AI Limits";
    public override double Aspect => 4.67;
    public override double CardWidth => AiCards.Width;
    public override FrameworkElement? CreateCard() => AiCards.Limits();
    public override bool HasVerticalLayout => true;
    public override double VerticalAspect => 0.6;

    public AiLimitsTile()
    {
        _horizontal = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6.5, 0, 6.5, 4.5) };
        _claude = new AiLimitLine("Claude", AiBrands.Badge("claude", 11.5, 3.2));
        _openCode = new AiLimitLine("OpenCode", AiBrands.Badge("opencode", 11.5, 3.2), 9.2);
        _horizontal.Children.Add(_claude);
        _horizontal.Children.Add(_openCode);

        _vertical = new Grid { Margin = new Thickness(4, 6, 4, 5) };
        _vertical.Children.Add(_columns);

        OnDockOrientationChanged(SettingsStore.Current.IsVertical);
    }

    public override void OnDockOrientationChanged(bool vertical) => Content = vertical ? _vertical : _horizontal;

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            // live: Claude Code session window + OpenCode Go rolling window
            double claude = AiLive.ClaudeSessionPercent;
            double openCode = AiLive.OpenCodeRollingPercent;
            _claude.Set(claude, AiLive.ClaudeSessionReset, AiLive.Percent(claude));
            _openCode.Set(openCode, AiLive.OpenCodeRollingReset, AiLive.Percent(openCode));
            _columns.Set(new[]
            {
                new AiColumnData("Session", claude, AiLive.Percent(claude), "claude"),
                new AiColumnData("Rolling", openCode, AiLive.Percent(openCode), "opencode")
            });
        }
        catch { }
    }

    private sealed class AiLimitLine : Grid
    {
        private readonly AiMeter _meter;
        private readonly TextBlock _reset;
        private readonly TextBlock _value;

        public AiLimitLine(string name, FrameworkElement badge, double labelSize = 10.2)
        {
            Height = 20.5;
            ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(50) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            badge.VerticalAlignment = VerticalAlignment.Center;
            badge.Margin = new Thickness(0, 0, 5.5, 0);
            Grid.SetColumn(badge, 0);
            Children.Add(badge);

            var label = Ui.Text(name, labelSize, Theme.Brush("Eb.Text"), FontWeights.SemiBold);
            label.FontFamily = Ui.TxtFont;
            label.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(label, 1);
            Children.Add(label);

            _meter = new AiMeter(2.4) { Margin = new Thickness(0, 0, 6, 0) };
            Grid.SetColumn(_meter, 2);
            Children.Add(_meter);

            _reset = Ui.Text("", 8.6, Theme.Brush("Eb.Text2"), FontWeights.Medium);
            _reset.FontFamily = Ui.TxtFont;
            _reset.VerticalAlignment = VerticalAlignment.Center;
            _reset.TextAlignment = TextAlignment.Right;
            _reset.HorizontalAlignment = HorizontalAlignment.Right;
            _reset.MinWidth = 30;
            _reset.Margin = new Thickness(0, 0, 6, 0);
            Grid.SetColumn(_reset, 3);
            Children.Add(_reset);

            _value = Ui.Num("", 10.8, Theme.Brush("Eb.Text"));
            _value.FontFamily = Ui.NumFont;
            _value.VerticalAlignment = VerticalAlignment.Center;
            _value.TextAlignment = TextAlignment.Right;
            _value.HorizontalAlignment = HorizontalAlignment.Right;
            _value.MinWidth = 21;
            Grid.SetColumn(_value, 4);
            Children.Add(_value);
        }

        public void Set(double percent, string reset, string value)
        {
            _meter.Value = percent;
            _reset.Text = reset;
            _value.Text = value;
        }
    }
}

public static partial class WidgetCatalog
{
    static partial void RegisterAi(WidgetRegistry r)
    {
        r.Register(() => new AiLimitsTile());
        r.Register(() => new ClaudeUsageTile());
        r.Register(() => new ClaudePlanUsageTile());
        r.Register(() => new ChatGptUsageTile());
        r.Register(() => new GeminiUsageTile());
        r.Register(() => new GrokUsageTile());
        r.Register(() => new DeepseekBalanceTile());
        r.Register(() => new GlmUsageTile());
        r.Register(() => new OpenCodeUsageTile());
        r.Register(() => new OpenCodePlanUsageTile());
        r.Register(() => new CursorUsageTile());
    }
}
