using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Endbar.Core;
using Path = System.Windows.Shapes.Path;

namespace Endbar.UI.Widgets;

/// <summary>Shared battery data with a sample fallback for machines without a battery.</summary>
internal static class SysBattery
{
    public static int Percent(AppRuntime rt)
    {
        try
        {
            var b = rt.System.Battery;
            if (b.HasBattery) return Math.Clamp(b.Percent, 0, 100);
        }
        catch { }
        return -1;
    }

    public static bool Charging(AppRuntime rt)
    {
        try
        {
            var b = rt.System.Battery;
            if (b.HasBattery) return b.Charging;
        }
        catch { }
        return false;
    }

    public static Color Accent(int pct) => pct <= 20 ? Sys.C("Lb.Red") : pct <= 40 ? Sys.C("Lb.Orange") : Sys.C("Lb.Green");
}

// ---------------------------------------------------------------- liquid tile

public sealed class SysBatteryWidget : WidgetBase
{
    private readonly LiquidWave _wave;
    private readonly TextBlock _value;

    public override string Id => "battery";
    public override string Category => "system";
    public override string DisplayName => "Battery";
    public override double Aspect => 1.0;
    public override Color? Tint => Color.FromRgb(0x0A, 0x84, 0xFF);

    public SysBatteryWidget()
    {
        var grid = new Grid();
        _wave = new LiquidWave { Value = 0, IsHitTestVisible = false };
        grid.Children.Add(_wave);

        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false
        };
        var bolt = Sys.Icon(SysIcons.Bolt, 11.6, null, 0, Brushes.White);
        bolt.Margin = new Thickness(0, 0, 1.6, 0);
        row.Children.Add(bolt);
        _value = Sys.Num("—", 15.2, Brushes.White, 12.6);
        row.Children.Add(_value);
        grid.Children.Add(row);
        Content = grid;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            int pct = SysBattery.Percent(rt);
            _wave.Value = Math.Max(0, pct);
            _value.Text = pct < 0 ? "—" : pct.ToString();
            _wave.Redraw();
        }
        catch { }
    }

    private sealed class LiquidWave : SysDraw
    {
        public double Value { get; set; } = 86;

        protected override void Paint(DrawingContext dc, Size size)
        {
            double w = size.Width, h = size.Height;
            if (w < 4 || h < 4) return;
            double inset = 0.9;
            var rect = new Rect(inset, inset, w - inset * 2, h - inset * 2);
            dc.PushClip(new RectangleGeometry(rect, 9.2, 9.2));

            double pct = Sys.Clamp(Value, 0, 100) / 100.0;
            double amp = 1.9;
            double water = rect.Top + rect.Height * (1 - pct) + amp;

            var geo = new StreamGeometry();
            using (var g = geo.Open())
            {
                g.BeginFigure(new Point(rect.Left, rect.Bottom), true, true);
                g.LineTo(new Point(rect.Left, WaveY(rect.Left)), false, false);
                double step = Math.Max(1.5, rect.Width / 26);
                for (double x = rect.Left + step; x < rect.Right; x += step)
                    g.LineTo(new Point(x, WaveY(x)), true, false);
                g.LineTo(new Point(rect.Right, WaveY(rect.Right)), true, false);
                g.LineTo(new Point(rect.Right, rect.Bottom), false, false);
            }
            geo.Freeze();

            double top = water - amp - 1, bottom = rect.Bottom;
            var fill = new LinearGradientBrush(
                Color.FromRgb(0x74, 0xD3, 0xFF),
                Color.FromRgb(0x10, 0x88, 0xFD),
                new Point(0, top / h), new Point(0, 1));
            fill.Freeze();
            dc.DrawGeometry(fill, null, geo);

            // crest highlight
            var crest = new StreamGeometry();
            using (var g = crest.Open())
            {
                g.BeginFigure(new Point(rect.Left, WaveY(rect.Left)), false, false);
                double stp = Math.Max(1.5, rect.Width / 26);
                for (double x = rect.Left + stp; x <= rect.Right; x += stp)
                    g.LineTo(new Point(x, WaveY(x)), true, false);
            }
            crest.Freeze();
            dc.DrawGeometry(null, new Pen(new SolidColorBrush(Color.FromArgb(0xB0, 0xD8, 0xF1, 0xFF)), 1.0), crest);
            dc.Pop();
        }

        private double WaveY(double x)
        {
            double w = ActualWidth;
            double pct = Sys.Clamp(Value, 0, 100) / 100.0;
            double amp = 1.9;
            double baseY = 0.9 + (ActualHeight - 1.8) * (1 - pct);
            double phase = x / w * Math.PI * 2.1 + 0.55;
            return baseY + amp * Math.Sin(phase);
        }
    }
}

// ---------------------------------------------------------------- ring tile

public sealed class SysBatteryRingWidget : WidgetBase
{
    private readonly BatteryRingDraw _draw;
    private readonly TextBlock _value;

    public override string Id => "battery-ring";
    public override string Category => "system";
    public override string DisplayName => "Battery Ring";
    public override double Aspect => 1.0;
    public override Color? Tint => Color.FromRgb(0x30, 0xD1, 0x58);

    public SysBatteryRingWidget()
    {
        var grid = new Grid();
        _draw = new BatteryRingDraw { Value = 0 };
        grid.Children.Add(_draw);

        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false
        };
        var bolt = Sys.Icon(SysIcons.Bolt, 10.4, null, 0, Sys.Br("Lb.Text"));
        bolt.Margin = new Thickness(0, 0, 1.2, 0);
        row.Children.Add(bolt);
        _value = Sys.Num("—", 13.8, Sys.Br("Lb.Text"), 11.6);
        row.Children.Add(_value);
        grid.Children.Add(row);
        Content = grid;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            int pct = SysBattery.Percent(rt);
            _draw.Value = Math.Max(0, pct);
            _value.Text = pct < 0 ? "—" : pct.ToString();
            _draw.Redraw();
        }
        catch { }
    }

    private sealed class BatteryRingDraw : SysDraw
    {
        public double Value { get; set; } = 86;

        protected override void Paint(DrawingContext dc, Size size)
        {
            double w = size.Width, h = size.Height;
            var c = new Point(w / 2, h / 2);
            double thick = 3.4;
            double r = Math.Min(w, h) / 2 - thick / 2 - 5.75;
            double pct = Sys.Clamp(Value, 0, 100);
            Color green = Value <= 20 ? Sys.C("Lb.Red") : Value <= 40 ? Sys.C("Lb.Orange") : Sys.C("Lb.Green");

            dc.DrawEllipse(null, new Pen(Sys.Br("Lb.Track"), thick), c, r, r);

            double sweep = pct * 3.6;
            Sys.Arc(dc, c, r, -90, sweep, new SolidColorBrush(green), thick);

            double gap = 360 - sweep;
            // comet trail through the empty part of the ring
            double[] frac = { 0.16, 0.32, 0.5 };
            double[] radius = { 0.7, 1.05, 1.4 };
            double[] alpha = { 0.14, 0.26, 0.42 };
            for (int i = 0; i < 3; i++)
            {
                if (gap < 8) break;
                double a = (-90 + sweep + gap * frac[i]) * Math.PI / 180;
                var brush = new SolidColorBrush(Color.FromArgb((byte)(alpha[i] * 255), 0xFF, 0xFF, 0xFF));
                Sys.Dot(dc, c.X + r * Math.Cos(a), c.Y + r * Math.Sin(a), radius[i], brush);
            }
            if (gap > 4)
            {
                double ea = (-90 + sweep) * Math.PI / 180;
                Sys.Dot(dc, c.X + r * Math.Cos(ea), c.Y + r * Math.Sin(ea), 1.7,
                    Ui.A(green, 0.55));
            }
            var headBrush = new SolidColorBrush(Colors.White);
            Sys.Dot(dc, c.X, c.Y - r, 2.5, headBrush);
        }
    }
}

// ---------------------------------------------------------------- energy core tile

public sealed class SysBatteryCoreWidget : WidgetBase
{
    private readonly CoreDraw _draw;
    private readonly TextBlock _value;

    public override string Id => "battery-core";
    public override string Category => "system";
    public override string DisplayName => "Battery Core";
    public override double Aspect => 1.0;
    public override Color? Tint => Color.FromRgb(0x30, 0xD1, 0x58);

    public SysBatteryCoreWidget()
    {
        var grid = new Grid();
        _draw = new CoreDraw { Value = 0 };
        grid.Children.Add(_draw);
        _value = Sys.Num("—", 8.6, Brushes.White, 10.4);
        _value.HorizontalAlignment = HorizontalAlignment.Center;
        _value.TextAlignment = TextAlignment.Center;
        _value.VerticalAlignment = VerticalAlignment.Center;
        _value.IsHitTestVisible = false;
        grid.Children.Add(_value);
        Content = grid;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            int pct = SysBattery.Percent(rt);
            _draw.Value = Math.Max(0, pct);
            _value.Text = pct < 0 ? "—" : pct.ToString();
            _draw.Redraw();
        }
        catch { }
    }

    private sealed class CoreDraw : SysDraw
    {
        public double Value { get; set; } = 86;

        protected override void Paint(DrawingContext dc, Size size)
        {
            double w = size.Width, h = size.Height;
            if (w < 8 || h < 8) return;
            var c = new Point(w / 2, h / 2);
            dc.PushClip(new RectangleGeometry(new Rect(0.5, 0.5, w - 1, h - 1), 9.6, 9.6));

            Color green = Value <= 20 ? Sys.C("Lb.Red") : Value <= 40 ? Sys.C("Lb.Orange") : Sys.C("Lb.Green");
            // soft energy glow
            var glow = Sys.Radial(green, 0.17, 0.0, 0.5);
            dc.DrawEllipse(glow, null, c, 14.6, 14.6);

            int filled = (int)Math.Round(Sys.Clamp(Value, 0, 100) / 100.0 * 12);
            for (int i = 0; i < 12; i++)
            {
                double a0 = -94 + i * 30;
                var brush = i < filled ? new SolidColorBrush(green) : Sys.AT("Lb.Text", 0.16);
                Sys.Arc(dc, c, 16.4, a0, 22, brush, 3.5);
            }

            // core
            var coreFill = new SolidColorBrush(Color.FromArgb(0xF2, 0x08, 0x12, 0x18));
            dc.DrawEllipse(coreFill, null, c, 7.6, 7.6);
            dc.DrawEllipse(null, new Pen(Ui.A(green, 0.35), 1.0), c, 9.0, 9.0);
            dc.DrawEllipse(null, new Pen(new SolidColorBrush(green), 1.35), c, 7.7, 7.7);
            dc.Pop();
        }
    }
}

// ---------------------------------------------------------------- dot matrix tile

public sealed class SysBatteryDotsWidget : WidgetBase
{
    private readonly DotDraw _draw;

    public override string Id => "battery-dots";
    public override string Category => "system";
    public override string DisplayName => "Battery Dots";
    public override double Aspect => 1.0;
    public override Color? Tint => Color.FromRgb(0x30, 0xD1, 0x58);

    public SysBatteryDotsWidget()
    {
        var grid = new Grid();
        _draw = new DotDraw { Value = 0 };
        grid.Children.Add(_draw);
        Content = grid;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            _draw.Value = Math.Max(0, SysBattery.Percent(rt));
            _draw.Redraw();
        }
        catch { }
    }

    private sealed class DotDraw : SysDraw
    {
        public double Value { get; set; } = 86;

        private static readonly string[] Digits =
        {
            "111101101101111", // 0
            "010110010010111", // 1
            "111001111100111", // 2
            "111001111001111", // 3
            "101101111001001", // 4
            "111100111001111", // 5
            "111100111101111", // 6
            "111001001001001", // 7
            "111101111101111", // 8
            "111101111001111"  // 9
        };

        protected override void Paint(DrawingContext dc, Size size)
        {
            double w = size.Width;
            if (w < 8) return;
            Color green = Value <= 20 ? Sys.C("Lb.Red") : Value <= 40 ? Sys.C("Lb.Orange") : Sys.C("Lb.Green");
            var fill = new SolidColorBrush(green);
            var empty = Sys.AT("Lb.Text", 0.16);

            // small dot-matrix percentage at the top
            string text = ((int)Math.Round(Value)).ToString();
            double pitch = 2.0, r = 0.74;
            double total = text.Length * 3 * pitch + (text.Length - 1) * pitch * 0.6;
            double x0 = w / 2 - total / 2 + pitch / 2;
            double y0 = 7.8;
            for (int n = 0; n < text.Length; n++)
            {
                int d = text[n] - '0';
                if (d < 0 || d > 9) d = 0;
                var pat = Digits[d];
                for (int row = 0; row < 5; row++)
                {
                    for (int col = 0; col < 3; col++)
                    {
                        if (pat[row * 3 + col] != '1') continue;
                        Sys.Dot(dc, x0 + n * (3 + 0.6) * pitch + col * pitch, y0 + row * pitch, r, fill);
                    }
                }
            }

            // 4x7 dot grid, filling from the bottom row upwards
            double px = 4.57, py = 4.53;
            double startX = w / 2 - (6 * px) / 2;
            double startY = 21.45;
            int totalDots = 28;
            int lit = (int)Math.Round(Sys.Clamp(Value, 0, 100) / 100.0 * totalDots);
            for (int row = 0; row < 4; row++)
            {
                for (int col = 0; col < 7; col++)
                {
                    int index = (3 - row) * 7 + col;
                    Sys.Dot(dc, startX + col * px, startY + row * py, 1.48, index < lit ? fill : empty);
                }
            }
        }
    }
}

// ---------------------------------------------------------------- gauge tile

public sealed class SysBatteryGaugeWidget : WidgetBase
{
    private readonly GaugeDraw _draw;
    private readonly TextBlock _value;

    public override string Id => "battery-gauge";
    public override string Category => "system";
    public override string DisplayName => "Battery Gauge";
    public override double Aspect => 1.0;
    public override Color? Tint => Color.FromRgb(0xFF, 0x9F, 0x0A);

    public SysBatteryGaugeWidget()
    {
        var grid = new Grid();
        _draw = new GaugeDraw { Value = 0 };
        grid.Children.Add(_draw);

        var canvas = new Canvas { IsHitTestVisible = false };
        _value = Sys.Cv(canvas, "86", 7.8, Sys.Br("Lb.Text"), FontWeights.Bold, 0, 30.8, 44, TextAlignment.Center);
        Sys.Cv(canvas, "E", 4.9, Sys.Br("Lb.Text2"), FontWeights.Bold, 7.5, 20.3, 12, TextAlignment.Center);
        Sys.Cv(canvas, "F", 4.9, Sys.Br("Lb.Text2"), FontWeights.Bold, 24.5, 20.3, 12, TextAlignment.Center);
        grid.Children.Add(canvas);
        Content = grid;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            int pct = SysBattery.Percent(rt);
            _draw.Value = Math.Max(0, pct);
            _value.Text = pct < 0 ? "—" : pct.ToString();
            _draw.Redraw();
        }
        catch { }
    }

    private sealed class GaugeDraw : SysDraw
    {
        public double Value { get; set; } = 86;

        protected override void Paint(DrawingContext dc, Size size)
        {
            double w = size.Width, h = size.Height;
            if (w < 12 || h < 12) return;
            var c = new Point(w / 2, 23.6);
            double pct = Sys.Clamp(Value, 0, 100);

            var tickBrush = Sys.AT("Lb.Text2", 0.8);
            for (int i = 0; i <= 8; i++)
            {
                double a = 180 + i * 22.5;
                bool major = i == 4;
                double r1 = major ? 10.0 : 11.4;
                double r2 = major ? 13.9 : 13.4;
                double th = major ? 1.7 : 1.15;
                double rad = a * Math.PI / 180;
                Sys.Seg(dc, c.X + r1 * Math.Cos(rad), c.Y + r1 * Math.Sin(rad),
                    c.X + r2 * Math.Cos(rad), c.Y + r2 * Math.Sin(rad), tickBrush, th);
            }

            // red reserve zone at the E end
            Sys.Arc(dc, c, 14.5, 178.5, 30, Sys.Br("Lb.Red"), 2.2);

            // needle (starts at the hub ring so the hub interior stays clean)
            double na = (180 + pct * 1.8) * Math.PI / 180;
            var dir = new Point(Math.Cos(na), Math.Sin(na));
            var perp = new Point(-Math.Sin(na), Math.Cos(na));
            var base0 = new Point(c.X + dir.X * 2.2 + perp.X * 1.1, c.Y + dir.Y * 2.2 + perp.Y * 1.1);
            var base1 = new Point(c.X + dir.X * 2.2 - perp.X * 1.1, c.Y + dir.Y * 2.2 - perp.Y * 1.1);
            var tip = new Point(c.X + 11.7 * Math.Cos(na), c.Y + 11.7 * Math.Sin(na));
            var geo = new StreamGeometry();
            using (var g = geo.Open())
            {
                g.BeginFigure(base0, true, true);
                g.LineTo(tip, true, true);
                g.LineTo(base1, true, true);
            }
            geo.Freeze();
            dc.DrawGeometry(Sys.Br("Lb.Orange"), null, geo);
            Sys.Dot(dc, tip.X, tip.Y, 0.85, Ui.A(Colors.White, 0.75));

            // hub
            dc.DrawEllipse(Sys.Br("Lb.Card"), new Pen(Sys.AT("Lb.Text2", 0.75), 1.1), c, 2.2, 2.2);

            // ready dot
            Sys.Dot(dc, 34.6, 35.2, 1.55, Sys.Br("Lb.Green"));
        }
    }
}
