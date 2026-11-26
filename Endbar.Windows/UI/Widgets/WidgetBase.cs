using System.Windows.Controls;
using System.Windows.Media;
using Endbar.Core;

namespace Endbar.UI.Widgets;

/// <summary>
/// Every dock widget derives from this. Author the control at the reference size
/// (Height = 44, Width = Aspect * 44) - the dock hosts it in a Viewbox so it stays
/// pixel-perfect at every dock size.
/// </summary>
public abstract class WidgetBase : UserControl
{
    /// <summary>Registry id, e.g. "clock".</summary>
    public abstract string Id { get; }
    public abstract string Category { get; }
    public abstract string DisplayName { get; }
    /// <summary>Width / height ratio in the horizontal dock.</summary>
    public abstract double Aspect { get; }

    /// <summary>Width / height ratio in a vertical dock; defaults to the rotated reference size.</summary>
    public virtual double VerticalAspect => 1.0 / Aspect;

    /// <summary>Called when the host changes between horizontal and vertical layouts.</summary>
    public virtual void OnDockOrientationChanged(bool vertical) { }
    /// <summary>True only when this widget supplies a deliberate portrait layout.</summary>
    public virtual bool HasVerticalLayout => false;

    /// <summary>Draw the standard rounded card behind the widget.</summary>
    public virtual bool Chrome => true;

    /// <summary>Set when the widget paints its own background (solid colour tiles).</summary>
    public virtual bool Opaque => false;

    /// <summary>Corner radius inside the dock (design px).</summary>
    public virtual double Radius => 10;

    /// <summary>Tint used by the Clear style for the card and label.</summary>
    public virtual Color? Tint => null;

    /// <summary>Optional bigger card panel opened by clicking the widget.</summary>
    public virtual System.Windows.FrameworkElement? CreateCard() => null;

    public virtual double CardWidth => 340;

    /// <summary>Called ~1/s. Widgets update their own visuals here.</summary>
    public virtual void OnTick(AppRuntime rt) { }

    public virtual void Configure(IReadOnlyDictionary<string, string> settings) { }

    /// <summary>Red dot in the picker when something new needs attention.</summary>
    public virtual bool HasBadge => false;

    /// <summary>Return false to collapse the widget out of the dock (e.g. nothing is playing).</summary>
    public virtual bool ShouldShow(AppRuntime rt) => true;

    protected static Brush Res(string key) => Theme.Brush(key);
    protected static Color Col(string key) => Theme.ColorOf(key);

    protected static readonly FontFamily FontNum = new("Segoe UI Variable Display, Segoe UI, Segoe UI Semibold");
    protected static readonly FontFamily FontText = new("Segoe UI Variable Text, Segoe UI");
}
