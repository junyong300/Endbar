using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Path = System.IO.Path;
using System.Windows.Threading;
using Endbar.Core;
using Endbar.Core.Accounts;
using Endbar.UI.Windows;

namespace Endbar.UI;

/// <summary>
/// First-run setup: sign in to the services Endbar reads (Claude, OpenCode Go, Antigravity,
/// ChatGPT) and choose which Google calendars to sync. Reopen it any time from the tray menu.
/// </summary>
public sealed class SetupWindow : LbWindow
{
    private static SetupWindow? _i;

    private sealed class Step
    {
        public Ellipse Dot = null!;
        public TextBlock Status = null!;
        public Func<(bool Ok, string Text)> Check = null!;
        public bool LastOk;
    }

    private readonly List<Step> _steps = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(2) };
    private StackPanel _calendarList = null!;

    private static readonly string Home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    private static readonly string[] CalColors = { "#0A84FF", "#30D158", "#FF9F0A", "#BF5AF2", "#FF453A", "#64D2FF" };

    public static void ShowSingleton()
    {
        try
        {
            if (_i != null) { _i.Present(true); return; }
            _i = new SetupWindow();
            _i.Closed += (_, _) => _i = null;
            _i.Present(true);
        }
        catch (Exception ex) { App.Log("setup: " + ex); }
    }

    private SetupWindow() : base("Set up Endbar", 640, 700, reserveDock: true)
    {
        ShowInTaskbar = true;   // so it can be found again after launching other windows
        Build();
        _timer.Tick += (_, _) => RefreshStatuses();
        _timer.Start();
        Closed += (_, _) =>
        {
            _timer.Stop();
            MarkDone();
        };
        RefreshStatuses();
    }

    // ------------------------------------------------------------------ layout

    private void Build()
    {
        var stack = new StackPanel { Margin = new Thickness(22, 6, 22, 20) };
        stack.Children.Add(Lb.PageHeader("Connect your accounts",
            "Endbar reads usage and calendars so the widgets show your real numbers. " +
            "Everything stays on this PC. You can skip any step and come back from the tray icon."));

        stack.Children.Add(Gap());
        stack.Children.Add(ClaudeStep());
        stack.Children.Add(Gap());
        stack.Children.Add(OpenCodeStep());
        stack.Children.Add(Gap());
        stack.Children.Add(AntigravityStep());
        stack.Children.Add(Gap());
        stack.Children.Add(ChatGptStep());
        stack.Children.Add(Gap());
        stack.Children.Add(GoogleStep());

        var done = Lb.AccentButton("Done", () => Close());
        var skip = Lb.Link("Skip for now", () => Close());
        var footer = Lb.H(18, done, skip);
        footer.Margin = new Thickness(2, 20, 0, 0);
        stack.Children.Add(footer);

        SetContent(new ScrollViewer
        {
            Content = stack,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Focusable = false
        });
    }

    private static FrameworkElement Gap() => new Border { Height = 10 };

    /// <summary>Card with a title, live status chip and the step's controls.</summary>
    private Border Card(int number, string title, Func<(bool Ok, string Text)> check, params UIElement[] body)
    {
        var step = new Step { Check = check };
        step.Dot = new Ellipse { Width = 8, Height = 8, VerticalAlignment = VerticalAlignment.Center, Fill = Lb.B("Lb.Text3") };
        step.Status = Lb.Text("", 11.5, Lb.Txt2);
        step.Status.MaxWidth = 275;
        step.Status.TextTrimming = TextTrimming.CharacterEllipsis;
        _steps.Add(step);

        var head = new Grid();
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var num = Lb.Text(number + ".", 14, Lb.Txt3, FontWeights.SemiBold);
        num.Margin = new Thickness(0, 0, 8, 0);
        var name = Lb.Text(title, 14, Lb.Txt, FontWeights.SemiBold);
        Grid.SetColumn(name, 1);
        var chip = Lb.H(6, step.Dot, step.Status);
        Grid.SetColumn(chip, 2);
        head.Children.Add(num);
        head.Children.Add(name);
        head.Children.Add(chip);

        var content = new StackPanel();
        content.Children.Add(head);
        foreach (var el in body)
        {
            if (el is FrameworkElement fe) fe.Margin = new Thickness(fe.Margin.Left, fe.Margin.Top + 9, fe.Margin.Right, fe.Margin.Bottom);
            content.Children.Add(el);
        }
        return Lb.Card(content, 12, new Thickness(16, 14, 16, 16));
    }

    // ------------------------------------------------------------------ 1. Claude

    private Border ClaudeStep()
    {
        static (bool, string) Check()
        {
            bool creds = File.Exists(Path.Combine(Home, ".claude", ".credentials.json"));
            var snap = ClaudeUsage.I.Snapshot;
            if (snap.Ok) return (true, "Signed in" + (string.IsNullOrWhiteSpace(snap.Plan) ? "" : " · " + snap.Plan));
            if (creds) return (true, "Signed in");
            return (false, "Not signed in");
        }

        var signIn = Lb.AccentButton("Sign in to Claude", () =>
        {
            if (!RunInTerminal("claude")) Open("https://claude.ai/login");
        });
        var refresh = Lb.Button("Check again", () => { ClaudeUsage.I.Poll(true); RefreshStatuses(); });
        return Card(1, "Claude · usage rate", Check,
            Lb.Caption("A terminal opens with Claude Code. Type /login there and finish in the browser. " +
                       "Endbar then shows your session and weekly limits."),
            Lb.H(10, signIn, refresh));
    }

    // ------------------------------------------------------------------ 2. OpenCode Go

    private Border OpenCodeStep()
    {
        static (bool, string) Check()
        {
            var snap = OpenCodeGoUsage.I.Snapshot;
            if (OpenCodeGoUsage.I.ResolveKey() == null) return (false, "No key found");
            return snap.Ok ? (true, "Connected") : (true, "Key found");
        }

        var field = new LbTextField("", "Paste your OpenCode Go API key…", 330, mono: true);
        var save = Lb.AccentButton("Save key", () =>
        {
            string v = (field.Text ?? "").Trim();
            if (v.Length < 9) return;
            var s = SettingsStore.Current;
            if (!s.Accounts.TryGetValue("opencode-go", out var d))
                s.Accounts["opencode-go"] = d = new Dictionary<string, string>();
            d["key"] = v;
            SettingsStore.Save();
            field.Text = "";
            OpenCodeGoUsage.I.Poll(true);
            RefreshStatuses();
        });
        var paste = Lb.Button("Paste", () =>
        {
            try { field.Text = (Clipboard.GetText() ?? "").Trim(); } catch { }
        });
        var get = Lb.Link("Open opencode.ai to get a key", () => Open("https://opencode.ai"));
        return Card(2, "OpenCode Go · usage rate", Check,
            Lb.Caption("Endbar uses the key from your OpenCode install when there is one. " +
                       "Otherwise paste a key here — it is stored only on this PC."),
            Lb.H(8, field, paste, save),
            get);
    }

    private Border ChatGptStep()
    {
        static (bool, string) Check()
        {
            var usage = ChatGptUsage.I.Snapshot;
            if (usage.Ok) return (true, "Connected · " + usage.Plan);
            return ChatGptUsage.I.ResolveAuth() is not null
                ? (false, usage.Error ?? "Checking Codex usage")
                : (false, "Not signed in to Codex");
        }

        var signIn = Lb.AccentButton("Sign in to Codex", () =>
        {
            if (!RunInTerminal("codex login")) Open("https://chatgpt.com");
        });
        var refresh = Lb.Button("Check usage", () =>
        {
            ChatGptUsage.I.Poll(true);
            RefreshStatuses();
        });
        return Card(4, "ChatGPT · Codex usage limits", Check,
            Lb.Caption("Sign in to Codex with your ChatGPT account. Endbar reads live limits from " +
                       "~/.codex/auth.json; this is Codex usage, not a count of regular ChatGPT messages."),
            Lb.H(10, signIn, refresh));
    }

    // ------------------------------------------------------------------ 3. Antigravity

    private Border AntigravityStep()
    {
        static (bool, string) Check()
        {
            var usage = AntigravityUsage.I.Snapshot;
            return (usage.Rows.Count > 0 && usage.FetchedAt.HasValue, usage.Status);
        }

        var signIn = Lb.AccentButton("Open agy in terminal", () =>
        {
            var cli = AntigravityUsage.FindCli();
            if (cli == null || !RunInTerminal($"\"\"{cli}\"\"")) Open("https://antigravity.google");
        });
        var refresh = Lb.Button("Check usage", () =>
        {
            AntigravityUsage.I.Poll(true);
            RefreshStatuses();
        });
        var install = Lb.Link("Get Antigravity CLI", () => Open("https://antigravity.google"));
        return Card(3, "Antigravity · quota remaining", Check,
            Lb.Caption("Install the Antigravity CLI, then run agy in a terminal and follow the Google sign-in prompts. " +
                       "Once signed in, return here and select Check usage. Endbar reads quota from the local CLI session."),
            Lb.H(10, signIn, refresh, install));
    }

    // ------------------------------------------------------------------ 5. Google calendars

    private Border GoogleStep()
    {
        static (bool, string) Check()
        {
            int n = SettingsStore.Current.Calendars.Count;
            return n > 0 ? (true, n + (n == 1 ? " calendar synced" : " calendars synced")) : (false, "No calendars yet");
        }

        _calendarList = new StackPanel();
        var field = new LbTextField("", "Paste the 'Secret address in iCal format'…", 330, mono: true);
        var add = Lb.AccentButton("Add calendar", () =>
        {
            if (TryAddCalendar(field.Text ?? "")) field.Text = "";
        });
        var paste = Lb.Button("Paste", () =>
        {
            try
            {
                var clip = (Clipboard.GetText() ?? "").Trim();
                field.Text = clip;
                if (TryAddCalendar(clip)) field.Text = "";
            }
            catch { }
        });
        var open = Lb.AccentButton("Sign in to Google Calendar", () =>
            Open("https://calendar.google.com/calendar/u/0/r/settings"));
        var copyLink = Lb.Button("Copy link", () =>
        {
            try { Clipboard.SetText("https://calendar.google.com/calendar/u/0/r/settings"); } catch { }
        });

        RebuildCalendarList();
        return Card(5, "Google · calendars to sync", Check,
            Lb.Caption("Sign in to Google, open a calendar's settings → Integrate calendar, and copy " +
                       "its “Secret address in iCal format”. Add one per calendar you want in Endbar; " +
                       "remove the ones you don't."),
            Lb.H(10, open, copyLink),
            Lb.H(8, field, paste, add),
            _calendarList);
    }

    private bool TryAddCalendar(string raw)
    {
        string url = raw.Trim();
        if (url.Length == 0) return false;
        if (!(url.StartsWith("http", StringComparison.OrdinalIgnoreCase) ||
              url.StartsWith("webcal", StringComparison.OrdinalIgnoreCase)) ||
            !url.Contains(".ics", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show("That doesn't look like an iCal address (it should end in .ics).",
                "Endbar", MessageBoxButton.OK, MessageBoxImage.Information);
            return false;
        }
        var s = SettingsStore.Current;
        if (s.Calendars.Any(c => string.Equals(c.Url, url, StringComparison.OrdinalIgnoreCase))) return true;
        s.Calendars.Add(new CalendarSource
        {
            Name = NameFromUrl(url) ?? "Calendar " + (s.Calendars.Count + 1),
            Url = url,
            Color = CalColors[s.Calendars.Count % CalColors.Length],
            Source = url.StartsWith("webcal", StringComparison.OrdinalIgnoreCase) ? "webcal" : "ical"
        });
        AppCommands.RefreshAction?.Invoke();   // saves settings
        AppRuntime.I.Calendar.Refresh(true);   // load the new feed now, not in 10 min
        RebuildCalendarList();
        RefreshStatuses();
        return true;
    }

    /// <summary>Google feed URLs look like .../calendar/ical/{url-encoded calendar id}/private-…/basic.ics.</summary>
    private static string? NameFromUrl(string url)
    {
        try
        {
            int i = url.IndexOf("/ical/", StringComparison.OrdinalIgnoreCase);
            if (i < 0) return null;
            var seg = url[(i + 6)..].Split('/')[0];
            var name = Uri.UnescapeDataString(seg);
            return name.Length > 0 ? name : null;
        }
        catch { return null; }
    }

    private void RebuildCalendarList()
    {
        _calendarList.Children.Clear();
        var s = SettingsStore.Current;
        foreach (var cal in s.Calendars.ToList())
        {
            var dot = new Border
            {
                Width = 10, Height = 10, CornerRadius = new CornerRadius(5),
                Background = Lb.Hex(string.IsNullOrWhiteSpace(cal.Color) ? "#0A84FF" : cal.Color),
                VerticalAlignment = VerticalAlignment.Center
            };
            var name = Lb.Text(cal.Name, 12.5, Lb.Txt);
            var remove = Lb.Link("Remove", () =>
            {
                s.Calendars.Remove(cal);
                AppCommands.RefreshAction?.Invoke();
                RebuildCalendarList();
                RefreshStatuses();
            }, 12);
            var row = new Grid { Margin = new Thickness(0, 6, 0, 0) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            dot.Margin = new Thickness(0, 0, 9, 0);
            Grid.SetColumn(name, 1);
            Grid.SetColumn(remove, 2);
            row.Children.Add(dot);
            row.Children.Add(name);
            row.Children.Add(remove);
            _calendarList.Children.Add(row);
        }
    }

    // ------------------------------------------------------------------ status + helpers

    private void RefreshStatuses()
    {
        foreach (var st in _steps)
        {
            try
            {
                var (ok, text) = st.Check();
                st.Dot.Fill = ok ? Lb.B("Lb.Green") : Lb.B("Lb.Text3");
                st.Status.Text = text;
                st.Status.ToolTip = text;
                if (ok && !st.LastOk)
                {
                    // something just became connected: pull fresh numbers for the tiles
                    ClaudeUsage.I.Poll(true);
                    OpenCodeGoUsage.I.Poll(true);
                    ChatGptUsage.I.Poll(true);
                }
                st.LastOk = ok;
            }
            catch { }
        }
    }

    private static void MarkDone()
    {
        try
        {
            if (SettingsStore.Current.SetupDone) return;
            SettingsStore.Current.SetupDone = true;
            SettingsStore.Save();
        }
        catch { }
    }

    /// <summary>Raises the app's window if it is already running, otherwise launches it (or opens the web page).</summary>
    private void OpenApp(StartApp? app, string procName, string webUrl)
    {
        DropBehind();
        var all = WindowService.Snapshot();
        // already running? match by exe path, then by process name (Store / Electron apps)
        var wins = app != null ? WindowService.For(all, app.Path) : new List<AppWindow>();
        if (wins.Count == 0)
            wins = all.Where(w => Path.GetFileNameWithoutExtension(w.ExePath)
                .Equals(procName, StringComparison.OrdinalIgnoreCase)).ToList();
        Trace($"OpenApp {procName}: app={(app?.Path ?? "none")} windows={wins.Count}");
        if (wins.Count > 0) { WindowService.Activate(wins[0].Hwnd); return; }
        if (app == null) { Open(webUrl); return; }
        StartAppLauncher.Launch(app);
        // give it a moment to create its window, then bring it forward
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
        int tries = 0;
        t.Tick += (_, _) =>
        {
            var w = WindowService.For(WindowService.Snapshot(), app.Path);
            if (w.Count > 0) { t.Stop(); WindowService.Activate(w[0].Hwnd); }
            else if (++tries > 6) t.Stop();
        };
        t.Start();
    }


    private void Open(string url)
    {
        DropBehind();
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            Trace("opened " + url);
        }
        catch (Exception ex)
        {
            Trace("open failed, trying explorer: " + ex.Message);
            try { Process.Start(new ProcessStartInfo("explorer.exe", url) { UseShellExecute = true }); } catch { }
        }
        WindowState = WindowState.Minimized;   // step aside; the page opens in your own browser
    }


    private static void Trace(string msg)
    {
        try
        {
            var dir = Endbar.Core.AppPaths.DataDir;
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "setup.log"), DateTime.Now.ToString("HH:mm:ss ") + msg + Environment.NewLine);
        }
        catch { }
    }

    /// <summary>Stop being always-on-top so what we launch is not hidden behind this window.</summary>
    private void DropBehind()
    {
        Topmost = false;
        WindowService.AllowForeground();
    }

    private bool RunInTerminal(string command)
    {
        try
        {
            DropBehind();
            Process.Start(new ProcessStartInfo("cmd.exe", "/k " + command) { UseShellExecute = true });
            return true;
        }
        catch { return false; }
    }
}
