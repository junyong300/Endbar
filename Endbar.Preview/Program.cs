using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Endbar.Core;
using Endbar.Mac;

namespace Endbar.Preview;

/// <summary>
/// Renders the macOS dock through Avalonia's headless platform so layout can be checked
/// from any machine: <c>dotnet run --project Endbar.Preview -- &lt;output-directory&gt;</c>.
/// </summary>
internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        var output = args.Length > 0 ? args[0] : Path.Combine(Environment.CurrentDirectory, "preview");
        Directory.CreateDirectory(output);

        Environment.SetEnvironmentVariable("ENDBAR_DATA_DIR", Path.Combine(Path.GetTempPath(), "endbar-preview-data"));

        AppBuilder.Configure<PreviewApp>()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
            .UseSkia()
            .SetupWithoutStarting();

        SettingsStore.Load();
        var settings = SettingsStore.Current;
        settings.Widgets = MacWidgetRegistry.Defaults.Select(id => new WidgetInstance { Id = id }).ToList();
        settings.Size = DockSize.M;

        // Give the account readers a moment so the rendered tiles show real rows, not placeholders.
        Endbar.Core.Accounts.ClaudeUsage.I.Poll(true);
        Endbar.Core.Accounts.OpenCodeGoUsage.I.Poll(true);
        Endbar.Core.Accounts.ChatGptUsage.I.Poll(true);
        Endbar.Core.Accounts.AntigravityUsage.I.Poll(true);
        for (var i = 0; i < 40; i++)
        {
            var ready = Endbar.Core.Accounts.ClaudeUsage.I.Snapshot.FetchedAt > DateTime.MinValue
                        && Endbar.Core.Accounts.AntigravityUsage.I.Snapshot.Rows.Count > 0;
            if (ready) break;
            Thread.Sleep(150);
        }

        // Zoom a single tile at 4x for close inspection: --zoom <widget-id>
        var zoomIndex = Array.IndexOf(args, "--zoom");
        if (zoomIndex >= 0 && args.Length > zoomIndex + 1)
        {
            var id = args[zoomIndex + 1];
            var target = Path.Combine(output, $"zoom-{id}.png");
            if (!RenderZoom(id, target)) return 1;
            Console.WriteLine($"{target} ({new FileInfo(target).Length / 1024} KB)");
            return 0;
        }

        var rendered = new List<string>();
        foreach (var style in new[] { DockStyle.Black, DockStyle.Liquid, DockStyle.White, DockStyle.Midnight })
        {
            settings.Style = style;
            settings.Edge = DockEdge.Bottom;
            MacTheme.Apply(style, settings.Accent);
            var path = Path.Combine(output, $"dock-{style.ToString().ToLowerInvariant()}.png");
            if (RenderDock(path)) rendered.Add($"{path} ({new FileInfo(path).Length / 1024} KB)");
        }

        settings.Style = DockStyle.Black;
        settings.Edge = DockEdge.Left;
        MacTheme.Apply(DockStyle.Black, settings.Accent);
        var vertical = Path.Combine(output, "dock-vertical.png");
        if (RenderDock(vertical)) rendered.Add($"{vertical} ({new FileInfo(vertical).Length / 1024} KB)");

        settings.Edge = DockEdge.Bottom;
        MacTheme.Apply(DockStyle.Black, settings.Accent);
        var catalog = Path.Combine(output, "catalog.png");
        if (RenderCatalog(catalog)) rendered.Add($"{catalog} ({new FileInfo(catalog).Length / 1024} KB)");

        foreach (var (file, path) in RenderCards(output)) rendered.Add($"{path} ({new FileInfo(path).Length / 1024} KB)");

        var settingsShot = Path.Combine(output, "settings.png");
        if (RenderSettings(settingsShot)) rendered.Add($"{settingsShot} ({new FileInfo(settingsShot).Length / 1024} KB)");

        foreach (var line in rendered) Console.WriteLine(line);
        return rendered.Count == 0 ? 1 : 0;
    }

    /// <summary>Renders one widget at 4x inside a dock-shaped tile for close inspection.</summary>
    private static bool RenderZoom(string id, string path)
    {
        var settings = SettingsStore.Current;
        var widget = MacWidgetRegistry.Create(id);
        if (widget is null)
        {
            Console.Error.WriteLine($"unknown widget: {id}");
            return false;
        }

        const double scale = 4;
        var width = Math.Max(28, Math.Round(settings.TileHeight * widget.Aspect));

        var inner = new Border
        {
            Width = width,
            Height = settings.TileHeight,
            CornerRadius = new CornerRadius(8),
            Background = MacTheme.Brush("Lb.Dock"),
            Child = widget
        };
        var scaler = new Viewbox
        {
            Child = inner,
            Stretch = Stretch.Uniform,
            Width = width * scale,
            Height = settings.TileHeight * scale
        };

        var window = new Window
        {
            Width = width * scale + 40,
            Height = settings.TileHeight * scale + 40,
            CanResize = false,
            Background = MacTheme.Brush("Lb.Panel"),
            Content = new Border { Padding = new Thickness(20), Child = scaler }
        };

        window.Show();
        Dispatcher.UIThread.RunJobs();
        var frame = window.CaptureRenderedFrame();
        if (frame is null) return false;
        frame.Save(path);
        window.Close();
        Dispatcher.UIThread.RunJobs();
        return true;
    }

    /// <summary>Popover cards, split across a few sheets so nothing is shrunk to fit.</summary>
    private static IEnumerable<(string File, string Path)> RenderCards(string output)
    {
        var cards = new List<(string Id, Control Card)>();
        foreach (var (id, _, _) in MacWidgetRegistry.Catalog.OrderBy(c => c.Category).ThenBy(c => c.Name))
        {
            var widget = MacWidgetRegistry.Create(id);
            var card = widget?.CreateCard();
            if (card is not null) cards.Add((id, card));
        }

        const int perSheet = 5;
        var sheet = 1;
        for (var start = 0; start < cards.Count; start += perSheet)
        {
            var slice = cards.Skip(start).Take(perSheet).ToList();
            var path = Path.Combine(output, $"cards-{sheet}.png");

            var column = new StackPanel { Spacing = 14 };
            foreach (var (id, card) in slice)
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 14 };
                row.Children.Add(new TextBlock
                {
                    Text = id,
                    Width = 150,
                    FontSize = 11,
                    Foreground = MacTheme.Brush("Lb.Text3"),
                    VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(0, 6, 0, 0)
                });
                row.Children.Add(card);
                column.Children.Add(row);
            }

            var window = new Window
            {
                Width = 660,
                CanResize = false,
                SizeToContent = SizeToContent.Height,
                Background = new LinearGradientBrush
                {
                    StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                    EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                    GradientStops =
                    {
                        new GradientStop(Color.Parse("#2A3550"), 0),
                        new GradientStop(Color.Parse("#101522"), 1)
                    }
                },
                Content = new Border { Padding = new Thickness(18), Child = column }
            };

            window.Show();
            Dispatcher.UIThread.RunJobs();
            var frame = window.CaptureRenderedFrame();
            if (frame is not null) frame.Save(path);
            window.Close();
            Dispatcher.UIThread.RunJobs();

            yield return ($"cards-{sheet}.png", path);
            sheet++;
        }
    }

    private static bool RenderSettings(string path)
    {
        var window = MacSettingsWindow.CreateForPreview();
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var frame = window.CaptureRenderedFrame();
        window.Close();
        Dispatcher.UIThread.RunJobs();
        if (frame is null) return false;
        frame.Save(path);
        return true;
    }

    /// <summary>Every catalog widget at its natural dock size, so layout regressions show up in one image.</summary>
    private static bool RenderCatalog(string path)
    {
        var settings = SettingsStore.Current;
        var tile = settings.TileHeight;

        var rows = new StackPanel { Spacing = 10 };
        foreach (var (id, name, _) in MacWidgetRegistry.Catalog.OrderBy(c => c.Category).ThenBy(c => c.Name))
        {
            var widget = MacWidgetRegistry.Create(id);
            if (widget is null) continue;
            var width = Math.Max(28, Math.Round(tile * widget.Aspect));

            var cell = new Border
            {
                Width = width,
                Height = tile,
                CornerRadius = new CornerRadius(8),
                Background = MacTheme.Brush("Lb.Dock"),
                Child = widget
            };

            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
            row.Children.Add(new TextBlock
            {
                Text = id,
                Width = 150,
                FontSize = 11,
                Foreground = MacTheme.Brush("Lb.Text3"),
                VerticalAlignment = VerticalAlignment.Center
            });
            row.Children.Add(cell);
            rows.Children.Add(row);
        }

        var window = new Window
        {
            Width = 380,
            Height = 40 + MacWidgetRegistry.Catalog.Count() * (tile + 10),
            CanResize = false,
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.Parse("#2A3550"), 0),
                    new GradientStop(Color.Parse("#101522"), 1)
                }
            },
            Content = new Border { Padding = new Thickness(18), Child = rows }
        };

        window.Show();
        Dispatcher.UIThread.RunJobs();
        var frame = window.CaptureRenderedFrame();
        if (frame is null) return false;
        frame.Save(path);
        window.Close();
        Dispatcher.UIThread.RunJobs();
        return true;
    }

    private static bool RenderDock(string path)
    {
        var bar = new MacDockBar(null);
        bar.Rebuild();

        var width = bar.DesiredWidth;
        var height = bar.DesiredHeight;

        var window = new Window
        {
            Width = width + 120,
            Height = height + 90,
            CanResize = false,
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.Parse("#2A3550"), 0),
                    new GradientStop(Color.Parse("#101522"), 1)
                }
            },
            Content = new Border
            {
                Child = bar,
                Width = width,
                Height = height,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };

        window.Show();
        Dispatcher.UIThread.RunJobs();
        var frame = window.CaptureRenderedFrame();
        if (frame is null) return false;
        frame.Save(path);
        window.Close();
        Dispatcher.UIThread.RunJobs();
        return true;
    }
}

public sealed class PreviewApp : Application
{
    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Dark;
    }
}



