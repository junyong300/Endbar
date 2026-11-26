using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Endbar.Core;
using Endbar.UI.Controls;

namespace Endbar.UI.Widgets;

/// <summary>Shared month / day / year progress tile: a dot matrix plus a percentage label.</summary>
public abstract class SysProgressWidget : WidgetBase
{
    private readonly DotMatrix _dots;
    private readonly TextBlock _label;
    private readonly TextBlock _pct;

    protected abstract int DotCount { get; }
    protected abstract double DotSize { get; }
    protected abstract double DotGap { get; }
    protected abstract int Columns { get; }

    public override string Category => "system";

    protected SysProgressWidget()
    {
        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(32) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(8) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(4) });

        int rows = (DotCount + Columns - 1) / Columns;
        _dots = new DotMatrix
        {
            Count = DotCount,
            Filled = 0,
            Columns = Columns,
            DotSize = DotSize,
            Gap = DotGap,
            Flow = Orientation.Horizontal,
            FilledBrush = Sys.Br("Lb.Text"),
            EmptyBrush = Sys.AT("Lb.Text", 0.17),
            Width = Columns * DotSize + (Columns - 1) * DotGap,
            Height = rows * DotSize + (rows - 1) * DotGap,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetRow(_dots, 0);
        root.Children.Add(_dots);

        var labels = new Grid { Margin = new Thickness(10, 0, 10, 0) };
        labels.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        labels.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _label = Sys.Txt("", 6.1, Sys.Br("Lb.Text2"), FontWeights.Medium, 8);
        _label.VerticalAlignment = VerticalAlignment.Bottom;
        labels.Children.Add(_label);
        _pct = Sys.Num("0%", 6.8, Sys.Br("Lb.Text"), 8);
        _pct.TextAlignment = TextAlignment.Right;
        _pct.VerticalAlignment = VerticalAlignment.Bottom;
        Grid.SetColumn(_pct, 1);
        labels.Children.Add(_pct);
        Grid.SetRow(labels, 1);
        root.Children.Add(labels);

        Content = root;
    }

    protected abstract (string Label, double Percent) Measure(DateTime now);

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var (label, pct) = Measure(rt.Now);
            pct = Sys.Clamp(pct, 0, 100);
            _label.Text = label;
            _pct.Text = pct.ToString("0") + "%";
            _dots.Filled = (int)Math.Round(pct / 100.0 * DotCount);
        }
        catch { }
    }
}

public sealed class SysMonthProgressWidget : SysProgressWidget
{
    public override string Id => "month-progress";
    public override string DisplayName => "Month Progress";
    public override double Aspect => 2.06;
    public override Color? Tint => Color.FromRgb(0x0A, 0x84, 0xFF);

    protected override int DotCount => 30;
    protected override double DotSize => 4.5;
    protected override double DotGap => 2.7;
    protected override int Columns => 10;

    protected override (string, double) Measure(DateTime now)
    {
        int days = DateTime.DaysInMonth(now.Year, now.Month);
        double pct = now.Day / (double)days * 100;
        return (now.ToString("MMM yyyy", CultureInfo.InvariantCulture), pct);
    }
}

public sealed class SysDayProgressWidget : SysProgressWidget
{
    public override string Id => "day-progress";
    public override string DisplayName => "Day Progress";
    public override double Aspect => 2.39;
    public override Color? Tint => Color.FromRgb(0xFF, 0xD6, 0x0A);

    protected override int DotCount => 30;
    protected override double DotSize => 6.2;
    protected override double DotGap => 2.6;
    protected override int Columns => 10;

    protected override (string, double) Measure(DateTime now)
    {
        double pct = (now.Hour * 3600 + now.Minute * 60 + now.Second) / 86400.0 * 100;
        return (now.ToString("MMM d", CultureInfo.InvariantCulture), pct);
    }
}

public sealed class SysYearProgressWidget : SysProgressWidget
{
    public override string Id => "year-progress";
    public override string DisplayName => "Year Progress";
    public override double Aspect => 2.36;
    public override Color? Tint => Color.FromRgb(0x30, 0xD1, 0x58);

    protected override int DotCount => 36;
    protected override double DotSize => 4.1;
    protected override double DotGap => 2.8;
    protected override int Columns => 12;

    protected override (string, double) Measure(DateTime now)
    {
        double pct = now.DayOfYear / (double)(DateTime.IsLeapYear(now.Year) ? 366 : 365) * 100;
        return (now.Year.ToString(CultureInfo.InvariantCulture), pct);
    }
}

/// <summary>Storage tile: free space plus a used-space bar.</summary>
public sealed class SysStorageWidget : WidgetBase
{
    private readonly Run _big;
    private readonly MiniBar _bar;

    public override string Id => "storage";
    public override string Category => "system";
    public override string DisplayName => "Storage";
    public override double Aspect => 2.34;
    public override Color? Tint => Color.FromRgb(0xFF, 0x45, 0x3A);

    public SysStorageWidget()
    {
        var canvas = new Canvas { Width = 103, Height = 44 };
        var text = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        _big = new Run("24 GB")
        {
            FontSize = 14.6,
            FontWeight = FontWeights.Bold,
            Foreground = Sys.Br("Lb.Text"),
            FontFamily = Ui.NumFont
        };
        var free = new Run(" free")
        {
            FontSize = 9.4,
            FontWeight = FontWeights.Medium,
            Foreground = Sys.Br("Lb.Text2")
        };
        text.Inlines.Add(_big);
        text.Inlines.Add(free);
        text.LineHeight = 17;
        text.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        Canvas.SetLeft(text, 9.7);
        Canvas.SetTop(text, 7.2);
        canvas.Children.Add(text);

        _bar = new MiniBar
        {
            Width = 82.6,
            Height = 4.3,
            Radius = 2.15,
            Value = 92,
            FillBrush = Sys.Br("Lb.Red")
        };
        Canvas.SetLeft(_bar, 9.7);
        Canvas.SetTop(_bar, 29.1);
        canvas.Children.Add(_bar);

        var host = new Grid();
        host.Children.Add(canvas);
        Content = host;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var drives = rt.System.Drives;
            if (drives.Count == 0) return;
            var d = drives[0];
            if (d.Total <= 0) return;
            double usedPct = Sys.Clamp(d.Percent, 0, 100);
            _big.Text = Fmt.Bytes(d.Free);
            _bar.Value = usedPct;
            _bar.FillBrush = usedPct >= 90 ? Sys.Br("Lb.Red") : usedPct >= 75 ? Sys.Br("Lb.Orange") : Sys.Br("Lb.Blue");
        }
        catch { }
    }
}
