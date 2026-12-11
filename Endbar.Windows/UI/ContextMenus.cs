using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Endbar.UI;

/// <summary>Small helper for building the dock's context menus with the app's look.</summary>
public sealed class ContextMenuBuilder
{
    private readonly ContextMenu _menu = new()
    {
        HasDropShadow = true,
        Padding = new Thickness(5),
        FontFamily = new System.Windows.Media.FontFamily("Segoe UI Variable Text, Segoe UI"),
        FontSize = 13
    };

    public ContextMenuBuilder()
    {
        _menu.Style = (Style)Application.Current.FindResource("EbContextMenu");
        _menu.Foreground = (System.Windows.Media.Brush)Application.Current.FindResource("Eb.Text");
        _menu.FontFamily = new System.Windows.Media.FontFamily("Segoe UI Variable Text, Segoe UI");
    }

    public void Item(string label, Action action, bool isChecked = false, string? shortcut = null)
    {
        var item = new MenuItem { Header = label, FontSize = 12.5 };
        item.Style = (Style)Application.Current.FindResource("EbMenuItem");
        if (shortcut != null)
        {
            var grid = new Grid();
            grid.Children.Add(new TextBlock { Text = label });
            grid.Children.Add(new TextBlock
            {
                Text = shortcut,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(24, 0, 0, 0),
                Opacity = 0.55,
                FontSize = 12
            });
            item.Header = grid;
        }
        if (isChecked) item.Icon = new TextBlock { Text = "✓", FontSize = 12, Foreground = System.Windows.Media.Brushes.White };
        item.Click += (_, _) => action();
        _menu.Items.Add(item);
    }

    public void Separator()
    {
        var sep = new Separator();
        sep.Style = (Style)Application.Current.FindResource("EbSeparator");
        _menu.Items.Add(sep);
    }

    public void Show(Window owner, Point at)
    {
        _menu.PlacementTarget = owner;
        _menu.HorizontalOffset = at.X;
        _menu.VerticalOffset = at.Y;
        _menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Absolute;
        _menu.IsOpen = true;
    }

    /// <summary>Open at a position in device pixels (as returned by PointToScreen).</summary>
    public void ShowScreen(Point devicePoint)
    {
        var scale = 1.0;
        try
        {
            var source = PresentationSource.FromVisual(Application.Current.MainWindow);
            if (source?.CompositionTarget != null) scale = source.CompositionTarget.TransformToDevice.M11;
        }
        catch { }
        _menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Absolute;
        _menu.HorizontalOffset = devicePoint.X / scale;
        _menu.VerticalOffset = devicePoint.Y / scale;
        _menu.IsOpen = true;
    }
}

public static class StartAppLauncher
{
    public static void Launch(Endbar.Core.StartApp app)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(app.AppUserModelId))
                Core.Native.ShellLink.OpenAppId(app.AppUserModelId);
            else
                Core.Native.ShellLink.Open(app.Path, app.Args);
        }
        catch { }
    }

    public static void Close(Endbar.Core.StartApp app)
    {
        try
        {
            foreach (var p in System.Diagnostics.Process.GetProcessesByName(
                         System.IO.Path.GetFileNameWithoutExtension(app.Path)))
                p.CloseMainWindow();
        }
        catch { }
    }
}

