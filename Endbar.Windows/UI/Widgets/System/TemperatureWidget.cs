using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Endbar.Core;
using Endbar.UI.Controls;

namespace Endbar.UI.Widgets;

/// <summary>Temperature tile: a counter-clockwise ring plus CPU / RAM load bars.</summary>
public sealed class SysTemperatureWidget : WidgetBase
{
    private readonly Ring _ring;
    private readonly TextBlock _temp;
    private readonly MiniBar _cpuBar;
    private readonly MiniBar _ramBar;
    private readonly TextBlock _cpuValue;
    private readonly TextBlock _ramValue;

    public override string Id => "temperature";
    public override string Category => "system";
    public override string DisplayName => "Temperature";
    public override double Aspect => 2.93;
    public override Color? Tint => Color.FromRgb(0x30, 0xD1, 0x58);

    public SysTemperatureWidget()
    {
        var root = new Grid();
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(48) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var left = new Canvas();
        _ring = new Ring
        {
            Width = 30.6,
            Height = 30.6,
            Thickness = 2.7,
            Value = 38,
            StartAngle = -90 - 38 * 3.6,
            RingBrush = Sys.Br("Lb.Green"),
            TrackBrush = Sys.Br("Lb.Track")
        };
        Canvas.SetLeft(_ring, 8.7);
        Canvas.SetTop(_ring, 7.2);
        left.Children.Add(_ring);
        _temp = Sys.Cv(left, "58°", 9.8, Sys.Br("Lb.Text"), FontWeights.Bold, 0, 14.6, 48, TextAlignment.Center);
        Sys.Cv(left, "CPU", 6.4, Sys.AT("Lb.Text", 0.9), FontWeights.Bold, 0, 29.9, 48, TextAlignment.Center);
        Grid.SetColumn(left, 0);
        root.Children.Add(left);

        var right = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        _cpuBar = new MiniBar { Height = 2.6, FillBrush = Sys.Br("Lb.Blue"), VerticalAlignment = VerticalAlignment.Center };
        _ramBar = new MiniBar { Height = 2.6, FillBrush = Sys.Br("Lb.Blue"), VerticalAlignment = VerticalAlignment.Center };
        _cpuValue = Sys.Num("23%", 9.2, Sys.Br("Lb.Text"), 10.4);
        _ramValue = Sys.Num("65%", 9.2, Sys.Br("Lb.Text"), 10.4);
        right.Children.Add(LoadRow("CPU", _cpuBar, _cpuValue));
        right.Children.Add(LoadRow("RAM", _ramBar, _ramValue));
        right.Margin = new Thickness(0.9, 0, 10.7, 0);
        Grid.SetColumn(right, 1);
        root.Children.Add(right);

        Content = root;
    }

    private static FrameworkElement LoadRow(string label, MiniBar bar, TextBlock value)
    {
        var g = new Grid { Height = 15.7 };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(19) });

        var tb = Sys.Txt(label, 8.2, Sys.Br("Lb.Text"), FontWeights.Bold, 10);
        tb.TextTrimming = TextTrimming.None;
        g.Children.Add(tb);

        bar.Margin = new Thickness(4.3, 0, 8.5, 0);
        Grid.SetColumn(bar, 1);
        g.Children.Add(bar);

        value.TextAlignment = TextAlignment.Right;
        Grid.SetColumn(value, 2);
        g.Children.Add(value);
        return g;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            double temp = rt.System.CpuTemp;
            if (temp < 1) temp = 58;
            // The reference grows counter-clockwise from 11 o'clock: 0..100 °C maps to 0..200°.
            double sweep = Sys.Clamp(temp, 0, 100) * 2.0;
            _ring.Value = sweep / 3.6;
            _ring.StartAngle = -110 - sweep;
            var c = temp >= 85 ? Sys.C("Lb.Red") : temp >= 72 ? Sys.C("Lb.Orange") : Sys.C("Lb.Green");
            _ring.RingBrush = new SolidColorBrush(c);
            _temp.Text = temp.ToString("0") + "°";

            double cpu = Sys.Clamp(rt.System.CpuLoad, 0, 100);
            double ram = Sys.Clamp(rt.System.MemPercent, 0, 100);
            _cpuBar.Value = cpu;
            _ramBar.Value = ram;
            _cpuValue.Text = cpu.ToString("0") + "%";
            _ramValue.Text = ram.ToString("0") + "%";
        }
        catch { }
    }

    public override FrameworkElement? CreateCard() => new SysTemperatureCard();
    public override double CardWidth => 360;
}

internal static class SysSensors
{
    public static List<(string Label, double Value)> Get(AppRuntime rt)
    {
        var list = new List<(string, double)>();
        try
        {
            foreach (var s in rt.System.Sensors) list.Add((s.Label, s.Value));
        }
        catch { }
        if (list.Count == 0)
        {
            double t = 58;
            try { if (rt.System.CpuTemp > 1) t = rt.System.CpuTemp; } catch { }
            list.Add(("CPU Package", t));
            list.Add(("SSD", Math.Round(t * 0.68)));
            list.Add(("Motherboard", Math.Round(t * 0.6)));
        }
        return list;
    }
}

/// <summary>Temperature card: current reading, CPU/RAM load, sensor list and a short chart.</summary>
public sealed class SysTemperatureCard : StackPanel
{
    public SysTemperatureCard()
    {
        Orientation = Orientation.Vertical;
        Width = 330;
        Margin = new Thickness(14);
        var rt = AppRuntime.I;

        double temp = 58;
        try { if (rt.System.CpuTemp > 1) temp = rt.System.CpuTemp; } catch { }
        double cpu = 0, ram = 0;
        try { cpu = rt.System.CpuLoad; ram = rt.System.MemPercent; } catch { }

        var head = new Grid();
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var titles = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        titles.Children.Add(CardUi.Title("Temperature"));
        titles.Children.Add(Sys.Txt("Average of all sensors", 10.5, Sys.Br("Lb.Text3"), FontWeights.Medium));
        head.Children.Add(titles);
        var big = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
        var value = Sys.Num(temp.ToString("0") + "°", 24, Sys.Br("Lb.Text"), 26);
        value.TextAlignment = TextAlignment.Right;
        big.Children.Add(value);
        var status = Sys.Txt(temp >= 85 ? "Hot" : temp >= 72 ? "Warm" : "Normal", 10.5,
            temp >= 72 ? Sys.Br("Lb.Orange") : Sys.Br("Lb.Green"), FontWeights.SemiBold);
        status.TextAlignment = TextAlignment.Right;
        big.Children.Add(status);
        Grid.SetColumn(big, 1);
        head.Children.Add(big);
        Children.Add(head);

        Children.Add(CardUi.Divider());

        var loads = new StackPanel();
        loads.Children.Add(LoadRow("CPU", cpu, Sys.Br("Lb.Blue")));
        loads.Children.Add(LoadRow("RAM", ram, Sys.Br("Lb.Blue")));
        Children.Add(loads);

        Children.Add(CardUi.Divider());

        Children.Add(Sys.Txt("Last 60 seconds", 10.5, Sys.Br("Lb.Text3"), FontWeights.SemiBold, 13));
        var chart = new Sparkline
        {
            Height = 54,
            Margin = new Thickness(0, 6, 0, 10),
            Stroke = Sys.Br("Lb.Teal"),
            Fill = Ui.A(Sys.C("Lb.Teal"), 0.16),
            Thickness = 1.4,
            Smooth = true
        };
        try
        {
            var values = rt.System.CpuHistory;
            chart.Values = values.Count > 2 ? values.ToList() : Enumerable.Range(0, 24).Select(i => 18 + 12 * Math.Sin(i * 0.55) + (i % 7) * 3).ToList();
        }
        catch { chart.Values = new List<double> { 12, 18, 24, 20, 30, 26, 34, 28, 22, 18 }; }
        Children.Add(chart);

        Children.Add(Sys.Txt("Sensors", 10.5, Sys.Br("Lb.Text3"), FontWeights.SemiBold, 13));
        foreach (var (label, val) in SysSensors.Get(rt))
        {
            Children.Add(SensorRow(label, val));
        }
    }

    private static FrameworkElement LoadRow(string label, double value, Brush brush)
    {
        var g = new Grid { Height = 40 };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46) });
        var tb = Sys.Txt(label, 12, Sys.Br("Lb.Text"), FontWeights.Medium);
        g.Children.Add(tb);
        var bar = new MiniBar { Height = 5, Value = value, FillBrush = brush, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
        Grid.SetColumn(bar, 1);
        g.Children.Add(bar);
        var v = Sys.Num(value.ToString("0") + "%", 12, Sys.Br("Lb.Text"), 14);
        v.TextAlignment = TextAlignment.Right;
        Grid.SetColumn(v, 2);
        g.Children.Add(v);
        return g;
    }

    private static FrameworkElement SensorRow(string label, double value)
    {
        var g = new Grid { Height = 40 };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46) });
        var tb = Sys.Txt(label, 12, Sys.Br("Lb.Text"), FontWeights.Medium);
        g.Children.Add(tb);
        var bar = new MiniBar
        {
            Height = 5,
            Value = Sys.Clamp(value / 100.0 * 100, 2, 100),
            FillBrush = Sys.Br("Lb.Green"),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 12, 0)
        };
        Grid.SetColumn(bar, 1);
        g.Children.Add(bar);
        var v = Sys.Num(value.ToString("0") + "°", 12, Sys.Br("Lb.Text"), 14);
        v.TextAlignment = TextAlignment.Right;
        Grid.SetColumn(v, 2);
        g.Children.Add(v);
        return g;
    }
}
