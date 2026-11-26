using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Endbar.Core;
using Endbar.UI;
using Endbar.UI.Widgets;

namespace Endbar.UI.Windows;

/// <summary>
/// One widget cell in the picker: a live mini render of the widget (hosted exactly like
/// <see cref="WidgetSlot"/> does in the dock) plus its name and an "on the bar" badge.
/// </summary>
internal sealed class PickerTile : Border
{
    public WidgetMeta Meta { get; }

    private readonly WidgetSlot? _slot;
    private readonly Border _badge;

    public event Action<PickerTile>? Pressed;

    /// <summary>Max preview width / height inside a cell, in DIPs.</summary>
    public const double PreviewHeight = 58;
    public const double PreviewMaxWidth = 132;
    public const double CellHeight = 100;

    public PickerTile(WidgetMeta meta, WidgetBase widget, double cellWidth)
    {
        Meta = meta;
        CornerRadius = new CornerRadius(10);
        Padding = new Thickness(6, 7, 6, 4);
        Background = Brushes.Transparent;
        Cursor = Cursors.Hand;
        HorizontalAlignment = HorizontalAlignment.Stretch;

        var stack = new StackPanel { Orientation = Orientation.Vertical };
        var host = new Grid { Height = PreviewHeight };

        try
        {
            double designW = Math.Max(1, Math.Round(widget.Aspect * 44));
            double designH = 44;
            double scale = Math.Min(PreviewMaxWidth / designW, PreviewHeight / designH);
            if (scale <= 0 || double.IsNaN(scale) || double.IsInfinity(scale)) scale = 1;
            double tileHeight = designH * scale;

            _slot = new WidgetSlot(new WidgetInstance { Id = meta.Id }, widget, tileHeight)
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
            host.Children.Add(_slot);
        }
        catch
        {
            // A widget that cannot be previewed still gets a tile with its name.
        }

        _badge = new Border
        {
            Width = 18,
            Height = 18,
            CornerRadius = new CornerRadius(9),
            Background = Lb.AccentBrush,
            BorderBrush = Brushes.White,
            BorderThickness = new Thickness(1.4),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, -2, 0, 0),
            Visibility = Visibility.Collapsed,
            IsHitTestVisible = false,
            Child = LbIcons.MiniWhite("check", 10)
        };
        host.Children.Add(_badge);

        var name = Lb.Text(meta.Name, 12, Lb.Txt2, FontWeights.Normal, TextAlignment.Center);
        name.HorizontalAlignment = HorizontalAlignment.Center;
        name.Margin = new Thickness(0, 5, 0, 0);
        name.MaxWidth = Math.Max(40, cellWidth - 16);

        stack.Children.Add(host);
        stack.Children.Add(name);
        Child = stack;

        MouseEnter += (_, _) => SetResourceReference(BackgroundProperty, Lb.HoverKey);
        MouseLeave += (_, _) => Background = Brushes.Transparent;
        MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            Pressed?.Invoke(this);
        };
    }

    public void SetOnDock(bool on) => _badge.Visibility = on ? Visibility.Visible : Visibility.Collapsed;

    public void Refresh()
    {
        try { _slot?.Refresh(); } catch { }
    }
}
