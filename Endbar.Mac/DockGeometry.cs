using Avalonia;
using Endbar.Core;

namespace Endbar.Mac;

/// <summary>
/// Where the dock sits on screen, in physical pixels. Kept as a pure function so the
/// four edges and the auto-hide positions can be tested without a display.
/// </summary>
public readonly record struct DockPlacement(PixelPoint Shown, PixelPoint Hidden);

public static class DockGeometry
{
    /// <summary>Pixels of the dock left on screen while auto-hidden, so it can still be grabbed.</summary>
    public const int Peek = 3;

    public static DockPlacement Compute(DockEdge edge, PixelRect workArea, double scale,
        double width, double height, double margin, int peek = Peek)
    {
        var w = (int)Math.Ceiling(width * scale);
        var h = (int)Math.Ceiling(height * scale);
        var gap = (int)Math.Round(margin * scale);
        var sliver = (int)Math.Round(peek * scale);

        var centeredX = workArea.X + (workArea.Width - w) / 2;
        var centeredY = workArea.Y + (workArea.Height - h) / 2;

        return edge switch
        {
            DockEdge.Top => new DockPlacement(
                new PixelPoint(centeredX, workArea.Y + gap),
                new PixelPoint(centeredX, workArea.Y - h + sliver)),

            DockEdge.Left => new DockPlacement(
                new PixelPoint(workArea.X + gap, centeredY),
                new PixelPoint(workArea.X - w + sliver, centeredY)),

            DockEdge.Right => new DockPlacement(
                new PixelPoint(workArea.X + workArea.Width - w - gap, centeredY),
                new PixelPoint(workArea.X + workArea.Width - sliver, centeredY)),

            _ => new DockPlacement(
                new PixelPoint(centeredX, workArea.Y + workArea.Height - h - gap),
                new PixelPoint(centeredX, workArea.Y + workArea.Height - sliver))
        };
    }
}
