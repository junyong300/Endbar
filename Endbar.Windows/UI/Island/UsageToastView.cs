using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Endbar.Core;
using Endbar.Core.Island;
using Endbar.UI.Widgets;

namespace Endbar.UI.Island;

/// <summary>
/// The "your quota just went down" card. It shows the window's bar travelling from the value the
/// island last showed to the new one, with the delta called out next to it.
/// </summary>
public sealed class UsageToastView : Grid, IIslandTick
{
    private readonly UsageMeter _meter;
    private readonly TextBlock _from;
    private readonly TextBlock _to;
    private readonly Border _deltaChip;
    private readonly TextBlock _deltaText;
    private readonly TextBlock _reset;
    private readonly Border _glow;
    private readonly Sparkline _spark;
    private readonly Spring _chipOpacity = new(0) { Stiffness = 260, Damping = 22 };
    private readonly Spring _chipScale = new(0.55) { Stiffness = 320, Damping = 18 };
    private readonly Spring _glowLevel = new(0);

    public UsageDrop Usage { get; }

    public event Action? Dismissed;

    public UsageToastView(UsageDrop drop)
    {
        Usage = drop;
        Width = IslandMetrics.NotificationWidth;
        Height = IslandMetrics.NotificationHeight;
        ClipToBounds = true;
        // Centred, so while the island morphs the card is revealed/cropped evenly on both sides
        // instead of being cut off from the right.
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Center;

        var accent = IslandPalette.MeasureColor;
        var accentBrush = new SolidColorBrush(accent);

        IslandAnimationHub.Add(this);

        // A plain gradient wash instead of a DropShadowEffect: the effect sat on a background-less
        // border (so it drew nothing) yet still forced an offscreen blur pass on every frame the
        // island resized around it.
        var wash = new RadialGradientBrush
        {
            Center = new Point(0.12, 0.0),
            GradientOrigin = new Point(0.12, 0.0),
            RadiusX = 0.9,
            RadiusY = 1.3
        };
        wash.GradientStops.Add(new GradientStop(Color.FromArgb(77, accent.R, accent.G, accent.B), 0));
        wash.GradientStops.Add(new GradientStop(Color.FromArgb(0, accent.R, accent.G, accent.B), 1));
        wash.Freeze();
        _glow = new Border
        {
            CornerRadius = new CornerRadius(IslandMetrics.NotificationRadius),
            IsHitTestVisible = false,
            Opacity = 0,
            Background = wash
        };
        Children.Add(_glow);

        var root = new Grid { Margin = new Thickness(18, 13, 18, 12) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        // ---------------------------------------------------------------- header
        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var badge = AiBrands.Badge(Usage.Reading.Brand, 24);
        badge.Margin = new Thickness(0, 0, 9, 0);
        Grid.SetColumn(badge, 0);
        header.Children.Add(badge);

        var title = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        title.Children.Add(IslandPalette.Txt(Usage.Reading.Provider, 12.5, IslandPalette.Text, FontWeights.SemiBold));
        title.Children.Add(IslandPalette.Chip(
            IslandPalette.Txt(Usage.Reading.Window.ToLowerInvariant(), 10, IslandPalette.Text2, FontWeights.Medium),
            IslandPalette.Alpha(Colors.White, 0.07), 6, new Thickness(6, 1.5, 6, 1.5)));
        ((FrameworkElement)title.Children[1]).Margin = new Thickness(7, 0, 0, 0);
        Grid.SetColumn(title, 1);
        header.Children.Add(title);

        _deltaText = IslandPalette.Num(Usage.DeltaText, 11.5, Brushes.White);
        _deltaChip = IslandPalette.Chip(_deltaText, accentBrush, 999, new Thickness(8, 2.5, 8, 2.5));
        _deltaChip.RenderTransformOrigin = new Point(0.5, 0.5);
        _deltaChip.RenderTransform = new ScaleTransform(0.4, 0.4);
        _deltaChip.Opacity = 0;
        Grid.SetColumn(_deltaChip, 2);
        header.Children.Add(_deltaChip);

        Grid.SetRow(header, 0);
        root.Children.Add(header);

        // ---------------------------------------------------------------- numbers
        var numbers = new Grid { Margin = new Thickness(0, 8, 0, 7) };
        numbers.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        numbers.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        numbers.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        _from = IslandPalette.Num(Math.Round(Usage.FromDisplay).ToString("0") + "% " + AiMeasure.Word, 15, IslandPalette.Text3);
        _from.Margin = new Thickness(0, 0, 8, 0);
        Grid.SetColumn(_from, 0);
        numbers.Children.Add(_from);

        var arrow = IslandGlyphs.Icon("M2 10 H16 M11.4 5.4 L16 10 L11.4 14.6", 15, IslandPalette.Text3, 1.4);
        arrow.Margin = new Thickness(0, 0, 9, 0);
        Grid.SetColumn(arrow, 1);
        numbers.Children.Add(arrow);

        _to = IslandPalette.Num(Usage.ToDisplay < 0 ? "-" : Math.Round(Usage.ToDisplay).ToString("0") + "% " + AiMeasure.Word, 21, IslandPalette.Text);
        Grid.SetColumn(_to, 2);
        numbers.Children.Add(_to);
        _to.HorizontalAlignment = HorizontalAlignment.Left;

        Grid.SetRow(numbers, 1);
        root.Children.Add(numbers);

        // ---------------------------------------------------------------- meter
        _meter = new UsageMeter
        {
            Height = 9,
            Thickness = 9,
            CornerRadius = 4.5
        };
        _meter.FillBrush = IslandPalette.MeasureFill;
        _meter.GhostBrush = IslandPalette.MeasureGhost;
        _meter.Jump(Math.Clamp(Usage.FromDisplay, 0, 100));

        var meterHost = new Grid { Margin = new Thickness(0, 0, 0, 7) };
        meterHost.Children.Add(_meter);
        Grid.SetRow(meterHost, 2);
        root.Children.Add(meterHost);

        // ---------------------------------------------------------------- footer
        var footer = new Grid();
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var caption = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var arrowGlyph = IslandGlyphs.Icon(Usage.Reset ? "M10 3.4 A6.6 6.6 0 1 1 5.2 5.6 M10 6.6 V10.4 H6.2" : "M10 3.2 V13.6 M4.8 8.6 L10 13.6 L15.2 8.6", 11, IslandPalette.Text3, 1.4);
        arrowGlyph.Margin = new Thickness(0, 0, 5, 0);
        caption.Children.Add(arrowGlyph);
        _reset = IslandPalette.Txt(
            Usage.Reset
                ? (string.IsNullOrWhiteSpace(Usage.Reading.Reset) ? "window reset" : "window reset · back in " + Usage.Reading.Reset)
                : (string.IsNullOrWhiteSpace(Usage.Reading.Reset) ? "usage fell" : "usage fell · resets in " + Usage.Reading.Reset),
            10.5, IslandPalette.Text3, FontWeights.Medium);
        caption.Children.Add(_reset);
        Grid.SetColumn(caption, 0);
        footer.Children.Add(caption);

        _spark = new Sparkline
        {
            Values = AiUsageStore.Series(new AiRow { Shape = Usage.Reading.Shape, Percent = Math.Max(8, Usage.ToDisplay) }),
            Stroke = IslandPalette.MeasureFill,
            Width = 96,
            Height = 18,
            Opacity = 0.85
        };
        Grid.SetColumn(_spark, 1);
        footer.Children.Add(_spark);

        Grid.SetRow(footer, 3);
        root.Children.Add(footer);

        Children.Add(root);

        Loaded += (_, _) => Play();
        // Start immediately too: the card is built, sized and animated by the shell before the
        // first layout pass in some hosts (including the offline preview renderer).
        Play();
    }

    private bool _played;

    private void Play()
    {
        if (_played) return;
        _played = true;
        // Numbers read straight off the bar's spring, so the label and the fill move as one (the
        // old counter integrated at a fixed 1/240 s per frame, so it ran 4x slow at 60 Hz).
        // Passing `from` also flashes the ghost segment for the distance just lost.
        if (Usage.ToDisplay >= 0)
        {
            _meter.Changed += UpdateNumber;
            _meter.Present(Math.Clamp(Usage.ToDisplay, 0, 100), Math.Clamp(Usage.FromDisplay, 0, 100));
        }

        // The delta chip pops with the same spring the rest of the island uses.
        _chipOpacity.To(1);
        _chipScale.To(1);
        _glowLevel.Jump(0.9);
        _glowLevel.To(0.22);
        IslandAnimationHub.Kick();
    }

    public bool Tick(double dt)
    {
        bool moving = _chipOpacity.Step(dt);
        moving |= _chipScale.Step(dt);
        moving |= _glowLevel.Step(dt);
        _deltaChip.Opacity = Ease.Clamp01(_chipOpacity.Value);
        if (_deltaChip.RenderTransform is ScaleTransform scale)
        {
            scale.ScaleX = Math.Max(0.2, _chipScale.Value);
            scale.ScaleY = Math.Max(0.2, _chipScale.Value);
        }
        _glow.Opacity = Math.Clamp(_glowLevel.Value, 0, 1);
        return moving;
    }

    private string _lastNumber = "";

    private void UpdateNumber()
    {
        double shown = _meter.Displayed;
        if (shown < 0) return;
        string text = Math.Round(shown).ToString("0") + "% " + AiMeasure.Word;
        if (text == _lastNumber) return;   // only touch the TextBlock (and re-layout) when it changes
        _lastNumber = text;
        _to.Text = text;
    }

    /// <summary>Stop animating and leave the frame pump. Called by the shell once the card has
    /// faded out, so finished cards are not walked every frame.</summary>
    public void Release()
    {
        _meter.Changed -= UpdateNumber;
        IslandAnimationHub.Remove(_meter);
        IslandAnimationHub.Remove(this);
    }
}

/// <summary>Layout constants for the island - kept here so the shell and pages agree.</summary>
public static class IslandMetrics
{
    public const double CollapsedHeight = 36;
    public const double CollapsedMinWidth = 186;
    public const double CollapsedMaxWidth = 340;
    public const double ExpandedWidth = 566;
    public const double ExpandedHeight = 402;
    public const double NotificationWidth = 430;
    public const double NotificationHeight = 148;
    public const double NotificationRadius = 24;
    public const double HudWidth = 306;
    public const double HudHeight = 62;
    public const double Pad = 14;
    public const double ExpandedRadius = 26;
    public const double CollapsedRadius = 18;
    public const double HudRadius = 20;

    public const double HeaderHeight = 46;
    public const double PagePaddingX = 18;
    public const double PagePaddingY = 12;
}
