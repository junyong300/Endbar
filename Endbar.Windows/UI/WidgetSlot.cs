using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Endbar.Core;
using Endbar.UI.Widgets;

namespace Endbar.UI;

/// <summary>
/// Hosts one widget inside the dock, scaled with a Viewbox. The widget is authored 44 design px
/// thick; its length along the dock comes from its aspect (or the user's resize in edit mode).
/// </summary>
public sealed class WidgetSlot : Border
{
    public WidgetBase Widget { get; }
    public WidgetInstance Instance { get; }

    public const double DesignHeight = 44.0;
    /// <summary>Dock px at the trailing end of a slot that grab the resize handle in edit mode.</summary>
    public const double GripZone = 10;

    private readonly Grid _panel;
    private readonly Viewbox _viewbox;
    private readonly Border? _chrome;
    private readonly Rectangle _editFrame;
    private readonly Border _grip;
    private readonly double _designW;
    private double _tileH;
    private bool _vertical;

    public event Action<WidgetSlot>? Clicked;

    /// <summary>Edit (unlocked) mode: the widget can be dragged and resized, clicks don't open its card.</summary>
    public bool Editing { get; private set; }

    public WidgetSlot(WidgetInstance instance, WidgetBase widget, double tileHeight)
    {
        Instance = instance;
        Widget = widget;
        _tileH = tileHeight;
        _designW = Math.Round(widget.Aspect * DesignHeight);
        widget.OnDockOrientationChanged(SettingsStore.Current.IsVertical);

        SnapsToDevicePixels = true;
        UseLayoutRounding = true;

        _panel = new Grid { Width = _designW, Height = DesignHeight };

        if (widget.Chrome)
        {
            var tint = widget.Tint;
            Brush fill = Res("Lb.Card");
            Brush border = Res("Lb.Line");
            if (tint is { } c && SettingsStore.Current.Style == DockStyle.Clear)
            {
                fill = new SolidColorBrush(Color.FromArgb(0x16, c.R, c.G, c.B));
                border = new SolidColorBrush(Color.FromArgb(0x55, c.R, c.G, c.B));
            }
            _chrome = new Border
            {
                CornerRadius = new CornerRadius(widget.Radius),
                Background = fill,
                BorderBrush = border,
                BorderThickness = new Thickness(0.8),
                SnapsToDevicePixels = true
            };
            _panel.Children.Add(_chrome);
        }

        widget.HorizontalAlignment = HorizontalAlignment.Stretch;
        widget.VerticalAlignment = VerticalAlignment.Stretch;
        widget.Width = double.NaN;
        widget.Height = double.NaN;
        _panel.Children.Add(widget);

        _viewbox = new Viewbox
        {
            Child = _panel,
            Stretch = Stretch.Fill,
            StretchDirection = StretchDirection.Both,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            RenderTransformOrigin = new Point(0.5, 0.5)
        };

        // edit-mode chrome lives outside the Viewbox so it stays crisp at every dock size
        var accent = Res("Lb.Accent");
        _editFrame = new Rectangle
        {
            Stroke = accent,
            StrokeThickness = 1.3,
            StrokeDashArray = new DoubleCollection { 3, 2.2 },
            IsHitTestVisible = false,
            Visibility = Visibility.Collapsed,
            SnapsToDevicePixels = true
        };
        _grip = new Border
        {
            Background = accent,
            BorderBrush = new SolidColorBrush(Color.FromArgb(0xCC, 0, 0, 0)),
            BorderThickness = new Thickness(0.8),
            IsHitTestVisible = false,
            Visibility = Visibility.Collapsed
        };

        var host = new Grid();
        host.Children.Add(_viewbox);
        host.Children.Add(_editFrame);
        host.Children.Add(_grip);
        Child = host;

        Background = Brushes.Transparent;
        CornerRadius = new CornerRadius(widget.Radius * (tileHeight / DesignHeight));
        Cursor = Cursors.Hand;
        SetVertical(SettingsStore.Current.IsVertical, tileHeight);

        MouseLeftButtonUp += (_, _) => { if (!Editing) Clicked?.Invoke(this); };
        MouseMove += (_, e) =>
        {
            if (!Editing) return;
            Cursor = InGrip(e.GetPosition(this))
                ? (_vertical ? Cursors.SizeNS : Cursors.SizeWE)
                : Cursors.SizeAll;
        };
        MouseEnter += (_, _) =>
        {
            if (_chrome != null)
                _chrome.Background = Darken(_chrome.Background);
        };
        MouseLeave += (_, _) =>
        {
            if (_chrome != null)
                _chrome.Background = SettingsStore.Current.Style == DockStyle.Clear && widget.Tint is { } c
                    ? new SolidColorBrush(Color.FromArgb(0x16, c.R, c.G, c.B))
                    : Res("Lb.Card");
        };

        Loaded += (_, _) =>
        {
            Widget.Configure(instance.Settings);
            Widget.OnTick(AppRuntime.I);
        };
    }

    // ------------------------------------------------------------------ sizing

    /// <summary>Design px per dock px.</summary>
    public double Scale => _tileH / DesignHeight;

    public bool IsVertical => _vertical;

    /// <summary>
    /// The user can change the length when the widget has a real layout for this axis. Landscape-only
    /// widgets in a vertical dock are shrunk to fit and keep their proportions.
    /// </summary>
    public bool Resizable => !_vertical || Widget.HasVerticalLayout;

    /// <summary>Length along the dock at the widget's own size, in design px.</summary>
    public double DefaultLength => !_vertical
        ? _designW
        : Widget.HasVerticalLayout ? Math.Round(DesignHeight / Widget.VerticalAspect) : DesignHeight / Widget.Aspect;

    private double? _minCache;

    /// <summary>
    /// Shortest length that still fits the widget's content: measured with unlimited room along the
    /// dock, where stretchy parts (bars, meters) collapse and text keeps its full width. Never more
    /// than the default size. Widgets without a measurable size (absolute canvas layouts) would clip,
    /// so they can grow but not shrink.
    /// </summary>
    public double MinLength
    {
        get
        {
            if (_minCache is { } cached) return cached;
            double natural = 0;
            try
            {
                Widget.Measure(_vertical
                    ? new Size(DesignHeight, double.PositiveInfinity)
                    : new Size(double.PositiveInfinity, DesignHeight));
                natural = Math.Ceiling(_vertical ? Widget.DesiredSize.Height : Widget.DesiredSize.Width);
                Widget.InvalidateMeasure();   // the next layout pass measures it at its real size again
            }
            catch { }
            double floor = natural >= 20 ? natural : DefaultLength;
            double min = Math.Min(DefaultLength, Math.Max(26, floor));
            _minCache = min;
            return min;
        }
    }

    public double MaxLength => Math.Max(DefaultLength * 3, DesignHeight * 3);

    /// <summary>Current length along the dock, in design px.</summary>
    public double Length
    {
        get
        {
            // the content-fit minimum is enforced while resizing (SetLength), when the widget has its
            // data; measuring it here, before the first tick, would see an empty widget
            var custom = _vertical ? Instance.VerticalLength : Instance.Length;
            return custom is > 0 && Resizable ? Math.Clamp(custom.Value, 26, MaxLength) : DefaultLength;
        }
    }

    /// <summary>Set the length along the dock (design px); null restores the widget's own size.</summary>
    public void SetLength(double? designLength)
    {
        if (!Resizable) return;
        double? v = designLength is { } d ? Math.Round(Math.Clamp(d, MinLength, MaxLength), 1) : null;
        if (v is { } x && Math.Abs(x - DefaultLength) < 1.5) v = null;   // snaps back to the default size
        if (_vertical) Instance.VerticalLength = v;
        else Instance.Length = v;
        ApplySize();
    }

    public void SetVertical(bool vertical, double tileHeight)
    {
        if (_vertical != vertical) _minCache = null;
        _vertical = vertical;
        _tileH = tileHeight;
        Widget.OnDockOrientationChanged(vertical);
        ApplySize();
    }

    private void ApplySize()
    {
        double k = Scale;
        if (_vertical && !Widget.HasVerticalLayout)
        {
            // Landscape-only widget: keep it proportional, as wide as the dock is thick.
            _panel.Width = _designW;
            _panel.Height = DesignHeight;
            _viewbox.Width = _tileH;
            _viewbox.Height = _tileH / Widget.Aspect;
        }
        else if (_vertical)
        {
            double len = Length;
            _panel.Width = DesignHeight;
            _panel.Height = len;
            _viewbox.Width = _tileH;
            _viewbox.Height = len * k;
        }
        else
        {
            double len = Length;
            _panel.Width = len;
            _panel.Height = DesignHeight;
            _viewbox.Width = len * k;
            _viewbox.Height = _tileH;
        }
        UpdateEditChrome();
    }

    // ------------------------------------------------------------------ edit mode

    public void SetEditing(bool editing)
    {
        if (Editing == editing) return;
        Editing = editing;
        _minCache = null;   // re-measure against today's text when the next resize starts
        // the widget's own buttons (play/pause, timers...) must not react while arranging
        _viewbox.IsHitTestVisible = !editing;
        Cursor = editing ? Cursors.SizeAll : Cursors.Hand;
        UpdateEditChrome();
    }

    /// <summary>True when <paramref name="p"/> (slot coordinates) is on the resize handle.</summary>
    public bool InGrip(Point p) =>
        Editing && Resizable &&
        (_vertical ? p.Y >= ActualHeight - GripZone : p.X >= ActualWidth - GripZone);

    private void UpdateEditChrome()
    {
        double k = Scale;
        _editFrame.RadiusX = _editFrame.RadiusY = Widget.Radius * k;
        _editFrame.Visibility = Editing ? Visibility.Visible : Visibility.Collapsed;
        _grip.Visibility = Editing && Resizable ? Visibility.Visible : Visibility.Collapsed;
        if (_vertical)
        {
            _grip.Width = Math.Min(18, _tileH * 0.42);
            _grip.Height = 4.5;
            _grip.HorizontalAlignment = HorizontalAlignment.Center;
            _grip.VerticalAlignment = VerticalAlignment.Bottom;
            _grip.Margin = new Thickness(0, 0, 0, -2.25);
        }
        else
        {
            _grip.Width = 4.5;
            _grip.Height = Math.Min(18, _tileH * 0.42);
            _grip.HorizontalAlignment = HorizontalAlignment.Right;
            _grip.VerticalAlignment = VerticalAlignment.Center;
            _grip.Margin = new Thickness(0, 0, -2.25, 0);
        }
        _grip.CornerRadius = new CornerRadius(2.25);
    }

    private static Brush Darken(Brush b)
    {
        if (b is SolidColorBrush sb)
        {
            var c = sb.Color;
            int lift = Theme.IsLight(SettingsStore.Current.Style) ? -10 : 12;
            return new SolidColorBrush(Color.FromArgb(
                c.A,
                (byte)Math.Clamp(c.R + lift, 0, 255),
                (byte)Math.Clamp(c.G + lift, 0, 255),
                (byte)Math.Clamp(c.B + lift, 0, 255)));
        }
        return b;
    }

    private static Brush Res(string key) => (Brush)Application.Current.FindResource(key);

    /// <summary>Updates the widget and returns true when its visibility changed (dock must relayout).</summary>
    public bool Refresh()
    {
        bool changed = false;
        try
        {
            bool show = Widget.ShouldShow(AppRuntime.I);
            // while arranging, widgets that are hidden right now (nothing playing...) stay visible, dimmed
            bool want = show || Editing;
            var vis = want ? Visibility.Visible : Visibility.Collapsed;
            if (Visibility != vis) { Visibility = vis; changed = true; }
            Opacity = show ? 1 : 0.45;
        }
        catch { }
        if (Visibility == Visibility.Visible) Widget.OnTick(AppRuntime.I);
        return changed;
    }
}
