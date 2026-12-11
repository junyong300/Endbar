using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Endbar.Mac.Widgets;

/// <summary>
/// Circular gauge matching the Windows CPU/RAM rings: a 270° track with an accent arc,
/// a label in the middle and a caption underneath.
/// </summary>
public sealed class Ring : Control
{
    private double _value;

    public double Value
    {
        get => _value;
        set
        {
            var v = Math.Clamp(value, 0, 100);
            if (Math.Abs(v - _value) < 0.05) return;
            _value = v;
            InvalidateVisual();
        }
    }

    public string CenterText { get; set; } = "";
    public string Caption { get; set; } = "";
    public IBrush ArcBrush { get; set; } = MacTheme.Brush("Eb.Text");
    public IBrush TrackBrush { get; set; } = MacTheme.Brush("Eb.Track");
    public double Thickness { get; set; } = 3;

    public override void Render(DrawingContext ctx)
    {
        var w = Bounds.Width;
        var h = Bounds.Height;
        if (w < 8 || h < 8) return;

        var size = Math.Min(w, h);
        var radius = size / 2 - Thickness;
        var center = new Point(w / 2, h / 2);
        const double sweep = 270;
        const double start = 135;

        DrawArc(TrackBrush, 0, sweep);
        DrawArc(ArcBrush, 0, sweep * Math.Clamp(_value, 0, 100) / 100.0);

        var size2 = Math.Max(6, size * 0.26);
        var text = new FormattedText(CenterText, System.Globalization.CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight, new Typeface(MacUi.NumFont, FontStyle.Normal, FontWeight.SemiBold),
            size2, MacTheme.Brush("Eb.Text"));
        ctx.DrawText(text, new Point(center.X - text.Width / 2, center.Y - text.Height / 2 - (Caption.Length > 0 ? 1 : 0)));

        if (Caption.Length > 0)
        {
            var caption = new FormattedText(Caption, System.Globalization.CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, new Typeface(MacUi.TxtFont), Math.Max(5.5, size * 0.13),
                MacTheme.Brush("Eb.Text3"));
            ctx.DrawText(caption, new Point(center.X - caption.Width / 2, center.Y + text.Height / 2 - 1));
        }

        void DrawArc(IBrush brush, double from, double span)
        {
            if (span <= 0) return;
            var geometry = new StreamGeometry();
            using (var g = geometry.Open())
            {
                var startAngle = (start + from) * Math.PI / 180.0;
                var endAngle = (start + from + span) * Math.PI / 180.0;
                var p0 = new Point(center.X + Math.Cos(startAngle) * radius, center.Y + Math.Sin(startAngle) * radius);
                var p1 = new Point(center.X + Math.Cos(endAngle) * radius, center.Y + Math.Sin(endAngle) * radius);
                g.BeginFigure(p0, false);
                g.ArcTo(p1, new Size(radius, radius), 0, false, SweepDirection.Clockwise);
                g.EndFigure(false);
            }
            ctx.DrawGeometry(null, new Pen(brush, Thickness, lineCap: PenLineCap.Round), geometry);
        }
    }
}

