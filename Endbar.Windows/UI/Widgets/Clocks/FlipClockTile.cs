using System.Windows.Controls;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using Endbar.Core;

namespace Endbar.UI.Widgets;

/// <summary>Flip Clock: split-flap digits that turn over every minute.</summary>
public sealed class FlipClockTile : WidgetBase
{
    private readonly FlipFace _face;

    public override string Id => "flip-clock";
    public override string Category => "clocks";
    public override string DisplayName => "Flip Clock";
    public override double Aspect => 2.51;

    public FlipClockTile()
    {
        _face = new FlipFace();
        Content = _face;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            _face.Set(rt.Now, rt.Settings.Hour12);
            _face.InvalidateVisual();
        }
        catch { }
    }
}

/// <summary>Paints four split-flap cards plus the AM/PM label.</summary>
public sealed class FlipFace : FrameworkElement
{
    private const double DesignWidth = 110.3;
    private static readonly double[] CardX = { 7.7, 27.1, 52.0, 71.4 };
    private const double CardW = 17.4;
    private const double CardY = 8.0;
    private const double CardH = 28.0;

    private string _text = "05:04";
    private string _ampm = "PM";
    private bool _hour12 = true;
    private DateTime _shown;
    private int _lastMinute = -1;

    public void Set(DateTime now, bool hour12)
    {
        if (now.Minute == _lastMinute && now.Hour == _shown.Hour && hour12 == _hour12) return;
        _lastMinute = now.Minute;
        _shown = now;
        _hour12 = hour12;
        int hour = hour12 ? (now.Hour % 12 == 0 ? 12 : now.Hour % 12) : now.Hour;
        _text = hour.ToString("00", CultureInfo.InvariantCulture) + ":" + now.Minute.ToString("00", CultureInfo.InvariantCulture);
        _ampm = hour12 ? (now.Hour < 12 ? "AM" : "PM") : "";
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth < 8 || ActualHeight < 8) return;
        double s = ActualWidth / DesignWidth;
        bool light = Theme.IsLight(SettingsStore.Current.Style);

        var top = light ? Color.FromRgb(0xF9, 0xF9, 0xF9) : Color.FromRgb(0x38, 0x37, 0x3C);
        var bottom = light ? Color.FromRgb(0xE7, 0xE6, 0xE9) : Color.FromRgb(0x28, 0x27, 0x2A);
        var digit = light ? Brushes.Black : Brushes.White;
        var split = light ? Color.FromArgb(0x30, 0, 0, 0) : Color.FromArgb(0x70, 0, 0, 0);
        var typeface = new Typeface(Ui.NumFont, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
        var pmBrush = light ? new SolidColorBrush(Color.FromRgb(0x6E, 0x6E, 0x76)) : new SolidColorBrush(Color.FromRgb(0x9A, 0x9A, 0xA2));

        int idx = 0;
        foreach (var ch in _text)
        {
            if (ch == ':') continue;
            if (idx >= CardX.Length) break;
            double x = CardX[idx] * s, w = CardW * s, y = CardY * s, h = CardH * s;

            var grad = new LinearGradientBrush(top, bottom, 90);
            var geo = new RectangleGeometry(new Rect(x, y, w, h), 3.6 * s, 3.6 * s);
            dc.DrawGeometry(grad, null, geo);
            // thin top highlight
            dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(light ? (byte)0x50 : (byte)0x22, 255, 255, 255)),
                null, new Rect(x + 1 * s, y + 0.6 * s, w - 2 * s, 1.2 * s), 0.6 * s, 0.6 * s);

            double mid = y + h * 0.52;
            dc.DrawRectangle(new SolidColorBrush(split), null, new Rect(x + 0.8 * s, mid - 0.55 * s, w - 1.6 * s, 1.1 * s));

            var ft = new FormattedText(ch.ToString(), CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                typeface, 21.5 * s, digit, 1.0);
            dc.DrawText(ft, new Point(x + (w - ft.Width) / 2, y + (h - ft.Height) / 2 - 1.2 * s));
            idx++;
        }

        if (_ampm.Length > 0)
        {
            var pf = new FormattedText(_ampm, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface(Ui.TxtFont, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal), 6.2 * s, pmBrush, 1.0);
            dc.DrawText(pf, new Point(93.2 * s, 29.2 * s - pf.Height / 2));
        }
    }
}

/// <summary>World Clocks: three small analog faces for the cities you work with.</summary>
public sealed class WorldClocksTile : WidgetBase
{
    private readonly AnalogFace[] _faces = new AnalogFace[3];
    private readonly TextBlock[] _labels = new TextBlock[3];
    private readonly TextBlock _ampm;

    public override string Id => "world-clocks";
    public override string Category => "clocks";
    public override string DisplayName => "World Clocks";
    public override double Aspect => 2.56;

    private static readonly (string Label, string Zone)[] Cities =
    {
        ("NYC", "Eastern Standard Time"),
        ("LON", "GMT Standard Time"),
        ("TYO", "Tokyo Standard Time")
    };

    public WorldClocksTile()
    {
        var root = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(9.5, 0, 0, 0) };
        for (int i = 0; i < 3; i++)
        {
            var col = new StackPanel { Width = 21, Margin = new Thickness(0, 0, i == 2 ? 0 : 8.5, 0) };
            var face = new AnalogFace { Style = AnalogStyle.WorldLight, Width = 21.5, Height = 21.5, HorizontalAlignment = HorizontalAlignment.Center };
            _faces[i] = face;
            var label = ProdKit.T(Cities[i].Label, 6.4, Theme.Brush("Eb.Text2"), FontWeights.Bold, TextAlignment.Center);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.Margin = new Thickness(0, 2.6, 0, 0);
            _labels[i] = label;
            col.Children.Add(face);
            col.Children.Add(label);
            root.Children.Add(col);
        }
        _ampm = ProdKit.T("", 6, Theme.Brush("Eb.Text3"), FontWeights.Medium);
        _ampm.Margin = new Thickness(6, 0, 0, 18);
        _ampm.VerticalAlignment = VerticalAlignment.Center;
        root.Children.Add(_ampm);
        Content = root;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var now = rt.Now;
            for (int i = 0; i < 3; i++)
            {
                DateTime city = now;
                try
                {
                    var zone = TimeZoneInfo.FindSystemTimeZoneById(Cities[i].Zone);
                    city = TimeZoneInfo.ConvertTime(now, zone);
                }
                catch { }
                _faces[i].Time = city;
                _faces[i].ShowSeconds = rt.Settings.ShowSeconds;
                bool night = city.Hour is < 7 or >= 20;
                var style = night ? AnalogStyle.WorldDark : AnalogStyle.WorldLight;
                if (_faces[i].Style != style)
                {
                    _faces[i].Style = style;
                }
                _faces[i].InvalidateVisual();
            }
            _labels[0].Text = Cities[0].Label;
        }
        catch { }
    }
}

