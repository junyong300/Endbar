using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform;
using Avalonia.Themes.Fluent;
using Endbar.Core;

namespace Endbar.Mac;

public sealed class MacApp : Application
{
    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        // Dark variant so text boxes, combo boxes and sliders match the dock surface.
        RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Dark;

        var fresh = !File.Exists(Path.Combine(AppPaths.DataDir, "settings.json"));
        SettingsStore.Load();
        if (fresh)
        {
            // First launch on this Mac: start with the widgets the macOS build ships.
            SettingsStore.Current.Widgets = MacWidgetRegistry.Defaults
                .Select(id => new WidgetInstance { Id = id })
                .ToList();
            SettingsStore.Current.ShowAppIcons = false;
            SettingsStore.Save();
        }

        var settings = SettingsStore.Current;
        MacTheme.Apply(settings.Style, settings.Accent);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // The dock is an accessory surface: quitting is explicit from the menu bar.
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            var dock = new DockWindow();
            desktop.MainWindow = dock;
            dock.Show();
            MacTray.Install();

            // Check for a newer build shortly after launch; prompt when one exists,
            // otherwise show this version's notes once.
            var timer = new Avalonia.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                var updates = Endbar.Core.Updates.UpdateService.I;
                updates.Check();
                var wait = new Avalonia.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
                var attempts = 0;
                wait.Tick += (_, _) =>
                {
                    attempts++;
                    if (updates.State == Endbar.Core.Updates.UpdateState.Checking && attempts < 40) return;
                    wait.Stop();
                    if (updates.State == Endbar.Core.Updates.UpdateState.Available)
                        MacUpdateWindow.ShowSingleton();
                    else if (updates.NotesForCurrentVersion() is { Notes.Count: > 0 })
                    {
                        MacUpdateWindow.ShowSingleton();
                        updates.MarkCurrentVersionSeen();
                    }
                };
                wait.Start();
            };
            timer.Start();
        }

        base.OnFrameworkInitializationCompleted();
    }
}

/// <summary>Menu-bar item: settings, auto-hide and quit.</summary>
public static class MacTray
{
    private static TrayIcon? _tray;

    public static void Install()
    {
        if (_tray is not null) return;

        _tray = new TrayIcon
        {
            ToolTipText = "Endbar",
            IsVisible = true,
            Icon = LoadIcon()
        };

        var menu = new NativeMenu();
        menu.Add(Item("Settings…", () => MacSettingsWindow.ShowSingleton()));
        menu.Add(Item("Check for updates…", () => MacUpdateWindow.ShowSingleton()));
        menu.Add(Item("Toggle auto-hide", () =>
        {
            var s = SettingsStore.Current;
            s.AutoHide = !s.AutoHide;
            MacRuntime.I.NotifySettingsChanged();
        }));
        menu.Add(Item("Refresh widgets", () =>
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
            MacAppearanceService.I.Poll();
            MacCalendarService.I.Refresh(true);
        }));
        menu.Add(Item("Reveal settings file", () =>
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("open",
                    Path.Combine(AppPaths.DataDir, "settings.json")) { UseShellExecute = false });
            }
            catch { }
        }));
        menu.Add(new NativeMenuItemSeparator());
        menu.Add(Item("Quit Endbar", Quit));
        _tray.Menu = menu;
        _tray.Clicked += (_, _) => MacSettingsWindow.ShowSingleton();
    }

    private static NativeMenuItem Item(string header, Action action)
    {
        var item = new NativeMenuItem(header);
        item.Click += (_, _) => action();
        return item;
    }

    private static WindowIcon LoadIcon()
    {
        try
        {
            return new WindowIcon(AssetLoader.Open(new Uri("avares://endbar/Assets/logo-32.png")));
        }
        catch
        {
            return new WindowIcon(new Avalonia.Media.Imaging.RenderTargetBitmap(new PixelSize(16, 16)));
        }
    }

    public static void Quit()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.Shutdown();
        }
    }
}


