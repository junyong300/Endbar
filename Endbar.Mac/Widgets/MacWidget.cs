using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Endbar.Mac;

namespace Endbar.Mac.Widgets;

/// <summary>
/// A dock tile. Mirrors the Windows WidgetBase so ports stay mechanical.
/// Derives from <see cref="Decorator"/> rather than UserControl: the tile renders its child
/// directly, with no dependence on a control theme supplying a ContentPresenter.
/// </summary>
public abstract class MacWidget : Decorator
{
    /// <summary>The tile contents. Backed by the decorator's child.</summary>
    public Control? Content
    {
        get => Child;
        set => Child = value;
    }
    public abstract string Id { get; }
    public abstract string Category { get; }
    public abstract string DisplayName { get; }

    /// <summary>Width relative to the tile height (44 design px = 1.0).</summary>
    public abstract double Aspect { get; }

    /// <summary>Popover content shown when the tile is clicked. Null = no popover.</summary>
    public virtual Control? CreateCard() => null;

    /// <summary>Height relative to the tile width when the dock runs up a side edge.</summary>
    public virtual double VerticalAspect => 1.0 / Aspect;

    /// <summary>True only when this widget supplies a deliberate portrait layout.</summary>
    public virtual bool HasVerticalLayout => false;

    /// <summary>
    /// Narrow layout for a vertical (left/right) dock. Null falls back to scaling the
    /// normal tile, which is legible but small.
    /// </summary>
    public virtual Control? CreateCompact() => null;

    private Control? _compact;
    private bool _compactBuilt;

    /// <summary>Cached narrow layout; building it twice would double-subscribe its timers.</summary>
    public Control? CompactContent
    {
        get
        {
            if (!_compactBuilt)
            {
                _compact = CreateCompact();
                _compactBuilt = true;
            }
            return _compact;
        }
    }

    public virtual void OnTick(MacRuntime rt) { }

    public virtual bool ShouldShow(MacRuntime rt) => true;

    public virtual double Radius => 10;

    /// <summary>Backing settings entry, so a widget can persist its own options.</summary>
    public Endbar.Core.WidgetInstance? Instance { get; internal set; }

    protected string Setting(string key, string fallback) =>        Instance is not null && Instance.Settings.TryGetValue(key, out var value) ? value : fallback;

    protected void SetSetting(string key, string value)
    {
        if (Instance is null) return;
        Instance.Settings[key] = value;
        Endbar.Core.SettingsStore.Save();
    }

    /// <summary>
    /// Wires a compact control to the runtime clock while it is on screen, and unhooks it when
    /// the dock rebuilds, so rebuilt tiles do not accumulate subscriptions.
    /// </summary>
    protected static T Live<T>(T control, Action update) where T : Control
    {
        control.AttachedToVisualTree += (_, _) =>
        {
            MacRuntime.I.Tick += update;
            update();
        };
        control.DetachedFromVisualTree += (_, _) => MacRuntime.I.Tick -= update;
        return control;
    }

    protected static IBrush Res(string key) => MacTheme.Brush(key);
    protected static Color Col(string key) => MacTheme.ColorOf(key);
}

/// <summary>Thin rounded meter used by the usage tiles (0..100).</summary>
public sealed class Meter : Control
{
    private double _value;

    public double Value
    {
        get => _value;
        set
        {
            var v = Math.Clamp(value, 0, 100);
            if (Math.Abs(v - _value) < 0.01) return;
            _value = v;
            InvalidateVisual();
        }
    }

    public IBrush TrackBrush { get; set; } = MacTheme.Brush("Eb.Track");
    public IBrush FillBrush { get; set; } = MacUi.Accent();
    public double Radius { get; set; } = 2;

    public override void Render(DrawingContext ctx)
    {
        var w = Bounds.Width;
        var h = Bounds.Height;
        if (w <= 0 || h <= 0) return;
        var r = Math.Min(Radius, h / 2);
        ctx.DrawRectangle(TrackBrush, null, new RoundedRect(new Avalonia.Rect(0, 0, w, h), r));
        var fill = w * Math.Clamp(_value, 0, 100) / 100.0;
        if (fill <= 0.5) return;
        ctx.DrawRectangle(FillBrush, null, new RoundedRect(new Avalonia.Rect(0, 0, fill, h), r));
    }
}


