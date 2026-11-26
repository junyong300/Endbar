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
        _stack.Children.Clear();
        _appSlots.Clear();

        AddAppIcons();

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

    // ------------------------------------------------------------------ pinned apps

    private readonly List<Border> _appSlots = new();

    /// <summary>
    /// App icons in front of the widgets, like the Windows dock. Uses the shared pinned list when
    /// it has entries that resolve on this Mac, otherwise the first few applications.
    /// </summary>
    private void AddAppIcons()
    {
        if (!Settings.ShowAppIcons) return;
        var apps = MacAppsService.I.Apps;
        if (apps.Count == 0)
        {
            MacAppsService.I.Refresh(force: true);
            return;
        }

        var chosen = new List<MacAppsEntry>();
        foreach (var pinned in Settings.Pinned)
        {
            var match = apps.FirstOrDefault(a =>
                string.Equals(a.Name, pinned.Name, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(a.Path, pinned.Path, StringComparison.OrdinalIgnoreCase));
            if (match is not null && chosen.All(c => c.Path != match.Path)) chosen.Add(match);
        }
        if (chosen.Count == 0) chosen = apps.Take(6).ToList();

        foreach (var app in chosen)
        {
            var slot = MakeAppSlot(app);
            _appSlots.Add(slot);
            _stack.Children.Add(slot);
        }

        if (_appSlots.Count > 0) _stack.Children.Add(Separator());
    }

    private Border MakeAppSlot(MacAppsEntry app)
    {
        var tile = SlotHeight;
        var icon = new Image
        {
            Width = tile * 0.66,
            Height = tile * 0.66,
            Stretch = Stretch.Uniform,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center
        };
        try
        {
            if (app.IconPath.Length > 0) icon.Source = new Avalonia.Media.Imaging.Bitmap(app.IconPath);
        }
        catch { }

        var dot = new Border
        {
            Width = 4,
            Height = 4,
            CornerRadius = new CornerRadius(2),
            Background = Brushes.Transparent,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 1)
        };
        var content = new StackPanel
        {
            Spacing = 1,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            Children = { icon, dot }
        };

        var slot = new Border
        {
            Width = tile,
            Height = tile,
            CornerRadius = new CornerRadius(MacTheme.Glass ? tile / 2 : Math.Min(10, tile * 0.28)),
            Background = Brushes.Transparent,
            Child = content,
            Cursor = new Cursor(StandardCursorType.Hand)
        };

        void SyncRunning()
        {
            var running = MacAppsService.I.Running.Contains(app.Name);
            dot.Background = running ? MacTheme.Brush("Lb.Text") : Brushes.Transparent;
        }
        slot.AttachedToVisualTree += (_, _) => SyncRunning();
        MacRuntime.I.Tick += SyncRunning;

        slot.PointerEntered += (_, _) => slot.Background = MacTheme.Brush("Lb.Hover");
        slot.PointerExited += (_, _) => slot.Background = Brushes.Transparent;
        ToolTip.SetTip(slot, app.Name);
        ToolTip.SetShowDelay(slot, 400);

        slot.PointerPressed += (_, e) =>
        {
            var point = e.GetCurrentPoint(slot);
            if (point.Properties.IsLeftButtonPressed) MacAppsService.Launch(app);
        };
        slot.ContextMenu = AppMenu(app);
        return slot;
    }

    private ContextMenu AppMenu(MacAppsEntry app)
    {
        var menu = new ContextMenu();
        var open = new MenuItem { Header = "Open " + app.Name };
        open.Click += (_, _) => MacAppsService.Launch(app);
        menu.Items.Add(open);

        var reveal = new MenuItem { Header = "Show in Finder" };
        reveal.Click += (_, _) =>
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("open", "-R " + app.Path) { UseShellExecute = false });
            }
            catch { }
        };
        menu.Items.Add(reveal);

        var pinned = Settings.Pinned.Any(p => string.Equals(p.Name, app.Name, StringComparison.OrdinalIgnoreCase));
        var toggle = new MenuItem { Header = pinned ? "Remove from dock" : "Keep in dock" };
        toggle.Click += (_, _) =>
        {
            if (pinned)
                Settings.Pinned.RemoveAll(p => string.Equals(p.Name, app.Name, StringComparison.OrdinalIgnoreCase));
            else
                Settings.Pinned.Add(new Endbar.Core.PinnedApp { Name = app.Name, Path = app.Path, Kind = "app" });
            Endbar.Core.SettingsStore.Save();
            MacRuntime.I.NotifySettingsChanged();
        };
        menu.Items.Add(toggle);
        return menu;
    }

    private static Border Separator()
    {
        var line = new Border
        {
            Width = 1,
            Height = 22,
            Background = MacTheme.Brush("Lb.Line"),
            Margin = new Thickness(2, 0, 2, 0),
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
        };
        return line;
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
        // A deliberate portrait layout defines its own height; otherwise the tile is scaled.
        if (widget.HasVerticalLayout) return (tile, Math.Max(28, Math.Round(tile * widget.VerticalAspect)));
        if (widget.CompactContent is not null) return (tile, tile);
        var height = Math.Round(tile * Math.Clamp(widget.Aspect, 1.0, 1.6));
        return (tile, Math.Max(28, height));
    }

    /// <summary>Measured from the stack, so pinned app icons and the separator are included.</summary>
    public double DesiredWidth
    {
        get
        {
            if (Settings.IsVertical) return TotalLength(new[] { SlotHeight }, Settings.Spacing, Settings.DockPadding);
            var lengths = _stack.Children.OfType<Control>()
                .Select(c => double.IsNaN(c.Width) ? SlotHeight : c.Width)
                .ToArray();
            return TotalLength(lengths, Settings.Spacing, Settings.DockPadding);
        }
    }

    public double DesiredHeight
    {
        get
        {
            if (!Settings.IsVertical) return TotalLength(new[] { SlotHeight }, Settings.Spacing, Settings.DockPadding);
            var lengths = _stack.Children.OfType<Control>()
                .Select(c => double.IsNaN(c.Height) ? SlotHeight : c.Height)
                .ToArray();
            return TotalLength(lengths, Settings.Spacing, Settings.DockPadding);
        }
    }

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





