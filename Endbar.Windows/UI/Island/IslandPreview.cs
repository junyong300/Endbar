using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Endbar.Core;
using Endbar.Core.Island;
using Endbar.UI.Widgets;

namespace Endbar.UI.Island;

/// <summary>
/// Headless render of the island for visual QA (no window, no focus needed):
///   endbar.exe --island-preview out\dir [--style black] [--scale 2]
/// Writes one PNG per state: collapsed, home, ai, music, focus, clipboard, notes, calendar,
/// shelf, system, apps, toast, hud.
/// </summary>
public static class IslandPreview
{
    public static void Run(string[] args)
    {
        var outDir = Arg(args, "--island-preview") ?? Path.Combine(AppContext.BaseDirectory, "island-preview");
        var styleName = Arg(args, "--style") ?? "black";
        double scale = double.TryParse(Arg(args, "--scale") ?? "2", out var s) ? s : 2;
        Directory.CreateDirectory(outDir);

        SettingsStore.Load();
        SettingsStore.Current.Style = Enum.Parse<DockStyle>(styleName, true);
        Theme.Apply(SettingsStore.Current);

        const double hostW = 700, hostH = 470;

        void Render(string name, Action<IslandShell> setup, int frames = 90)
        {
            var host = new Grid
            {
                Width = hostW,
                Height = hostH,
                Background = Wallpaper()
            };
            var shell = new IslandShell { Margin = new Thickness(IslandMetrics.Pad) };
            host.Children.Add(shell);
            host.Measure(new Size(hostW, hostH));
            host.Arrange(new Rect(0, 0, hostW, hostH));
            host.UpdateLayout();

            setup(shell);
            for (int i = 0; i < frames; i++)
            {
                shell.Step(1.0 / 60.0);
                IslandAnimationHub.Pump(1.0 / 60.0);
            }
            shell.Tick();
            host.UpdateLayout();
            for (int i = 0; i < 20; i++)
            {
                shell.Step(1.0 / 60.0);
                IslandAnimationHub.Pump(1.0 / 60.0);
            }
            // let one-shot DispatcherTimers (the delta chip pop) run before the capture
            PumpDispatcher(420);
            host.UpdateLayout();
            IslandAnimationHub.Pump(1.0 / 60.0);

            var rtb = new RenderTargetBitmap((int)Math.Round(hostW * scale), (int)Math.Round(hostH * scale),
                96 * scale, 96 * scale, PixelFormats.Pbgra32);
            rtb.Render(host);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(rtb));
            var path = Path.Combine(outDir, name + ".png");
            using var stream = File.Create(path);
            encoder.Save(stream);
            var size = shell.CurrentSize;
            Console.WriteLine("rendered " + path + $"  [{size.Width:0}x{size.Height:0} preferred={shell.PreferredHeightOfActive:0}]");
            Console.Out.Flush();
        }

        Render("collapsed", _ => { });
        foreach (var page in new[] { "home", "ai", "music", "focus", "clipboard", "notes", "calendar", "shelf", "system", "apps", "more" })
            Render(page, shell => { shell.Expand(); shell.ShowPage(page); }, 110);

        Render("toast", shell =>
        {
            var reading = new UsageReading
            {
                Key = "claude/5h",
                Provider = "Claude",
                Brand = "claude",
                Window = "5h",
                Consumed = 3,
                Reset = "4h 12m",
                ValueText = "3% used",
                Shape = new[] { 0.06, 0.15, 0.27, 0.38, 0.50, 0.60, 0.69, 0.77, 0.84, 0.89, 0.94, 0.97, 0.99, 1.0 }
            };
            shell.ShowUsageDrop(new UsageDrop
            {
                Reading = reading,
                FromConsumed = 62,
                ToConsumed = 3,
                FromDisplay = 62,
                ToDisplay = 3,
                Reset = true
            });
        }, 110);

        Render("hud", shell => shell.ShowHud(HudKind.Volume, 68), 60);

        // Filmstrip of the drop card arriving and leaving, one frame every 50 ms at 60 Hz, so the
        // transition back to the pill can be checked for snaps, clipping and leftover cards.
        {
            var host = new Grid { Width = hostW, Height = 200, Background = Wallpaper() };
            var shell = new IslandShell { Margin = new Thickness(IslandMetrics.Pad) };
            host.Children.Add(shell);
            host.Measure(new Size(hostW, 200));
            host.Arrange(new Rect(0, 0, hostW, 200));
            host.UpdateLayout();
            var shots = new List<BitmapSource>();
            void Advance(int frames)
            {
                for (int i = 0; i < frames; i++) IslandAnimationHub.Pump(1.0 / 60.0);
                host.UpdateLayout();
            }
            void Shot()
            {
                var rtb = new RenderTargetBitmap((int)hostW, 200, 96, 96, PixelFormats.Pbgra32);
                rtb.Render(host);
                shots.Add(rtb);
            }
            Advance(30);
            shell.ShowUsageDrop(new UsageDrop
            {
                Reading = new UsageReading { Key = "claude/5h", Provider = "Claude", Brand = "claude", Window = "5h", Consumed = 41, Reset = "2h 3m", ValueText = "41% used", Shape = new[] { 0.2, 0.5, 0.8, 1.0 } },
                FromConsumed = 12, ToConsumed = 41, FromDisplay = 88, ToDisplay = 59
            });
            for (int i = 0; i < 8; i++) { Advance(3); Shot(); }
            Advance(40);
            shell.DismissToast();
            for (int i = 0; i < 10; i++) { Advance(3); Shot(); }
            Advance(60);
            Shot();

            int cols = 2, rows = (shots.Count + cols - 1) / cols;
            var sheet = new DrawingVisual();
            using (var dc = sheet.RenderOpen())
                for (int i = 0; i < shots.Count; i++)
                    dc.DrawImage(shots[i], new Rect((i % cols) * hostW, (i / cols) * 200, hostW, 200));
            var all = new RenderTargetBitmap((int)(hostW * cols), 200 * rows, 96, 96, PixelFormats.Pbgra32);
            all.Render(sheet);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(all));
            var film = Path.Combine(outDir, "toast-film.png");
            using (var stream = File.Create(film)) enc.Save(stream);
            Console.WriteLine("rendered " + film + "  cards left=" + shell.ToastCardCount + " ticks=" + IslandAnimationHub.Count);
        }

        Application.Current?.Shutdown();
    }

    private static void PumpDispatcher(int milliseconds)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(milliseconds) };
        timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }

    private static Brush Wallpaper()
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1)
        };
        brush.GradientStops.Add(new GradientStop(Color.FromRgb(0x18, 0x1C, 0x2B), 0));
        brush.GradientStops.Add(new GradientStop(Color.FromRgb(0x2A, 0x1F, 0x3A), 0.5));
        brush.GradientStops.Add(new GradientStop(Color.FromRgb(0x0E, 0x14, 0x1F), 1));
        return brush;
    }

    private static string? Arg(string[] args, string name)
    {
        int idx = Array.IndexOf(args, name);
        if (idx < 0 || idx + 1 >= args.Length) return null;
        return args[idx + 1];
    }
}
