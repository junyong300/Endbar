using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Endbar.Core;
using Endbar.UI;
using Endbar.UI.Widgets;

namespace Endbar.UI;

/// <summary>
/// Headless render of the dock to a PNG. Used while matching the reference design:
///   endbar.exe --render out.png [--style black] [--size m] [--wallpaper path] [--widgets clock,cpu]
/// </summary>
public static class RenderHarness
{
    public static void Run(string[] args)
    {
        var outPath = Arg(args, "--render") ?? Path.Combine(AppContext.BaseDirectory, "render.png");
        var styleName = Arg(args, "--style") ?? "black";
        var sizeName = Arg(args, "--size") ?? "m";
        var wallpaper = Arg(args, "--wallpaper");
        var widgetList = Arg(args, "--widgets");
        var barWidthArg = Arg(args, "--width");
        var scale = double.TryParse(Arg(args, "--scale") ?? "2", out var s) ? s : 2;

        var sheet = Arg(args, "--render-sheet");
        if (sheet != null)
        {
            RenderSheet(sheet, Arg(args, "--category"), Arg(args, "--style") ?? "black", scale);
            return;
        }

        var cardId = Arg(args, "--render-card");
        if (cardId != null)
        {
            RenderCard(cardId, outPath, scale, styleName);
            return;
        }

        var settings = SettingsStore.Defaults();
        settings.Style = Enum.Parse<DockStyle>(styleName, true);
        settings.Size = sizeName.ToLowerInvariant() switch
        {
            "s" => DockSize.S,
            "l" => DockSize.L,
            _ => DockSize.M
        };
        if (widgetList != null)
            settings.Widgets = widgetList.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(spec =>
                {
                    // "id@120" renders the widget at a user-set length of 120 design px
                    var parts = spec.Trim().Split('@');
                    double? len = parts.Length > 1 && double.TryParse(parts[1], out var l) ? l : null;
                    return new WidgetInstance { Id = parts[0], Length = len, VerticalLength = len };
                }).ToList();
        SettingsStore.Load();
        SettingsStore.Current.Style = settings.Style;
        SettingsStore.Current.Size = settings.Size;
        if (widgetList != null) SettingsStore.Current.Widgets = settings.Widgets;
        if (Arg(args, "--edge") is { } edgeName) SettingsStore.Current.Edge = Enum.Parse<DockEdge>(edgeName, true);

        Theme.Apply(SettingsStore.Current);

        var bar = new DockBar(SettingsStore.Current);
        bar.ApplyStyle();
        // give widgets their data, then re-apply "id@len" lengths the way a resize would (content-fit minimum)
        foreach (var slot in bar.Slots)
        {
            try { slot.Widget.OnTick(AppRuntime.I); } catch { }
            var custom = SettingsStore.Current.IsVertical ? slot.Instance.VerticalLength : slot.Instance.Length;
            if (custom != null) slot.SetLength(custom);
        }
        if (args.Contains("--edit")) bar.SetEditing(true);
        if (wallpaper != null && settings.Style is DockStyle.Liquid or DockStyle.Ios or DockStyle.Clear) bar.SetGlassImage(LoadImage(wallpaper));

        double dockH = SettingsStore.Current.DockHeight;
        double pad = 26;
        if (SettingsStore.Current.IsVertical)
        {
            RenderVertical(bar, dockH, pad, wallpaper, outPath, scale);
            return;
        }
        double width = barWidthArg != null && double.TryParse(barWidthArg, out var bw) ? bw : 1400;
        var canvas = new Grid { Width = width, Height = dockH + pad * 2, Background = Brushes.Transparent };
        if (wallpaper != null)
        {
            canvas.Background = new ImageBrush(LoadImage(wallpaper)) { Stretch = Stretch.UniformToFill };
            canvas.Background.Opacity = 1;
        }
        bar.HorizontalAlignment = HorizontalAlignment.Center;
        bar.VerticalAlignment = VerticalAlignment.Bottom;
        bar.Margin = new Thickness(0, 0, 0, pad);
        canvas.Children.Add(bar);

        bar.Measure(new Size(double.PositiveInfinity, dockH));
        double needed = Math.Ceiling(bar.DesiredSize.Width) + pad * 2;
        if (needed > canvas.Width) { canvas.Width = needed; width = needed; }
        canvas.Measure(new Size(width, dockH + pad * 2));
        canvas.Arrange(new Rect(0, 0, width, dockH + pad * 2));
        canvas.UpdateLayout();
        if (wallpaper != null) canvas.UpdateLayout();
        // let widgets paint once
        DispatchTick(canvas);

        RenderTargetBitmap rtb = new(
            (int)Math.Round(canvas.Width * scale),
            (int)Math.Round(canvas.Height * scale),
            96 * scale, 96 * scale, PixelFormats.Pbgra32);
        rtb.Render(canvas);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(rtb));
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath))!);
        using var fs = File.Create(outPath);
        encoder.Save(fs);
        Console.WriteLine("rendered " + outPath);
        Application.Current?.Shutdown();
    }

    /// <summary>
    /// endbar --selftest-edit: drives edit mode's reorder / resize code in a real offscreen window,
    /// for a bottom and a left dock, and prints PASS / FAIL lines. Never saves settings.
    /// </summary>
    public static void SelfTestEdit()
    {
        int failures = 0;
        void Check(bool ok, string what)
        {
            Console.WriteLine((ok ? "PASS  " : "FAIL  ") + what);
            if (!ok) failures++;
        }

        foreach (var edge in new[] { DockEdge.Bottom, DockEdge.Left })
        {
            SettingsStore.Load();
            var s = SettingsStore.Current;
            s.Edge = edge;
            s.DockWidth = null;
            s.FullWidth = false;
            s.Size = DockSize.M;
            s.ShowAppIcons = false;
            s.Widgets = new[] { "weather", "claude-plan-usage", "opencode-plan-usage", "calendar", "clock" }
                .Select(id => new WidgetInstance { Id = id }).ToList();
            Theme.Apply(s);
            bool v = s.IsVertical;
            Console.WriteLine($"--- {edge} dock");

            var bar = new DockBar(s);
            var win = new Window
            {
                WindowStyle = WindowStyle.None,
                ShowInTaskbar = false,
                ShowActivated = false,
                Left = -8000,
                Top = -8000,
                SizeToContent = SizeToContent.WidthAndHeight,
                Background = Brushes.Black,
                Content = bar
            };
            win.Show();
            bar.SetEditing(true);
            win.UpdateLayout();
            string Order() => string.Join(",", bar.Slots.Select(x => x.Widget.Id));
            string Saved() => string.Join(",", s.Widgets.Select(x => x.Id));
            var parent = (UIElement)VisualTreeHelper.GetParent(bar.Slots[0]);
            Point Centre(WidgetSlot w) => w.TranslatePoint(new Point(w.ActualWidth / 2, w.ActualHeight / 2), parent);
            Point Along(Point p, double d) => v ? new Point(p.X, p.Y + d) : new Point(p.X + d, p.Y);

            Check(bar.Slots.All(x => x.Editing), "every slot is in edit mode");
            var any = bar.Slots[1];
            Check(!any.InGrip(new Point(any.ActualWidth / 2, any.ActualHeight / 2)), "centre of a widget is a move handle");
            Check(any.InGrip(v ? new Point(any.ActualWidth / 2, any.ActualHeight - 3) : new Point(any.ActualWidth - 3, any.ActualHeight / 2)),
                "trailing edge of a widget is the resize grip");

            // 1. drag the first widget just past the third one's centre
            var first = bar.Slots[0];
            var grab = new Point(first.ActualWidth / 2, first.ActualHeight / 2);
            bar.TestGesture(first, grab, Along(Centre(bar.Slots[2]), 2));
            win.UpdateLayout();
            const string moved = "claude-plan-usage,opencode-plan-usage,weather,calendar,clock";
            Check(Order() == moved, "drag reorders the dock: " + Order());
            Check(Saved() == moved, "drag reorders the saved list: " + Saved());

            // 2. drag the last widget to the front
            var last = bar.Slots[^1];
            bar.TestGesture(last, new Point(last.ActualWidth / 2, last.ActualHeight / 2), Along(Centre(bar.Slots[0]), -4));
            win.UpdateLayout();
            Check(Order().StartsWith("clock,"), "drag to the front: " + Order());

            // 3. resize claude-plan-usage by +40 dock px from its grip
            var plan = bar.Slots.First(x => x.Widget.Id == "claude-plan-usage");
            double before = plan.Length;
            var gripPt = v ? new Point(plan.ActualWidth / 2, plan.ActualHeight - 3) : new Point(plan.ActualWidth - 3, plan.ActualHeight / 2);
            var gripInParent = plan.TranslatePoint(gripPt, parent);
            bar.TestGesture(plan, gripPt, Along(gripInParent, 40));
            win.UpdateLayout();
            double expect = before + 40 / plan.Scale;
            Check(Math.Abs(plan.Length - expect) < 1.0, $"grip drag lengthens: {before:0.#} -> {plan.Length:0.#} (want {expect:0.#})");
            double? stored = v ? plan.Instance.VerticalLength : plan.Instance.Length;
            Check(stored is { } st && Math.Abs(st - plan.Length) < 0.2, $"new length stored on the widget: {stored}");
            Check(Math.Abs((v ? plan.ActualHeight : plan.ActualWidth) - plan.Length * plan.Scale) < 1.0, "slot really is that long on screen");
            Check(!(v ? plan.Instance.Length.HasValue : plan.Instance.VerticalLength.HasValue), "the other orientation's length is untouched");

            // 4. drag the grip far past the start: clamps to the minimum
            gripPt = v ? new Point(plan.ActualWidth / 2, plan.ActualHeight - 3) : new Point(plan.ActualWidth - 3, plan.ActualHeight / 2);
            gripInParent = plan.TranslatePoint(gripPt, parent);
            bar.TestGesture(plan, gripPt, Along(gripInParent, -2000));
            win.UpdateLayout();
            Check(Math.Abs(plan.Length - plan.MinLength) < 0.2, $"shrinking clamps at the minimum: {plan.Length:0.#} (min {plan.MinLength:0.#})");

            // 5. double-click on the grip = back to default
            plan.SetLength(null);
            win.UpdateLayout();
            Check(Math.Abs(plan.Length - plan.DefaultLength) < 0.01 && (v ? plan.Instance.VerticalLength : plan.Instance.Length) == null,
                "reset restores the widget's own size");

            bar.SetEditing(false);
            Check(bar.Slots.All(x => !x.Editing), "Done leaves edit mode");
            win.Close();
        }
        Console.WriteLine(failures == 0 ? "ALL PASSED" : failures + " FAILED");
        Console.Out.Flush();
        Application.Current?.Shutdown(failures);
    }

    /// <summary>Left/Right dock: the bar is a column, as tall as its content.</summary>
    private static void RenderVertical(DockBar bar, double dockW, double pad, string? wallpaper, string outPath, double scale)
    {
        var canvas = new Grid { Width = dockW + pad * 2, Background = Brushes.Transparent };
        if (wallpaper != null) canvas.Background = new ImageBrush(LoadImage(wallpaper)) { Stretch = Stretch.UniformToFill };
        bar.Width = dockW;
        bar.HorizontalAlignment = HorizontalAlignment.Left;
        bar.VerticalAlignment = VerticalAlignment.Top;
        bar.Margin = new Thickness(pad);
        canvas.Children.Add(bar);
        DispatchTick(bar);
        bar.Measure(new Size(dockW, double.PositiveInfinity));
        canvas.Height = Math.Ceiling(bar.DesiredSize.Height) + pad * 2;
        canvas.Measure(new Size(canvas.Width, canvas.Height));
        canvas.Arrange(new Rect(0, 0, canvas.Width, canvas.Height));
        canvas.UpdateLayout();
        DispatchTick(canvas);
        var rtb = new RenderTargetBitmap((int)Math.Round(canvas.Width * scale), (int)Math.Round(canvas.Height * scale),
            96 * scale, 96 * scale, PixelFormats.Pbgra32);
        rtb.Render(canvas);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(rtb));
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath))!);
        using var fs = File.Create(outPath);
        encoder.Save(fs);
        Console.WriteLine("rendered " + outPath);
        Application.Current?.Shutdown();
    }

    /// <summary>Contact sheet of every registered widget (or one category), for visual QA.</summary>
    private static void RenderSheet(string outPath, string? category, string styleName, double scale)
    {
        SettingsStore.Load();
        SettingsStore.Current.Style = Enum.Parse<DockStyle>(styleName, true);
        Theme.Apply(SettingsStore.Current);
        Console.WriteLine("[sheet] registry"); Console.Out.Flush();
        var metas = UI.Widgets.WidgetCatalog.Registry.All
            .Where(m => category == null || m.Category == category)
            .OrderBy(m => m.Category).ThenBy(m => m.Id).ToList();
        Console.WriteLine("[sheet] metas=" + metas.Count); Console.Out.Flush();
        const double tileH = 44;
        const int cols = 5;
        double cellW = 420, cellH = 190;
        var grid = new System.Windows.Controls.WrapPanel
        {
            Width = cols * cellW + 20,
            Background = new SolidColorBrush(Color.FromRgb(0x0B, 0x0B, 0x0C))
        };
        foreach (var meta in metas)
        {
            Console.WriteLine("[sheet] " + meta.Id); Console.Out.Flush();
            var widget = UI.Widgets.WidgetCatalog.Registry.Create(meta.Id);
            if (widget == null) continue;
            widget.Configure(new Dictionary<string, string>());
            try { widget.OnTick(AppRuntime.I); } catch { }
            var designH = tileH;
            var designW = meta.Aspect * designH;
            var box = new Viewbox
            {
                Child = new Border
                {
                    Width = designW,
                    Height = designH,
                    CornerRadius = new CornerRadius(widget.Radius),
                    Background = widget.Chrome ? Theme.Brush("Lb.Card") : null,
                    BorderBrush = Theme.Brush("Lb.Line"),
                    BorderThickness = new Thickness(widget.Chrome ? 0.8 : 0),
                    Child = widget
                },
                Stretch = Stretch.Uniform,
                Height = 110,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            var stack = new StackPanel { Margin = new Thickness(6), VerticalAlignment = VerticalAlignment.Center };
            stack.Children.Add(box);
            stack.Children.Add(new TextBlock
            {
                Text = $"{meta.Id}  ·  {meta.Aspect:0.00}",
                Foreground = new SolidColorBrush(Color.FromRgb(0x7F, 0xD1, 0xFF)),
                FontSize = 12,
                Margin = new Thickness(0, 8, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Center
            });
            grid.Children.Add(new Border
            {
                Width = cellW,
                Height = cellH,
                Background = new SolidColorBrush(Color.FromRgb(0x16, 0x16, 0x18)),
                CornerRadius = new CornerRadius(12),
                Margin = new Thickness(5),
                Child = stack
            });
        }
        grid.Measure(new Size(grid.Width, double.PositiveInfinity));
        grid.Arrange(new Rect(0, 0, grid.Width, grid.DesiredSize.Height));
        grid.UpdateLayout();
        var rtb = new RenderTargetBitmap((int)(grid.Width * scale), (int)(grid.DesiredSize.Height * scale),
            96 * scale, 96 * scale, PixelFormats.Pbgra32);
        rtb.Render(grid);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(rtb));
        using var fs = File.Create(outPath);
        enc.Save(fs);
        Console.WriteLine($"rendered sheet {outPath} ({metas.Count} widgets)");
        Application.Current?.Shutdown();
    }

    private static void RenderCard(string id, string outPath, double scale, string styleName)
    {
        SettingsStore.Load();
        SettingsStore.Current.Style = Enum.Parse<DockStyle>(styleName, true);
        Theme.Apply(SettingsStore.Current);
        var widget = Widgets.WidgetCatalog.Registry.Create(id);
        var card = widget?.CreateCard();
        if (card == null)
        {
            Console.WriteLine("no card for " + id);
            return;
        }
        widget!.OnTick(AppRuntime.I);
        double width = widget.CardWidth;
        var host = new Border
        {
            Width = width,
            CornerRadius = new CornerRadius(16),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(0),
            Child = card
        };
        host.SetResourceReference(Border.BackgroundProperty, "Lb.Panel");
        host.SetResourceReference(Border.BorderBrushProperty, "Lb.DockBorder");
        var canvas = new Grid { Width = width + 24, Height = 200, Background = Brushes.Transparent };
        canvas.Children.Add(host);
        card.Measure(new Size(width, double.PositiveInfinity));
        canvas.Height = Math.Ceiling(card.DesiredSize.Height) + 24;
        canvas.Measure(new Size(canvas.Width, canvas.Height));
        canvas.Arrange(new Rect(0, 0, canvas.Width, canvas.Height));
        canvas.UpdateLayout();
        RenderTargetBitmap rtb = new((int)Math.Round(canvas.Width * scale), (int)Math.Round(canvas.Height * scale),
            96 * scale, 96 * scale, PixelFormats.Pbgra32);
        rtb.Render(canvas);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(rtb));
        using var fs = File.Create(outPath);
        enc.Save(fs);
        Console.WriteLine("rendered card " + outPath);
        Application.Current?.Shutdown();
    }

    private static void DispatchTick(FrameworkElement root)
    {
        try
        {
            var rt = AppRuntime.I;
            foreach (var child in FindWidgets(root)) child.OnTick(rt);
        }
        catch { }
        root.UpdateLayout();
    }

    private static IEnumerable<Widgets.WidgetBase> FindWidgets(DependencyObject root)
    {
        int count = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is Widgets.WidgetBase wb) yield return wb;
            foreach (var nested in FindWidgets(child)) yield return nested;
        }
    }

    public static BitmapSource? LoadImage(string path)
    {
        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.UriSource = new Uri(Path.GetFullPath(path));
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch { return null; }
    }

    private static string? Arg(string[] args, string name)
    {
        int idx = Array.IndexOf(args, name);
        if (idx < 0 || idx + 1 >= args.Length) return null;
        return args[idx + 1];
    }
}








