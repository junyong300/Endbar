using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Endbar.Core;
using Endbar.UI.Widgets;
using Endbar.UI.Windows;

namespace Endbar.UI;

/// <summary>
/// The "All Widgets" panel: category sidebar, search, size filter and a live grid of every
/// registered widget. Clicking a tile adds / removes it from the dock immediately.
/// </summary>
public sealed class PickerWindow : LbWindow
{
    private const double SidebarWidth = 200;
    private const double PanelW = 1040;
    private const double PanelH = 680;
    private const double CellTarget = 150;

    private static PickerWindow? _i;

    private sealed class NavRow
    {
        public required string Id { get; init; }
        public required Border Root { get; init; }
        public required TextBlock Label { get; init; }
        public required TextBlock Count { get; init; }
        public required FrameworkElement Icon { get; init; }
        public required FrameworkElement IconSelected { get; init; }
    }

    private sealed class Group
    {
        public required string Category { get; init; }
        public required StackPanel Root { get; init; }
        public required FrameworkElement Header { get; init; }
        public required WrapPanel Wrap { get; init; }
        public required List<PickerTile> Tiles { get; init; }
        public required TextBlock CountLabel { get; init; }
    }

    private LbTextField _search = null!;
    private StackPanel _nav = null!;
    private StackPanel _sections = null!;
    private ScrollViewer _scroll = null!;
    private TextBlock _headerTitle = null!;
    private TextBlock _headerCount = null!;
    private TextBlock _headerInBar = null!;
    private TextBlock _empty = null!;
    private LbSegmented _size = null!;

    private readonly List<NavRow> _navRows = new();
    private readonly List<Group> _groups = new();
    private string _category = "*";
    private string _query = "";
    private int _sizeMode;

    private bool _built;
    private bool _subscribed;

    // ------------------------------------------------------------------ lifetime

    public static void ShowSingleton()
    {
        try
        {
            if (_i != null)
            {
                _i.Present(true);
                return;
            }
            _i = new PickerWindow();
            _i.Closed += (_, _) => _i = null;
            _i.Present(true);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("picker failed: " + ex);
        }
    }

    private PickerWindow() : base("Widgets", PanelW, PanelH, reserveDock: true)
    {
        BuildAll();
        Subscribe();
        Loaded += (_, _) =>
        {
            try { _search.Box.Focus(); } catch { }
        };
    }

    private void Subscribe()
    {
        if (_subscribed) return;
        _subscribed = true;
        try { AppRuntime.I.Tick += OnTick; } catch { }
        try { AppRuntime.I.SettingsChanged += OnSettingsChanged; } catch { }
    }

    protected override void OnClosed(EventArgs e)
    {
        try { AppRuntime.I.Tick -= OnTick; } catch { }
        try { AppRuntime.I.SettingsChanged -= OnSettingsChanged; } catch { }
        _subscribed = false;
        base.OnClosed(e);
    }

    private void OnSettingsChanged()
    {
        try
        {
            if (!IsVisible) return;
            BuildAll();
        }
        catch { }
    }

    // ------------------------------------------------------------------ layout

    private void BuildAll()
    {
        string query = _query;
        string category = _category;
        int sizeMode = _sizeMode;

        _navRows.Clear();
        _groups.Clear();

        var root = new Grid();
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(SidebarWidth) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var sidebar = BuildSidebar();
        Grid.SetColumn(sidebar, 0);
        root.Children.Add(sidebar);
        BuildNav();

        var main = BuildMain();
        Grid.SetColumn(main, 1);
        root.Children.Add(main);

        Body.Children.Clear();
        SetContent(root);

        _query = query;
        _category = category;
        _sizeMode = sizeMode;
        if (_search.Text != query) _search.Text = query;

        BuildGrid();
        ApplyFilter();
        SelectCategory(_category, false);
        UpdateNavCounts();
        _built = true;
    }

    private FrameworkElement BuildSidebar()
    {
        var g = new Grid();
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        _search = new LbTextField("", "Search widgets…")
        {
            Margin = new Thickness(12, 12, 12, 10),
            VerticalAlignment = VerticalAlignment.Top
        };
        _search.Changed += text =>
        {
            _query = text ?? "";
            ApplyFilter();
        };
        Grid.SetRow(_search, 0);
        g.Children.Add(_search);

        _nav = new StackPanel { Margin = new Thickness(0, 2, 0, 12) };
        var navScroll = new ScrollViewer
        {
            Content = _nav,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Focusable = false,
            Padding = new Thickness(0, 0, 2, 0)
        };
        Grid.SetRow(navScroll, 1);
        g.Children.Add(navScroll);

        var edge = new Border { Width = 1, HorizontalAlignment = HorizontalAlignment.Right, Background = Lb.B(Lb.LineKey) };
        Grid.SetRowSpan(edge, 2);
        g.Children.Add(edge);

        return g;
    }

    private void BuildNav()
    {
        _nav.Children.Clear();
        _navRows.Clear();
        AddNavRow("*", "All Widgets");
        foreach (var (id, name) in WidgetCategories.All) AddNavRow(id, name);
    }

    private void AddNavRow(string id, string label)
    {
        var normalIcon = LbIcons.Mini(LbIcons.CategoryKind(id), Lb.AccentBrush, 15);
        var selectedIcon = LbIcons.Mini(LbIcons.CategoryKind(id), Brushes.White, 15);
        selectedIcon.Visibility = Visibility.Collapsed;
        var iconHost = new Grid { Width = 24, Height = 18, VerticalAlignment = VerticalAlignment.Center };
        iconHost.Children.Add(Lb.Centered(normalIcon));
        iconHost.Children.Add(Lb.Centered(selectedIcon));

        var name = Lb.Text(label, 12.5, Lb.Txt);
        var count = Lb.Text("0", 11, Lb.Txt3);
        count.HorizontalAlignment = HorizontalAlignment.Right;
        count.Margin = new Thickness(6, 0, 10, 0);

        var g = new Grid { Height = 30 };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        iconHost.Margin = new Thickness(8, 0, 0, 0);
        g.Children.Add(iconHost);
        name.Margin = new Thickness(3, 0, 0, 0);
        Grid.SetColumn(name, 1);
        g.Children.Add(name);
        Grid.SetColumn(count, 2);
        g.Children.Add(count);

        var row = new Border
        {
            CornerRadius = new CornerRadius(8),
            Margin = new Thickness(10, 1, 10, 1),
            Background = Brushes.Transparent,
            Cursor = Cursors.Hand,
            Child = g
        };
        row.MouseEnter += (_, _) =>
        {
            if (!string.Equals(id, _category, StringComparison.OrdinalIgnoreCase))
                row.SetResourceReference(Border.BackgroundProperty, Lb.HoverKey);
            else
                row.Background = Lb.AccentBrush;
        };
        row.MouseLeave += (_, _) =>
        {
            if (!string.Equals(id, _category, StringComparison.OrdinalIgnoreCase))
                row.Background = Brushes.Transparent;
        };
        row.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            SelectCategory(id, true);
        };

        _nav.Children.Add(row);
        _navRows.Add(new NavRow
        {
            Id = id,
            Root = row,
            Label = name,
            Count = count,
            Icon = normalIcon,
            IconSelected = selectedIcon
        });
    }

    private FrameworkElement BuildMain()
    {        var g = new Grid();

        var wash = new Border();
        Lb.Bg(wash, Lb.HoverKey);
        g.Children.Add(wash);

        var outer = new Grid();
        outer.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        outer.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        // header
        var head = new Grid { Margin = new Thickness(20, 10, 18, 6) };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        _headerTitle = Lb.Text("All Widgets", 17, Lb.Txt, FontWeights.SemiBold);
        head.Children.Add(_headerTitle);

        var pill = new Border
        {
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(7, 1, 7, 1),
            Margin = new Thickness(10, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Background = Lb.B(Lb.TrackKey)
        };
        _headerCount = Lb.Text("0", 11, Lb.Txt2);
        pill.Child = _headerCount;
        Grid.SetColumn(pill, 1);
        head.Children.Add(pill);

        _headerInBar = Lb.Text("0 in bar", 11.5, Lb.Txt3);
        _headerInBar.Margin = new Thickness(10, 0, 0, 0);
        Grid.SetColumn(_headerInBar, 2);
        head.Children.Add(_headerInBar);

        _size = new LbSegmented(new[] { "Any", "1×1", "Wide" }, 0, 11.5)
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center
        };
        _size.Changed += i => { _sizeMode = i; ApplyFilter(); };
        Grid.SetColumn(_size, 4);
        head.Children.Add(_size);

        Grid.SetRow(head, 0);
        outer.Children.Add(head);

        _sections = new StackPanel { Margin = new Thickness(18, 2, 10, 26) };
        _scroll = new ScrollViewer
        {
            Content = _sections,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Focusable = false,
            Padding = new Thickness(0, 0, 2, 0),
            PanningMode = PanningMode.VerticalOnly
        };
        Grid.SetRow(_scroll, 1);
        outer.Children.Add(_scroll);

        _empty = Lb.Text("No widgets match.", 13, Lb.Txt2, FontWeights.Normal, TextAlignment.Center);
        _empty.HorizontalAlignment = HorizontalAlignment.Center;
        _empty.VerticalAlignment = VerticalAlignment.Center;
        _empty.Margin = new Thickness(0, 40, 0, 0);
        _empty.IsHitTestVisible = false;
        _empty.Visibility = Visibility.Collapsed;
        Grid.SetRow(_empty, 1);
        outer.Children.Add(_empty);

        g.Children.Add(outer);
        return g;
    }

    // ------------------------------------------------------------------ grid

    private void BuildGrid()
    {
        _sections.Children.Clear();
        _groups.Clear();

        List<WidgetMeta> all;
        try { all = WidgetCatalog.Registry.All.ToList(); }
        catch { all = new List<WidgetMeta>(); }

        double avail = PanelWidth - SidebarWidth - 18 - 10 - 22;
        int columns = Math.Max(2, (int)Math.Floor(avail / CellTarget));
        double cellW = Math.Floor(avail / columns);

        var known = new HashSet<string>(WidgetCategories.All.Select(c => c.Id), StringComparer.OrdinalIgnoreCase);
        var byCat = new Dictionary<string, List<WidgetMeta>>(StringComparer.OrdinalIgnoreCase);
        foreach (var m in all)
        {
            if (!byCat.TryGetValue(m.Category ?? "", out var list))
                byCat[m.Category ?? ""] = list = new List<WidgetMeta>();
            list.Add(m);
        }

        foreach (var (id, name) in WidgetCategories.All)
        {
            if (byCat.TryGetValue(id, out var metas) && metas.Count > 0)
                AddGroup(id, name, metas, cellW);
        }
        // Categories registered by widget families that are not in the canonical list.
        foreach (var kv in byCat)
        {
            if (known.Contains(kv.Key) || kv.Value.Count == 0) continue;
            AddGroup(kv.Key, WidgetCategories.NameOf(kv.Key), kv.Value, cellW);
        }

        if (_groups.Count == 0)
        {
            var none = Lb.Text("No widgets are registered yet.", 13, Lb.Txt2);
            none.HorizontalAlignment = HorizontalAlignment.Left;
            none.Margin = new Thickness(4, 24, 0, 0);
            _sections.Children.Add(none);
        }
    }

    private void AddGroup(string categoryId, string name, List<WidgetMeta> metas, double cellW)
    {
        var group = new StackPanel { Margin = new Thickness(0, 6, 0, 10) };

        var head = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(4, 10, 0, 8),
            VerticalAlignment = VerticalAlignment.Center
        };
        head.Children.Add(Lb.Centered(LbIcons.Category(categoryId, 15)));
        var label = Lb.Text(name, 12, Lb.Txt2, FontWeights.SemiBold);
        label.Margin = new Thickness(7, 0, 0, 0);
        head.Children.Add(label);
        var countLabel = Lb.Text(metas.Count.ToString(), 11, Lb.Txt3);
        countLabel.Margin = new Thickness(7, 0, 0, 0);
        head.Children.Add(countLabel);

        var wrap = new WrapPanel
        {
            Orientation = Orientation.Horizontal,
            ItemWidth = cellW,
            ItemHeight = PickerTile.CellHeight
        };

        var tiles = new List<PickerTile>(metas.Count);
        var onDock = OnDockIds();
        foreach (var meta in metas)
        {
            WidgetBase? widget = null;
            try { widget = WidgetCatalog.Registry.Create(meta.Id); } catch { }
            var tile = new PickerTile(meta, widget ?? new FallbackWidget(meta), cellW);
            tile.Pressed += Toggle;
            tile.SetOnDock(onDock.Contains(meta.Id));
            wrap.Children.Add(tile);
            tiles.Add(tile);
        }

        group.Children.Add(head);
        group.Children.Add(wrap);
        _sections.Children.Add(group);

        _groups.Add(new Group
        {
            Category = categoryId,
            Root = group,
            Header = head,
            Wrap = wrap,
            Tiles = tiles,
            CountLabel = countLabel
        });
    }

    private static HashSet<string> OnDockIds()
    {
        try
        {
            return new HashSet<string>(
                SettingsStore.Current.Widgets.Select(w => w.Id),
                StringComparer.OrdinalIgnoreCase);
        }
        catch
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }
    }

    private void RefreshBadges()
    {
        var on = OnDockIds();
        foreach (var g in _groups)
            foreach (var t in g.Tiles)
                t.SetOnDock(on.Contains(t.Meta.Id));
        try { _headerInBar.Text = SettingsStore.Current.Widgets.Count + " in bar"; } catch { }
    }

    // ------------------------------------------------------------------ filtering

    private void ApplyFilter(bool scrollTop = true)
    {
        if (!_built && _groups.Count == 0) return;
        string q = (_query ?? "").Trim();
        int visibleTotal = 0;

        foreach (var g in _groups)
        {
            int count = 0;
            foreach (var tile in g.Tiles)
            {
                bool okCat = _category == "*" || string.Equals(tile.Meta.Category, _category, StringComparison.OrdinalIgnoreCase);
                bool okQuery = q.Length == 0 ||
                               tile.Meta.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
                bool okSize = _sizeMode == 0 ||
                              (_sizeMode == 1 ? tile.Meta.Aspect <= 1.15 : tile.Meta.Aspect > 1.15);
                bool visible = okCat && okQuery && okSize;
                tile.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
                if (visible) count++;
            }

            bool showGroup = count > 0;
            g.Root.Visibility = showGroup ? Visibility.Visible : Visibility.Collapsed;
            if (showGroup) visibleTotal += count;
            g.CountLabel.Text = count.ToString();

            bool showHeader = _category == "*" || q.Length > 0;
            g.Header.Visibility = showHeader ? Visibility.Visible : Visibility.Collapsed;
        }

        _headerTitle.Text = _category == "*" ? "All Widgets" : WidgetCategories.NameOf(_category);
        _headerCount.Text = visibleTotal.ToString();
        RefreshBadges();
        _empty.Visibility = visibleTotal == 0 && _groups.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (scrollTop && _scroll != null) _scroll.ScrollToTop();
    }

    private void SelectCategory(string id, bool scroll)
    {
        _category = id;
        foreach (var row in _navRows)
        {
            bool sel = row.Id == id;
            row.Root.Background = sel ? Lb.AccentBrush : Brushes.Transparent;
            row.Label.Foreground = sel ? Brushes.White : Lb.B(Lb.Txt);
            row.Count.Foreground = sel ? Lb.Alpha(Colors.White, 0.85) : Lb.B(Lb.Txt3);
            row.Icon.Visibility = sel ? Visibility.Collapsed : Visibility.Visible;
            row.IconSelected.Visibility = sel ? Visibility.Visible : Visibility.Collapsed;
        }
        ApplyFilter();
        if (scroll && _scroll != null) _scroll.ScrollToTop();
    }

    private void UpdateNavCounts()
    {
        Dictionary<string, int> counts;
        try
        {
            counts = WidgetCatalog.Registry.All
                .GroupBy(m => m.Category ?? "")
                .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);
        }
        catch { counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); }

        int total = counts.Values.Sum();
        foreach (var row in _navRows)
        {
            int n = row.Id == "*" ? total : counts.TryGetValue(row.Id, out var c) ? c : 0;
            row.Count.Text = n.ToString();
        }
    }

    // ------------------------------------------------------------------ toggling

    private void Toggle(PickerTile tile)
    {
        try
        {
            var settings = SettingsStore.Current;
            if (settings.Widgets == null) settings.Widgets = new List<WidgetInstance>();
            var id = tile.Meta.Id;
            int index = settings.Widgets.FindIndex(w => string.Equals(w.Id, id, StringComparison.OrdinalIgnoreCase));
            if (index >= 0)
            {
                settings.Widgets.RemoveAt(index);
            }
            else
            {
                settings.Widgets.Add(new WidgetInstance { Id = id });
            }

            AppCommands.RebuildDock();
            RefreshBadges();
            UpdateNavCounts();
            ApplyFilter(scrollTop: false);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("picker toggle failed: " + ex);
        }
    }

    // ------------------------------------------------------------------ live previews

    private void OnTick()
    {
        if (!IsVisible || _scroll == null) return;
        try
        {
            double top = _scroll.VerticalOffset;
            double bottom = top + Math.Max(1, _scroll.ViewportHeight) + 24;
            foreach (var g in _groups)
            {
                if (g.Root.Visibility != Visibility.Visible) continue;
                foreach (var tile in g.Tiles)
                {
                    if (tile.Visibility != Visibility.Visible) continue;
                    try
                    {
                        var p = tile.TranslatePoint(new Point(0, 0), _sections);
                        if (p.Y + tile.ActualHeight < top - 24 || p.Y > bottom) continue;
                        tile.Refresh();
                    }
                    catch { }
                }
            }
        }
        catch { }
    }

    // ------------------------------------------------------------------ diagnostics

    /// <summary>Off-screen render used for visual verification (see RenderElement).</summary>
    public static void RenderForDiagnostics(string path)
    {
        var window = new PickerWindow
        {
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = -12000,
            Top = -12000
        };
        try
        {
            window.Show();
            Pump();
            window.UpdateLayout();
            Pump(2);
            RenderElement((FrameworkElement)window.Content, path);
        }
        finally
        {
            try { window.Close(); } catch { }
        }
    }

    /// <summary>Verifies the add/remove path without a visible window: writes settings and rebuilds.</summary>
    public static string DiagnosticsToggleTest(string id)
    {
        try
        {
            var window = new PickerWindow();
            var tile = window._groups.SelectMany(g => g.Tiles)
                .FirstOrDefault(t => string.Equals(t.Meta.Id, id, StringComparison.OrdinalIgnoreCase));
            if (tile == null)
            {
                window.Close();
                return "tile-missing:" + id;
            }

            int rebuilds = 0;
            var previous = AppCommands.RebuildDockAction;
            AppCommands.RebuildDockAction = () =>
            {
                rebuilds++;
                try { previous?.Invoke(); } catch { }
            };

            int before = Count(id);
            window.Toggle(tile);
            int afterAdd = Count(id);
            window.Toggle(tile);
            int afterRemove = Count(id);

            AppCommands.RebuildDockAction = previous;
            window.Close();
            return $"id={id} before={before} afterAdd={afterAdd} afterRemove={afterRemove} rebuilds={rebuilds}";
        }
        catch (Exception ex)
        {
            return "test-failed:" + ex.Message;
        }
    }

    private static int Count(string id) =>
        SettingsStore.Current.Widgets.Count(w => string.Equals(w.Id, id, StringComparison.OrdinalIgnoreCase));

    // ------------------------------------------------------------------ fallback widget

    /// <summary>Shown only while a family has not registered its widget yet.</summary>
    private sealed class FallbackWidget : WidgetBase
    {
        private readonly WidgetMeta _meta;
        public FallbackWidget(WidgetMeta meta)
        {
            _meta = meta;
            Content = Ui.Round(new System.Windows.Controls.Grid(), 8, Lb.Alpha(Colors.White, 0.06));
            Width = Math.Max(20, meta.Aspect * 40);
            Height = 40;
        }
        public override string Id => _meta.Id;
        public override string Category => _meta.Category;
        public override string DisplayName => _meta.Name;
        public override double Aspect => _meta.Aspect;
        public override bool Chrome => false;
    }
}
