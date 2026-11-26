using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Endbar.Core;
using Endbar.Mac.Widgets;

namespace Endbar.Mac;

/// <summary>The dock surface: one rounded slot per widget, themed per dock style.</summary>
public sealed class MacDockBar : Border
{
    private readonly List<(MacWidget Widget, Border Slot)> _slots = new();
    private readonly DockWindow? _owner;
    private readonly StackPanel _stack;
    private CardWindow? _card;
    private string? _cardId;

    public MacDockBar(DockWindow? owner)
    {
        _owner = owner;
        _stack = new StackPanel { Orientation = Orientation.Horizontal };
        Child = _stack;
        _stack.PointerMoved += (_, e) => Magnify(e.GetPosition(_stack).X);
        _stack.PointerExited += (_, _) => Magnify(double.NaN);
        ContextMenu = BuildMenu();
        Restyle();
        MacTheme.Changed += Restyle;
        MacRuntime.I.Tick += Tick;
    }

    private AppSettings Settings => SettingsStore.Current;

    public double SlotHeight => Settings.TileHeight;

    /// <summary>Extra vertical room the window needs so magnified tiles are not clipped.</summary>
    public double MagnifyHeadroom =>
        Settings.Magnification && !Settings.IsVertical
            ? SlotHeight * Math.Max(0, Settings.MagnifyScale - 1) + 4
            : 0;

    /// <summary>True while a popover is open, so auto-hide does not pull it out from under the pointer.</summary>
    public bool HasOpenCard => _card is not null;

    public void Rebuild()
    {
        _stack.Orientation = Settings.IsVertical ? Orientation.Vertical : Orientation.Horizontal;
        foreach (var (_, slot) in _slots) _stack.Children.Remove(slot);
        _slots.Clear();

        var instances = Settings.Widgets.Where(w => MacWidgetRegistry.Create(w.Id) is not null).ToList();
        if (instances.Count == 0)
            instances = MacWidgetRegistry.Defaults.Select(id => new WidgetInstance { Id = id }).ToList();

        foreach (var instance in instances)
        {
            var widget = MacWidgetRegistry.Create(instance);
            if (widget is null) continue;
            var slot = MakeSlot(widget);
            _slots.Add((widget, slot));
            _stack.Children.Add(slot);
        }

        Restyle();
        _owner?.Fit();
    }

    private Border MakeSlot(MacWidget widget)
    {
        var (width, height) = SlotSize(widget);

        var slot = new Border
        {
            Width = width,
            Height = height,
            CornerRadius = new CornerRadius(MacTheme.Glass ? height / 2 : Math.Min(10, height * 0.28)),
            Background = Brushes.Transparent,
            Child = VerticalChild(widget),
            Cursor = new Cursor(StandardCursorType.Hand)
        };

        slot.PointerEntered += (_, _) => slot.Background = MacTheme.Brush("Lb.Hover");
        slot.PointerExited += (_, _) => slot.Background = Brushes.Transparent;
        ToolTip.SetTip(slot, widget.DisplayName);
        ToolTip.SetShowDelay(slot, 600);        slot.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(slot).Properties.IsLeftButtonPressed) return;
            ToggleCard(widget, slot);
        };
        return slot;
    }

    private void ToggleCard(MacWidget widget, Control anchor)
    {
        if (_cardId == widget.Id)
        {
            CloseCard();
            return;
        }
        CloseCard();
        var content = widget.CreateCard();
        if (content is null) return;
        _cardId = widget.Id;
        _card = new CardWindow(content);
        _card.ShowNear(anchor, _owner);
        _card.Closed += (_, _) =>
        {
            if (_cardId == widget.Id) _cardId = null;
        };
    }

    public void CloseCard()
    {
        _cardId = null;
        _card?.Close();
        _card = null;
    }

    private void Restyle()
    {
        var s = Settings;
        Background = MacTheme.Brush("Lb.Dock");
        BorderBrush = MacTheme.Brush("Lb.DockBorder");
        BorderThickness = new Thickness(1);
        CornerRadius = new CornerRadius(MacTheme.Glass ? 22 : 14);
        Padding = new Thickness(s.DockPadding);
        _stack.Spacing = s.Spacing;

        foreach (var (widget, slot) in _slots)
        {
            var (width, height) = SlotSize(widget);
            slot.Width = width;
            slot.Height = height;
            slot.CornerRadius = new CornerRadius(MacTheme.Glass ? height / 2 : Math.Min(10, height * 0.28));
        }

        MacUi.Shadow(this, blur: 18, y: 4, opacity: 0.45);
    }

    /// <summary>Vertical docks prefer a widget's narrow layout; otherwise the tile is scaled to fit.</summary>
    private Control VerticalChild(MacWidget widget)
    {
        if (!Settings.IsVertical) return widget;
        return widget.CompactContent ?? new Viewbox { Child = widget, Stretch = Stretch.Uniform };
    }

    private (double Width, double Height) SlotSize(MacWidget widget)
    {
        var tile = SlotHeight;
        if (!Settings.IsVertical) return (Math.Max(28, Math.Round(tile * widget.Aspect)), tile);
        // A dedicated narrow layout fits a square; scaled tiles need room to stay legible.
        if (widget.CompactContent is not null) return (tile, tile);
        var height = Math.Round(tile * Math.Clamp(widget.Aspect, 1.0, 1.6));
        return (tile, Math.Max(28, height));
    }

    public double DesiredWidth => Settings.IsVertical
        ? TotalLength(new[] { SlotHeight }, Settings.Spacing, Settings.DockPadding)
        : TotalLength(_slots.Select(s => s.Slot.Width).ToArray(), Settings.Spacing, Settings.DockPadding);

    public double DesiredHeight => Settings.IsVertical
        ? TotalLength(_slots.Select(s => s.Slot.Height).ToArray(), Settings.Spacing, Settings.DockPadding)
        : TotalLength(new[] { SlotHeight }, Settings.Spacing, Settings.DockPadding);

    private void Tick()
    {
        var rt = MacRuntime.I;
        foreach (var (widget, slot) in _slots)
        {
            if (widget.ShouldShow(rt)) widget.OnTick(rt);
        }
    }

    /// <summary>
    /// macOS-style magnification: tiles near the pointer grow, neighbours ease back.
    /// Passing NaN (pointer left) restores every tile.
    /// </summary>
    private void Magnify(double pointerX)
    {
        var settings = Settings;
        if (!settings.Magnification || settings.IsVertical)
        {
            foreach (var (_, slot) in _slots) slot.RenderTransform = null;
            return;
        }

        if (double.IsNaN(pointerX))
        {
            foreach (var (_, slot) in _slots) slot.RenderTransform = null;
            return;
        }

        var reach = SlotHeight * 2.0;
        var peak = Math.Max(1.0, settings.MagnifyScale);
        foreach (var (_, slot) in _slots)
        {
            var center = slot.Bounds.X + slot.Bounds.Width / 2;
            var scale = ScaleFor(pointerX, center, reach, peak);
            if (scale <= 1.001)
            {
                slot.RenderTransform = null;
                continue;
            }
            slot.RenderTransformOrigin = new RelativePoint(0.5, 1, RelativeUnit.Relative);
            slot.RenderTransform = new ScaleTransform(scale, scale);
        }
    }

    /// <summary>Right-click menu so common dock actions do not require the settings window.</summary>
    private ContextMenu BuildMenu()
    {
        var menu = new ContextMenu();
        menu.Items.Add(MenuItemFor("Settings…", () => MacSettingsWindow.ShowSingleton()));
        menu.Items.Add(MenuItemFor("Refresh widgets", () =>
        {
            MacRuntime.I.ClaudeUsage.Poll(true);
            MacRuntime.I.OpenCodeUsage.Poll(true);
            MacRuntime.I.ChatGptUsage.Poll(true);
            MacRuntime.I.AntigravityUsage.Poll(true);
            MacSystemService.I.Poll();
            MacSystemService.I.PollMemory();
            MacSystemService.I.PollBattery();
            MacSystemService.I.PollNetwork();
            MacMediaService.I.Poll();
            MacVolumeService.I.Poll();
            MacWifiService.I.Poll();
            MacCalendarService.I.Refresh(true);
        }));
        menu.Items.Add(MenuItemFor("Toggle auto-hide", () =>
        {
            var s = SettingsStore.Current;
            s.AutoHide = !s.AutoHide;
            MacRuntime.I.NotifySettingsChanged();
        }));
        menu.Items.Add(MenuItemFor("Toggle magnification", () =>
        {
            var s = SettingsStore.Current;
            s.Magnification = !s.Magnification;
            MacRuntime.I.NotifySettingsChanged();
        }));
        menu.Items.Add(new Separator());
        menu.Items.Add(MenuItemFor("Quit Endbar", MacTray.Quit));
        return menu;
    }

    private static MenuItem MenuItemFor(string header, Action action)
    {
        var item = new MenuItem { Header = header };
        item.Click += (_, _) => action();
        return item;
    }

    /// <summary>Tile scale based on distance from the pointer; 1 when the pointer has left.</summary>
    internal static double ScaleFor(double pointerX, double center, double reach, double peak)
    {
        if (double.IsNaN(pointerX) || reach <= 0) return 1;
        var weight = Math.Max(0, 1 - Math.Abs(pointerX - center) / reach);
        return 1 + (Math.Max(1, peak) - 1) * weight;
    }

    /// <summary>Dock length along one axis: tiles plus spacing plus padding plus the 1 px border.</summary>
    internal static double TotalLength(IReadOnlyCollection<double> tiles, double spacing, double padding)
    {
        if (tiles.Count == 0) return padding * 2 + 2;
        return tiles.Sum() + Math.Max(0, tiles.Count - 1) * spacing + padding * 2 + 2;
    }
}


