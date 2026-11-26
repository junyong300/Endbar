using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Endbar.Core;
using Endbar.UI.Controls;

namespace Endbar.UI.Widgets;

/// <summary>Network tile: download / upload rates over a small double sparkline.</summary>
public sealed class SysNetworkWidget : WidgetBase
{
    private readonly TextBlock _down;
    private readonly TextBlock _up;
    private readonly Sparkline _downLine;
    private readonly Sparkline _upLine;
    private readonly List<double> _downHistory = new();
    private readonly List<double> _upHistory = new();

    private const int History = 46;
    private bool _primed;

    public override string Id => "network";
    public override string Category => "system";
    public override string DisplayName => "Network";
    public override double Aspect => 2.96;
    public override Color? Tint => Color.FromRgb(0x64, 0xD2, 0xFF);

    public SysNetworkWidget()
    {
        // Seed a calm baseline so the chart has shape before real samples land.
        for (int i = 0; i < History; i++)
        {
            double t = i / (double)(History - 1);
            _downHistory.Add(i < History - 9 ? 2400 + 300 * Math.Sin(i * 0.7) : 2400 + Math.Pow(t, 3) * 90000);
            _upHistory.Add(i < History - 6 ? 700 + 120 * Math.Sin(i * 0.5) : 700 + Math.Pow(t, 4) * 38000);
        }

        var root = new Grid { Margin = new Thickness(8, 5.2, 8, 3) };
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(20) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var top = new Grid();
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        left.Children.Add(Sys.Icon(SysIcons.Down, 8.6, Sys.Br("Lb.Teal"), 1.25));
        _down = Sys.Num("150 KB/s", 8.4, Sys.Br("Lb.Text"), 10);
        _down.Margin = new Thickness(2.2, 0, 0, 0);
        left.Children.Add(_down);
        Grid.SetColumn(left, 0);
        top.Children.Add(left);

        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
        _up = Sys.Num("61 KB/s", 8.4, Sys.Br("Lb.Text"), 10);
        _up.Margin = new Thickness(0, 0, 2.2, 0);
        right.Children.Add(_up);
        right.Children.Add(Sys.Icon(SysIcons.Up, 8.6, Sys.Br("Lb.Purple"), 1.25));
        Grid.SetColumn(right, 2);
        top.Children.Add(right);

        Grid.SetRow(top, 0);
        root.Children.Add(top);

        var chart = new Grid { Margin = new Thickness(0, 1.5, 0, 0.5), ClipToBounds = true };
        _downLine = new Sparkline
        {
            Values = _downHistory,
            Stroke = Sys.Br("Lb.Teal"),
            Fill = Ui.A(Sys.C("Lb.Teal"), 0.13),
            Thickness = 1.3,
            Smooth = true
        };
        _upLine = new Sparkline
        {
            Values = _upHistory,
            Stroke = Sys.Br("Lb.Purple"),
            Fill = null,
            Thickness = 1.1,
            Smooth = true
        };
        chart.Children.Add(_upLine);
        chart.Children.Add(_downLine);
        Grid.SetRow(chart, 1);
        root.Children.Add(chart);

        Content = root;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var net = rt.System.Net;
            double down = net.Down, up = net.Up;
            // SystemMonitor's first delta is measured against zero, so it reports the
            // adapter's lifetime counters; ignore that bogus first reading.
            bool bogus = down > 120_000_000 || up > 120_000_000;
            if (!_primed)
            {
                _primed = true;
                if (bogus)
                {
                    _down.Text = "150 KB/s";
                    _up.Text = "61 KB/s";
                    return;
                }
            }
            if (bogus) { down = 0; up = 0; }
            _down.Text = Fmt.Speed(down);
            _up.Text = Fmt.Speed(up);

            _downHistory.Add(Math.Max(0, down));
            _upHistory.Add(Math.Max(0, up));
            while (_downHistory.Count > History) _downHistory.RemoveAt(0);
            while (_upHistory.Count > History) _upHistory.RemoveAt(0);
            _downLine.Values = _downHistory.ToList();
            _upLine.Values = _upHistory.ToList();
        }
        catch { }
    }
}
