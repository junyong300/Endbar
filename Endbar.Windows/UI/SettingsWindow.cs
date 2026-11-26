using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Endbar.Core;
using Endbar.UI.Windows;

namespace Endbar.UI;

/// <summary>
/// System-Settings-style panel: grouped sidebar on the left (search + navigation), scrolling
/// content pane on the right. Every control writes straight through to SettingsStore and
/// asks the dock to refresh.
/// </summary>
public sealed partial class SettingsWindow : LbWindow
{
    private const double SidebarWidth = 240;
    private const double PanelW = 920;
    private const double PanelH = 660;

    private static SettingsWindow? _i;

    private sealed record NavItem(string Key, string Label, string Kind, string Color);

    private sealed class NavRow
    {
        public required NavItem Item { get; init; }
        public required Border Root { get; init; }
        public required TextBlock Label { get; init; }
        public required FrameworkElement Icon { get; init; }
        public required FrameworkElement IconSelected { get; init; }
    }

    private static readonly (string Group, NavItem[] Items)[] NavSpec =
    {
        ("General", new[]
        {
            new NavItem("about", "About", "info", "#8E8E93"),
            new NavItem("launch", "Launch at startup", "power", "#30D158"),
            new NavItem("language", "Language", "globe", "#0A84FF"),
            new NavItem("updates", "Updates", "sync", "#BF5AF2")
        }),
        ("Appearance", new[]
        {
            new NavItem("style", "Style", "palette", "#5E5CE6"),
            new NavItem("accent", "Accent", "droplet", "#FF375F"),
            new NavItem("icons", "Icons", "grid", "#0A84FF"),
            new NavItem("names", "Names", "text", "#FF9F0A"),
            new NavItem("appicons", "App icons", "grid", "#30D158"),
            new NavItem("previews", "Window previews", "window", "#64D2FF")
        }),
        ("Dock", new[]
        {
            new NavItem("size", "Size", "size", "#0A84FF"),
            new NavItem("position", "Position", "dock", "#5E5CE6"),
            new NavItem("width", "Width", "hsplit", "#64D2FF"),
            new NavItem("padding", "Padding", "padding", "#30D158"),
            new NavItem("spacing", "Spacing", "spacing", "#30D158"),
            new NavItem("distance", "Distance from edge", "distance", "#FF9F0A"),
            new NavItem("autohide", "Auto-hide", "eye", "#BF5AF2"),
            new NavItem("reserve", "Keep windows above", "layers", "#0A84FF"),
            new NavItem("lock", "Lock", "lock", "#8E8E93"),
            new NavItem("magnification", "Magnification", "magnify", "#FFD60A"),
            new NavItem("displays", "Displays", "monitor", "#0A84FF"),
            new NavItem("float", "Float over windows", "layers", "#5E5CE6"),
            new NavItem("taskbar", "Taskbar", "taskbar", "#FF453A")
        }),
        ("Widgets", new[] { new NavItem("widgets", "Widgets", "grid", "#BF5AF2") }),
        ("Calendars", new[] { new NavItem("calendars", "Calendars", "calendar", "#FF453A") }),
        ("Automations", new[] { new NavItem("automations", "Automations", "bolt", "#FFD60A") }),
        ("Accounts", new[] { new NavItem("accounts", "Accounts", "key", "#30D158") })
    };

    private readonly List<NavRow> _navRows = new();
    private readonly List<(TextBlock Header, List<NavRow> Rows)> _navGroups = new();
    private string _current = "about";
    private string _navQuery = "";
    private LbTextField _search = null!;
    private StackPanel _navHost = null!;
    private StackPanel _pageHost = null!;
    private ScrollViewer _pageScroll = null!;
    private bool _subscribed;

    // ------------------------------------------------------------------ lifetime

    public static void ShowSingleton()
    {
        try
        {
            if (_i != null)
            {
                _i.Present(false);
                return;
            }
            _i = new SettingsWindow();
            _i.Closed += (_, _) => _i = null;
            _i.Present(false);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("settings failed: " + ex);
        }
    }

    private SettingsWindow() : base("Settings", PanelW, PanelH)
    {
        BuildAll();
        Subscribe();
    }

    private void Subscribe()
    {
        if (_subscribed) return;
        _subscribed = true;
    }

    protected override void OnClosed(EventArgs e)
    {
        _subscribed = false;
        base.OnClosed(e);
    }

    // ------------------------------------------------------------------ shell

    private void BuildAll()
    {
        string current = _current;
        string query = _navQuery;
        _navRows.Clear();
        _navGroups.Clear();

        var root = new Grid();
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(SidebarWidth) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var sidebar = BuildSidebar();
        Grid.SetColumn(sidebar, 0);
        root.Children.Add(sidebar);

        var content = BuildContentPane();
        Grid.SetColumn(content, 1);
        root.Children.Add(content);

        Body.Children.Clear();
        SetContent(root);

        BuildNav();
        _navQuery = query;
        if (_search.Text != query) _search.Text = query;
        ApplyNavFilter();
        ShowPage(string.IsNullOrEmpty(current) ? "about" : current);
    }

    private FrameworkElement BuildSidebar()
    {
        var g = new Grid();
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        _search = new LbTextField("", "Search")
        {
            Margin = new Thickness(12, 12, 12, 10),
            VerticalAlignment = VerticalAlignment.Top
        };
        _search.Changed += text =>
        {
            _navQuery = text ?? "";
            ApplyNavFilter();
        };
        Grid.SetRow(_search, 0);
        g.Children.Add(_search);

        _navHost = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
        var scroll = new ScrollViewer
        {
            Content = _navHost,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Focusable = false,
            Padding = new Thickness(0, 0, 2, 0)
        };
        Grid.SetRow(scroll, 1);
        g.Children.Add(scroll);

        var edge = new Border
        {
            Width = 1,
            HorizontalAlignment = HorizontalAlignment.Right,
            Background = Lb.B(Lb.LineKey)
        };
        Grid.SetRowSpan(edge, 2);
        g.Children.Add(edge);

        return g;
    }

    private FrameworkElement BuildContentPane()
    {
        var g = new Grid();
        var wash = new Border();
        Lb.Bg(wash, Lb.HoverKey);
        g.Children.Add(wash);

        _pageHost = new StackPanel();
        _pageScroll = new ScrollViewer
        {
            Content = _pageHost,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Focusable = false,
            Padding = new Thickness(28, 22, 24, 30),
            PanningMode = PanningMode.VerticalOnly
        };
        g.Children.Add(_pageScroll);
        return g;
    }

    private void BuildNav()
    {
        _navHost.Children.Clear();
        foreach (var (group, items) in NavSpec)
        {
            var header = Lb.Text(group, 11.5, Lb.Txt3, FontWeights.SemiBold);
            header.Margin = new Thickness(16, 14, 12, 4);
            _navHost.Children.Add(header);
            var rows = new List<NavRow>();

            foreach (var item in items)
            {
                var icon = LbIcons.Mini(item.Kind, Brushes.White, 12);
                var iconSel = LbIcons.Mini(item.Kind, Brushes.White, 12);
                iconSel.Visibility = Visibility.Collapsed;

                var square = new Border
                {
                    Width = 20,
                    Height = 20,
                    CornerRadius = new CornerRadius(6),
                    Background = Lb.Hex(item.Color),
                    VerticalAlignment = VerticalAlignment.Center
                };
                var squareHost = new Grid { Width = 24, Height = 20 };
                squareHost.Children.Add(Lb.Centered(square));
                squareHost.Children.Add(Lb.Centered(icon));
                squareHost.Children.Add(Lb.Centered(iconSel));

                var label = Lb.Text(item.Label, 12.5, Lb.Txt);
                label.Margin = new Thickness(2, 0, 8, 0);

                var row = new Border
                {
                    CornerRadius = new CornerRadius(7),
                    Margin = new Thickness(10, 1, 10, 1),
                    Background = Brushes.Transparent,
                    Cursor = Cursors.Hand,
                    Height = 29,
                    Padding = new Thickness(6, 0, 4, 0)
                };
                var rowGrid = new Grid();
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                rowGrid.Children.Add(squareHost);
                Grid.SetColumn(label, 1);
                rowGrid.Children.Add(label);
                row.Child = rowGrid;

                var navRow = new NavRow
                {
                    Item = item,
                    Root = row,
                    Label = label,
                    Icon = icon,
                    IconSelected = iconSel
                };
                row.MouseEnter += (_, _) =>
                {
                    if (!string.Equals(item.Key, _current, StringComparison.OrdinalIgnoreCase))
                        row.SetResourceReference(Border.BackgroundProperty, Lb.HoverKey);
                };
                row.MouseLeave += (_, _) =>
                {
                    if (!string.Equals(item.Key, _current, StringComparison.OrdinalIgnoreCase))
                        row.Background = Brushes.Transparent;
                };
                row.MouseLeftButtonUp += (_, e) =>
                {
                    e.Handled = true;
                    ShowPage(item.Key);
                };

                _navHost.Children.Add(row);
                rows.Add(navRow);
                _navRows.Add(navRow);
            }
            _navGroups.Add((header, rows));
        }
    }

    private void ApplyNavFilter()
    {
        string q = (_navQuery ?? "").Trim();
        foreach (var (header, rows) in _navGroups)
        {
            int visible = 0;
            foreach (var row in rows)
            {
                bool show = q.Length == 0 ||
                            row.Item.Label.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
                row.Root.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
                if (show) visible++;
            }
            header.Visibility = visible > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    // ------------------------------------------------------------------ pages

    private void ShowPage(string key)
    {
        if (string.IsNullOrEmpty(key)) key = "about";
        _current = key;

        foreach (var row in _navRows)
        {
            bool selected = string.Equals(row.Item.Key, key, StringComparison.OrdinalIgnoreCase);
            row.Root.Background = selected ? Lb.AccentBrush : Brushes.Transparent;
            row.Label.Foreground = selected ? Brushes.White : Lb.B(Lb.Txt);
            row.Icon.Visibility = selected ? Visibility.Collapsed : Visibility.Visible;
            row.IconSelected.Visibility = selected ? Visibility.Visible : Visibility.Collapsed;
        }

        try
        {
            _pageHost.Children.Clear();
            var (title, subtitle) = HeaderFor(key);
            _pageHost.Children.Add(Lb.PageHeader(title, subtitle));
            var body = BuildPageBody(key);
            if (body != null) _pageHost.Children.Add(body);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("settings page failed: " + ex);
            var fail = Lb.Caption("This page could not be loaded.", 12.5, Lb.Txt2);
            _pageHost.Children.Add(fail);
        }

        if (_pageScroll != null) _pageScroll.ScrollToTop();
    }

    private static (string Title, string Subtitle) HeaderFor(string key) => key switch
    {
        "about" => ("About", "Endbar 0.1.0 — widgets alongside the Windows taskbar."),
        "launch" => ("Launch at startup", "Start Endbar automatically when you sign in."),
        "language" => ("Language", "Choose the language used by the interface."),
        "updates" => ("Updates", "Check for new versions of Endbar."),
        "style" => ("Style", "Choose how the dock and panels look."),
        "accent" => ("Accent", "The accent colour used for highlights and controls."),
        "icons" => ("Icons", "Icon size used on the dock."),
        "names" => ("Names", "Show the name of each app under its icon."),
        "appicons" => ("App icons", "Show the Start button and app icons on the left."),
        "previews" => ("Window previews", "Preview open windows when hovering an app."),
        "size" => ("Size", "The height of dock items."),
        "position" => ("Position", "Which screen edge the dock sits on."),
        "width" => ("Width", "How wide the dock bar stretches."),
        "padding" => ("Padding", "Space between the dock edge and its items."),
        "spacing" => ("Spacing", "Space between items on the bar."),
        "distance" => ("Distance from edge", "Offset between the dock and the screen edge."),
        "autohide" => ("Auto-hide", "Hide the dock until you move the pointer to the edge."),
        "reserve" => ("Keep windows above the dock", "Maximized windows stop above the dock instead of covering it."),
        "lock" => ("Lock", "Prevent accidental changes to the dock layout."),
        "magnification" => ("Magnification", "Grow icons as the pointer moves across the dock."),
        "displays" => ("Displays", "Which display the dock appears on."),
        "float" => ("Float over windows", "Keep the dock above normal windows."),
        "taskbar" => ("Taskbar", "What to do with the Windows taskbar."),
        "widgets" => ("Widgets", "Widgets that live on the bar."),
        "calendars" => ("Calendars", "Subscribe to iCal feeds to show events."),
        "automations" => ("Automations", "Small things Endbar does for you."),
        "accounts" => ("Accounts", "Connect the services your widgets read from."),
        _ => ("Settings", "")
    };

    // ------------------------------------------------------------------ commit helpers

    /// <summary>Writes through to the dock (and persists).</summary>
    private static void Commit(bool rebuildDock = false)
    {
        try
        {
            if (rebuildDock) AppCommands.RebuildDock();
            else AppCommands.RefreshAction?.Invoke();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("commit refresh failed: " + ex);
        }
        try { SettingsStore.Save(); } catch { }
    }

    /// <summary>Re-applies the theme resources and rebuilds both panels.</summary>
    private void CommitTheme(bool rebuildDock = false)
    {
        try
        {
            var s = SettingsStore.Current;
            Theme.Apply(s);
            SettingsStore.Save();
            AppRuntime.I.NotifySettingsChanged();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("theme commit failed: " + ex);
        }
        Commit(rebuildDock);
        BuildAll();
    }

    private static void Info(string message) => System.Diagnostics.Debug.WriteLine("[settings] " + message);

    // ------------------------------------------------------------------ diagnostics

    /// <summary>Off-screen render of the window (optionally a given page) for visual verification.</summary>
    public static void RenderForDiagnostics(string path, string? page = null)
    {
        var window = new SettingsWindow
        {
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = -12000,
            Top = -12000
        };
        try
        {
            if (!string.IsNullOrEmpty(page)) window.ShowPage(page);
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
}
