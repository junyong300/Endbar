using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Endbar.Core;
using Endbar.Core.Native;
using Endbar.UI;
using Endbar.UI.Island;
using Endbar.UI.Widgets;
using WF = System.Windows.Forms;

namespace Endbar;

public partial class App : Application
{
    private static readonly string CrashLog = Path.Combine(
        Endbar.Core.AppPaths.DataDir, "crash.log");

    static App()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log("AppDomain: " + e.ExceptionObject);
        AppDomain.CurrentDomain.FirstChanceException += (_, e) => { };
    }

    public static void Log(string message)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CrashLog)!);
            File.AppendAllText(CrashLog, DateTime.Now.ToString("O") + "  " + message + Environment.NewLine);
        }
        catch { }
    }
    private DockWindow? _dock;
    private UI.CompositionIsland.CompositionIslandHost? _gpuIsland;
    private IslandHost? _island;
    private WF.NotifyIcon? _tray;


    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Log("OnStartup begin");

        // One dock per user: a second launch wakes the running instance instead of adding
        // another dock (and another tray icon) on top of it.
        if (!e.Args.Any(a => a.StartsWith("--", StringComparison.Ordinal)))
        {
            if (!SingleInstance.TryClaim())
            {
                Log("another instance is running - asking it to show the dock");
                SingleInstance.ActivateRunning();
                Shutdown();
                return;
            }
        }

        // GPU (DirectX) rendering for the whole process; tier 2 = full hardware acceleration
        System.Windows.Media.RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.Default;
        Log("render tier=" + (System.Windows.Media.RenderCapability.Tier >> 16));
        DispatcherUnhandledException += (_, ex) =>
        {
            Log("Dispatcher: " + ex.Exception);
            ex.Handled = true;
        };

        try
        {
        if (e.Args.Contains("--usage-dump"))
        {
            try
            {
                Core.Accounts.ClaudeUsage.I.Poll(true);
                Core.Accounts.OpenCodeGoUsage.I.Poll(true);
                Core.Accounts.ChatGptUsage.I.Poll(true);
                var frame = new System.Windows.Threading.DispatcherFrame();
                var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(12) };
                timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
                timer.Start();
                System.Windows.Threading.Dispatcher.PushFrame(frame);
                var c1 = Core.Accounts.ClaudeUsage.I.Snapshot;
                var o1 = Core.Accounts.OpenCodeGoUsage.I.Snapshot;
                var text = "CLAUDE ok=" + c1.Ok + " src=" + c1.Source + " plan=" + c1.Plan + " account=" + c1.Account +
                           " keyFound=" + (Core.Accounts.OpenCodeGoUsage.I.ResolveKey() != null) + " sessIn=" + c1.SessionInput + " sessOut=" + c1.SessionOutput + " sessRead=" + c1.SessionCacheRead + " sessionTok=" + c1.SessionTokens + " weekTok=" + c1.WeekTokens + " sess%=" + c1.SessionPercent.ToString("0") +
                           " week%=" + c1.WeeklyPercent.ToString("0") + " top=" + c1.TopModel + " sessReset=" + c1.SessionReset +
                           " weekReset=" + c1.WeeklyReset + "\nOPENCODE ok=" + o1.Ok + " rolling%=" + o1.RollingPercent +
                           " reset=" + o1.RollingReset + " weekly%=" + o1.WeeklyPercent + " reset=" + o1.WeeklyReset +
                           " monthly%=" + o1.MonthlyPercent + " err=" + o1.Error;
                var g1 = Core.Accounts.ChatGptUsage.I.Snapshot;
                text += "\nCHATGPT ok=" + g1.Ok + " plan=" + g1.Plan + " signIn=" + (Core.Accounts.ChatGptUsage.I.ResolveAuth() != null) +
                        " primary%=" + g1.PrimaryPercent + " window=" + g1.PrimaryWindowSeconds + "s reset=" + g1.PrimaryReset +
                        " secondary%=" + g1.SecondaryPercent + " window=" + g1.SecondaryWindowSeconds + "s reset=" + g1.SecondaryReset +
                        " err=" + g1.Error;
                Console.WriteLine(text); Console.Out.Flush();

            }
            catch (Exception ex) { Console.WriteLine("dump failed: " + ex); }
            Shutdown();
            return;
        }
        if (e.Args.Contains("--selftest-edit"))
        {
            RenderHarness.SelfTestEdit();
            return;
        }
        if (e.Args.Contains("--render"))
        {
            RenderHarness.Run(e.Args);
            return;
        }
        if (e.Args.Contains("--island-animtest"))
        {
            SettingsStore.Load();
            Theme.Apply(SettingsStore.Current);
            var host = IslandHost.Start();
            MainWindow = host.Window;
            Dispatcher.BeginInvoke(new Action(() => RunAnimTest(host)), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            return;
        }
        if (e.Args.Contains("--island-preview"))
        {
            IslandPreview.Run(e.Args);
            return;
        }

        SettingsStore.Load();
        // --island / --dock let a shortcut or a test force a shell without saving the choice.
        if (e.Args.Contains("--island")) SettingsStore.Current.Shell = ShellMode.Island;
        if (e.Args.Contains("--dock")) SettingsStore.Current.Shell = ShellMode.Dock;
        Log("settings loaded: style=" + SettingsStore.Current.Style + " shell=" + SettingsStore.Current.Shell);
        Theme.Apply(SettingsStore.Current);
        Log("theme applied");
        AppsService.I.Scan(force: true);

        if (e.Args.Contains("--island-gpu"))
        {
            try
            {
                ShutdownMode = ShutdownMode.OnExplicitShutdown;
                _gpuIsland = new UI.CompositionIsland.CompositionIslandHost();
                Log("gpu island started");
            }
            catch (Exception ex)
            {
                Log("gpu island failed: " + ex);
            }
            return;
        }
        if (SettingsStore.Current.Shell == ShellMode.Island)
        {
            _island = IslandHost.Start();
            MainWindow = _island.Window;
            if (e.Args.Contains("--island-fake-drop"))
            {
                var drop = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
                drop.Tick += (_, _) =>
                {
                    drop.Stop();
                    try { _island!.ShowDemoDrop(); } catch (Exception ex) { Log("demo drop threw: " + ex); }
                };
                drop.Start();
            }
            if (e.Args.Contains("--island-expanded"))
                Dispatcher.BeginInvoke(new Action(() => _island.Shell.Expand()), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            Log("island shown at " + _island.Window.Left + "," + _island.Window.Top);
        }
        else
        {
            _dock = new DockWindow();
            Log("dock window created");
            MainWindow = _dock;
            _dock.Show();
            Log("dock shown: " + _dock.Left + "," + _dock.Top + " " + _dock.Width + "x" + _dock.Height);
        }
        Dispatcher.BeginInvoke(new Action(() =>
        {
            try { AppsService.I.ReloadIcons(); } catch { }
        }), System.Windows.Threading.DispatcherPriority.Background);

        // A second launch asks this instance to come forward instead of starting a second dock.
        SingleInstance.ActivationRequested += () => Dispatcher.BeginInvoke(new Action(() =>
        {
            try
            {
                if (_island != null)
                {
                    _island.Window.Show();
                    _island.Window.PositionWindow();
                    _island.Shell.Expand();
                    return;
                }
                if (_dock is null) return;
                _dock.ApplyGeometry();
                _dock.Show();
                _dock.Activate();
            }
            catch (Exception ex) { Log("activate: " + ex); }
        }));

        AppCommands.PickerAction = () => PickerWindow.ShowSingleton();
        AppCommands.SettingsAction = () => SettingsWindow.ShowSingleton();
        AppCommands.QuitAction = QuitApp;
        AppCommands.RefreshAction = () =>
        {
            SettingsStore.Save();
            if (_island != null)
            {
                if (_island.NeedsNewWindow)
                {
                    _island = IslandHost.Start();
                    MainWindow = _island.Window;
                }
                _island.Refresh();
                return;
            }
            _dock?.ApplyGeometry();
            _dock?.Bar.ApplyStyle();
            _dock?.RefreshAutoHide();
        };
        AppCommands.RebuildDockAction = () =>
        {
            SettingsStore.Save();
            _dock?.Bar.Build();
            _dock?.ApplyGeometry();
            _dock?.Bar.ApplyStyle();
        };
        AppCommands.SwitchShellAction = SwitchShell;

        // watchers are started by DockWindow on load
        CreateTray();
        Log("tray created - startup complete");

        // Update check runs after the dock settles: prompt when a newer build exists, otherwise
        // show the notes for this version once.
        Dispatcher.BeginInvoke(new Action(async () =>
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(4));
                var updates = Core.Updates.UpdateService.I;
                updates.Check();
                for (var i = 0; i < 40 && updates.State is Core.Updates.UpdateState.Checking; i++)
                    await Task.Delay(250);

                if (updates.State is Core.Updates.UpdateState.Available)
                {
                    UI.UpdateWindow.ShowSingleton();
                }
                else if (updates.NotesForCurrentVersion() is { Notes.Count: > 0 } release)
                {
                    UI.UpdateWindow.ShowSingleton();
                    updates.MarkCurrentVersionSeen();
                    Log("what's new shown for " + release.Version);
                }
            }
            catch (Exception ex) { Log("update check failed: " + ex.Message); }
        }), System.Windows.Threading.DispatcherPriority.Background);


        // first run: walk through the account logins + calendar choice
        if ((!SettingsStore.Current.SetupDone || e.Args.Contains("--setup")) && !e.Args.Contains("--no-setup"))
            Dispatcher.BeginInvoke(new Action(() =>
            {
                try { SetupWindow.ShowSingleton(); } catch (Exception ex) { Log("setup: " + ex); }
            }), System.Windows.Threading.DispatcherPriority.ApplicationIdle);

        if (Environment.GetEnvironmentVariable("LB_OPEN_PICKER") == "1")
            Dispatcher.BeginInvoke(new Action(() => { try { PickerWindow.ShowSingleton(); } catch (Exception ex) { Log("picker: " + ex); } }), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        if (Environment.GetEnvironmentVariable("LB_OPEN_SETTINGS") == "1")
            Dispatcher.BeginInvoke(new Action(() => { try { SettingsWindow.ShowSingleton(); } catch (Exception ex) { Log("settings: " + ex); } }), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        if (Environment.GetEnvironmentVariable("LB_OPEN_CARD") is { Length: > 0 } cardId)
            Dispatcher.BeginInvoke(new Action(() =>
            {
                try
                {
                    var slot = _dock?.Bar.Slots.FirstOrDefault(s => s.Widget.Id == cardId);
                    if (slot != null) UI.PanelHost.OpenFor(slot);
                    else Log("no slot for card " + cardId);
                }
                catch (Exception ex) { Log("card: " + ex); }
            }), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        }
        catch (Exception ex)
        {
            Log("Startup: " + ex);
            throw;
        }
    }

    /// <summary>--island-animtest: drive expand/collapse cycles in-process and quit, so frame
    /// timings can be collected without touching the mouse or the hotkeys.</summary>
    private void RunAnimTest(IslandHost host)
    {
        int step = 0;
        var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1100) };
        timer.Tick += (_, _) =>
        {
            if (step++ >= 8)
            {
                timer.Stop();
                var log = Path.Combine(Core.AppPaths.DataDir, "anim.log");
                try { Log("animtest done: " + (File.Exists(log) ? File.ReadAllText(log).Trim().Split(Environment.NewLine).Length + " samples" : "no samples")); } catch { }
                Shutdown();
                return;
            }
            if (host.Shell.Mode == Endbar.UI.Island.IslandMode.Expanded) host.Shell.Collapse();
            else host.Shell.Expand();
        };
        timer.Start();
    }

    private void StartWatchers()
    {
        // fullscreen / power watching lives in DockWindow
    }
    private void CreateTray()
    {
        try
        {
            _tray = new WF.NotifyIcon
            {
                Text = "Endbar",
                Visible = true,
                Icon = LoadTrayIcon()
            };
            var menu = new WF.ContextMenuStrip();
            menu.Items.Add("Show island", null, (_, _) => Dispatcher.BeginInvoke(new Action(() =>
            {
                if (_island != null) { _island.Window.Show(); _island.Window.PositionWindow(); _island.Shell.Expand(); }
            })));
            menu.Items.Add("Command palette (Ctrl+Alt+K)", null, (_, _) => Dispatcher.BeginInvoke(new Action(() => QuickPalette.ShowSingleton())));
            menu.Items.Add(new WF.ToolStripSeparator());
            menu.Items.Add(SwitchShellLabel(), null, (_, _) => Dispatcher.BeginInvoke(new Action(SwitchShell)));
            menu.Items.Add("Widgets…", null, (_, _) => PickerWindow.ShowSingleton());
            menu.Items.Add("Settings…", null, (_, _) => SettingsWindow.ShowSingleton());
            menu.Items.Add("Set up accounts…", null, (_, _) => SetupWindow.ShowSingleton());
            menu.Items.Add("Unlock widgets (move && resize)", null, (_, _) =>
            {
                if (_dock != null) _dock.Bar.SetEditing(!_dock.Bar.Editing);
            });
            menu.Items.Add(new WF.ToolStripSeparator());
            menu.Items.Add("Quit Endbar", null, (_, _) => QuitApp());
            _tray.ContextMenuStrip = menu;
            _tray.DoubleClick += (_, _) => Dispatcher.BeginInvoke(new Action(() =>
            {
                if (_island != null) { _island.Window.Show(); _island.Shell.Expand(); }
                else _dock?.Activate();
            }));
        }
        catch { }
    }

    private static string SwitchShellLabel() =>
        SettingsStore.Current.Shell == ShellMode.Island ? "Switch to the dock bar" : "Switch to the island";

    /// <summary>Swap between the island and the classic dock without restarting.</summary>
    private void SwitchShell()
    {
        try
        {
            var next = SettingsStore.Current.Shell == ShellMode.Island ? ShellMode.Dock : ShellMode.Island;
            SettingsStore.Current.Shell = next;
            SettingsStore.Save();

            if (_island != null) { _island.Dispose(); _island = null; }
            if (_dock != null) { try { _dock.Close(); } catch { } _dock = null; }

            if (next == ShellMode.Island)
            {
                _island = IslandHost.Start();
                MainWindow = _island.Window;
            }
            else
            {
                _dock = new DockWindow();
                MainWindow = _dock;
                _dock.Show();
            }

            if (_tray?.ContextMenuStrip?.Items.Count > 2)
                _tray.ContextMenuStrip.Items[2].Text = SwitchShellLabel();
            App.Log("shell switched to " + next);
        }
        catch (Exception ex) { Log("switch shell: " + ex); }
    }

    private static System.Drawing.Icon LoadTrayIcon()
    {
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "resources", "logo-32.png");
            if (File.Exists(path))
            {
                using var bmp = new System.Drawing.Bitmap(path);
                return System.Drawing.Icon.FromHandle(bmp.GetHicon());
            }
        }
        catch { }
        return System.Drawing.SystemIcons.Application;
    }

    public void QuitApp()
    {
        try
        {
            if (SettingsStore.Current.Taskbar != TaskbarMode.Off) Win32.ShowTaskbar();
            _island?.Dispose();
            _tray?.Dispose();
        }
        catch { }
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            if (SettingsStore.Current.Taskbar != TaskbarMode.Off) Win32.ShowTaskbar();
            _island?.Dispose();
            _tray?.Dispose();
        }
        catch { }
        base.OnExit(e);
    }
}












