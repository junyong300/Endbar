using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Endbar.Core;
using Endbar.UI.Controls;

namespace Endbar.UI.Widgets;

/// <summary>Collects the update closures of a live card so Refresh can repaint every value.</summary>
public sealed class AiLivePanel
{
    private readonly List<Action> _updates = new();

    public void OnRefresh(Action update) => _updates.Add(update);

    public void Refresh()
    {
        foreach (var update in _updates)
        {
            try { update(); } catch { }
        }
    }
}

/// <summary>Shared building blocks for the AI usage cards (dark app-sized panels).</summary>
public static class AiCardUi
{
    public static readonly FontFamily TextFont = new("Segoe UI Variable Text, Segoe UI");
    public static readonly FontFamily NumFont = new("Segoe UI Variable Display, Segoe UI");

    public static TextBlock Label(string text, double size, Brush? brush = null, FontWeight? weight = null)
    {
        var tb = Ui.Text(text, size, brush ?? Theme.Brush("Lb.Text2"), weight ?? FontWeights.Medium);
        tb.FontFamily = TextFont;
        return tb;
    }

    public static TextBlock Value(string text, double size, Brush? brush = null)
    {
        var tb = Ui.Num(text, size, brush ?? Theme.Brush("Lb.Text"));
        tb.FontFamily = NumFont;
        return tb;
    }

    public static FrameworkElement Divider() => new Border
    {
        Height = 1,
        Background = Theme.Brush("Lb.Line"),
        Margin = new Thickness(0, 12, 0, 12),
        HorizontalAlignment = HorizontalAlignment.Stretch
    };

    /// <summary>Rounded pill used for the plan tag, buttons and close control.</summary>
    public static Border Pill(string text, double size = 10.5, Brush? fill = null, Brush? ink = null, double padX = 8)
    {
        var textBlock = Label(text, size, ink ?? Theme.Brush("Lb.Text"), FontWeights.SemiBold);
        textBlock.VerticalAlignment = VerticalAlignment.Center;
        return new Border
        {
            CornerRadius = new CornerRadius(999),
            Background = fill ?? Theme.Brush("Lb.Card"),
            Padding = new Thickness(padX, 2.5, padX, 2.5),
            VerticalAlignment = VerticalAlignment.Center,
            Child = textBlock
        };
    }

    public static Border Button(string text, Action onClick, bool primary = false)
    {
        var textBlock = Label(text, 11.5, Theme.Brush("Lb.Text"), FontWeights.SemiBold);
        textBlock.VerticalAlignment = VerticalAlignment.Center;
        textBlock.HorizontalAlignment = HorizontalAlignment.Center;
        var border = new Border
        {
            CornerRadius = new CornerRadius(8),
            Background = primary ? Theme.Brush("Lb.Hover") : Theme.Brush("Lb.Card"),
            BorderBrush = Theme.Brush("Lb.Line"),
            BorderThickness = new Thickness(0.8),
            Padding = new Thickness(12, 6, 12, 6),
            Child = textBlock,
            Cursor = Cursors.Hand
        };
        border.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            try { onClick(); } catch { }
        };
        border.MouseEnter += (_, _) => border.Opacity = 0.82;
        border.MouseLeave += (_, _) => border.Opacity = 1;
        return border;
    }

    public static FrameworkElement CloseButton()
    {
        var glyph = Label("✕", 12, Theme.Brush("Lb.Text2"), FontWeights.Normal);
        glyph.HorizontalAlignment = HorizontalAlignment.Center;
        glyph.VerticalAlignment = VerticalAlignment.Center;
        var border = new Border
        {
            Width = 24,
            Height = 24,
            CornerRadius = new CornerRadius(12),
            Background = Brushes.Transparent,
            Child = glyph,
            Cursor = Cursors.Hand,
            VerticalAlignment = VerticalAlignment.Center
        };
        border.MouseEnter += (_, _) => border.Background = Theme.Brush("Lb.Hover");
        border.MouseLeave += (_, _) => border.Background = Brushes.Transparent;
        border.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            try { Endbar.UI.PanelHost.Close(); } catch { }
        };
        return border;
    }

    /// <summary>Badge + title + pill + close button.</summary>
    public static FrameworkElement Header(string brand, string title, string pill, double badgeSize = 26)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var badge = AiBrands.Badge(brand, badgeSize);
        badge.VerticalAlignment = VerticalAlignment.Center;
        badge.Margin = new Thickness(0, 0, 10, 0);
        Grid.SetColumn(badge, 0);
        grid.Children.Add(badge);

        var titleRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var name = Value(title, 14.5);
        name.Margin = new Thickness(0, 0, 8, 0);
        titleRow.Children.Add(name);
        if (!string.IsNullOrEmpty(pill)) titleRow.Children.Add(Pill(pill));
        Grid.SetColumn(titleRow, 1);
        grid.Children.Add(titleRow);

        var close = CloseButton();
        Grid.SetColumn(close, 2);
        grid.Children.Add(close);
        return grid;
    }

    /// <summary>Two labelled stats, e.g. last billed / next renewal.</summary>
    public static FrameworkElement Stats(string label1, string value1, string label2, string value2)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        FrameworkElement Cell(string label, string value, int column)
        {
            var col = new StackPanel();
            var l = Label(label, 10, Theme.Brush("Lb.Text3"), FontWeights.SemiBold);
            l.Margin = new Thickness(0, 0, 0, 2);
            col.Children.Add(l);
            col.Children.Add(Value(value, 12.5));
            Grid.SetColumn(col, column);
            return col;
        }

        grid.Children.Add(Cell(label1, value1, 0));
        grid.Children.Add(Cell(label2, value2, 1));
        return grid;
    }

    /// <summary>One live limit line: label, reset hint, value, bar - refreshed from the snapshot.</summary>
    public static FrameworkElement LiveLimit(string label, Func<(string Reset, string Value, double Percent)> read,
        AiLivePanel? panel = null, double barHeight = 3.5)
    {
        var box = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };

        var head = new Grid();
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var name = Value(label, 12);
        Grid.SetColumn(name, 0);
        head.Children.Add(name);

        var reset = Label("", 10.5, Theme.Brush("Lb.Text3"));
        reset.VerticalAlignment = VerticalAlignment.Center;
        reset.HorizontalAlignment = HorizontalAlignment.Right;
        reset.Margin = new Thickness(8, 0, 10, 0);
        Grid.SetColumn(reset, 1);
        head.Children.Add(reset);

        var value = Value("", 12);
        value.TextAlignment = TextAlignment.Right;
        value.HorizontalAlignment = HorizontalAlignment.Right;
        value.MinWidth = 44;
        Grid.SetColumn(value, 2);
        head.Children.Add(value);
        box.Children.Add(head);

        var meter = new AiMeter(barHeight) { Margin = new Thickness(0, 7, 0, 0) };
        box.Children.Add(meter);

        void Apply()
        {
            var (resetText, valueText, percent) = read();
            reset.Text = string.IsNullOrWhiteSpace(resetText) ? "" : "resets " + resetText;
            value.Text = valueText;
            meter.Value = percent;
        }
        Apply();
        panel?.OnRefresh(Apply);
        return box;
    }

    /// <summary>Small secondary line under a provider block ("1.2M session · 18M week · Opus 4.5").</summary>
    public static TextBlock Detail(string text, AiLivePanel? panel = null, Func<string>? read = null)
    {
        var tb = Label(text, 10.5, Theme.Brush("Lb.Text3"));
        tb.TextTrimming = TextTrimming.CharacterEllipsis;
        if (panel != null && read != null)
        {
            void Apply() => tb.Text = read();
            panel.OnRefresh(Apply);
        }
        return tb;
    }

    public static FrameworkElement Footer(TextBlock hint, Action? onRefresh)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        hint.VerticalAlignment = VerticalAlignment.Center;
        hint.TextTrimming = TextTrimming.CharacterEllipsis;
        hint.Margin = new Thickness(0, 0, 10, 0);
        Grid.SetColumn(hint, 0);
        grid.Children.Add(hint);

        if (onRefresh != null)
        {
            var button = Button("Refresh", onRefresh);
            Grid.SetColumn(button, 1);
            grid.Children.Add(button);
        }
        return grid;
    }

    public static StackPanel Root(double width) => new()
    {
        Width = width - 28,
        Margin = new Thickness(14),
        Background = Brushes.Transparent
    };

    /// <summary>Provider heading: badge, name, and a tagline (source · plan · account).</summary>
    public static FrameworkElement ProviderHead(string brand, string name, Func<string> tagline, AiLivePanel? panel = null)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var badge = AiBrands.Badge(brand, 20);
        badge.VerticalAlignment = VerticalAlignment.Center;
        badge.Margin = new Thickness(0, 0, 8, 0);
        Grid.SetColumn(badge, 0);
        grid.Children.Add(badge);

        var title = Value(name, 13);
        Grid.SetColumn(title, 1);
        grid.Children.Add(title);

        var tag = Label(tagline(), 10, Theme.Brush("Lb.Text3"));
        tag.VerticalAlignment = VerticalAlignment.Center;
        tag.TextTrimming = TextTrimming.CharacterEllipsis;
        tag.Margin = new Thickness(8, 0, 0, 0);
        Grid.SetColumn(tag, 2);
        grid.Children.Add(tag);
        panel?.OnRefresh(() => tag.Text = tagline());
        return grid;
    }
}

/// <summary>Cards opened by the AI tiles - all values read from the live account snapshots.</summary>
public static class AiCards
{
    public const double Width = 340;

    private static string ClaudeTagline()
    {
        var parts = new List<string> { AiLive.ClaudeSource, AiLive.ClaudePlanLabel };
        var account = AiLive.ClaudeAccount;
        if (!string.IsNullOrWhiteSpace(account)) parts.Add(account);
        return string.Join(" · ", parts);
    }

    private static string ClaudeTokenLine()
    {
        return $"{AiLive.ClaudeSessionTokens} tokens this session · {AiLive.ClaudeWeekTokens} this week · most used {AiLive.ClaudeTopModelShort}";
    }

    /// <summary>Combined card: Claude Code and OpenCode Go limits.</summary>
    public static FrameworkElement Limits()
    {
        var panel = new AiLivePanel();
        var root = AiCardUi.Root(Width);
        root.Children.Add(AiCardUi.Header("claude", "AI limits", "3 accounts"));
        root.Children.Add(AiCardUi.Divider());

        root.Children.Add(AiCardUi.ProviderHead("claude", "Claude", ClaudeTagline, panel));
        var claudeLines = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
        claudeLines.Children.Add(AiCardUi.LiveLimit("Session",
            () => (AiLive.ClaudeSessionReset, AiLive.Percent(AiLive.ClaudeSessionPercent), AiLive.ClaudeSessionPercent), panel));
        claudeLines.Children.Add(AiCardUi.LiveLimit("Weekly",
            () => (AiLive.ClaudeWeeklyReset, AiLive.Percent(AiLive.ClaudeWeeklyPercent), AiLive.ClaudeWeeklyPercent), panel));
        root.Children.Add(claudeLines);
        root.Children.Add(AiCardUi.Detail(ClaudeTokenLine(), panel, ClaudeTokenLine));

        root.Children.Add(AiCardUi.Divider());
        root.Children.Add(AiCardUi.ProviderHead("opencode", "OpenCode Go",
            () => AiLive.OpenCodeSource + " · " + AiLive.OpenCodePlanLabel, panel));
        var openLines = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
        openLines.Children.Add(AiCardUi.LiveLimit("Rolling",
            () => (AiLive.OpenCodeRollingReset, AiLive.Percent(AiLive.OpenCodeRollingPercent), AiLive.OpenCodeRollingPercent), panel));
        openLines.Children.Add(AiCardUi.LiveLimit("Weekly",
            () => (AiLive.OpenCodeWeeklyReset, AiLive.Percent(AiLive.OpenCodeWeeklyPercent), AiLive.OpenCodeWeeklyPercent), panel));
        openLines.Children.Add(AiCardUi.LiveLimit("Monthly",
            () => (AiLive.OpenCodeMonthlyReset, AiLive.Percent(AiLive.OpenCodeMonthlyPercent), AiLive.OpenCodeMonthlyPercent), panel));
        root.Children.Add(openLines);

        root.Children.Add(AiCardUi.Divider());
        root.Children.Add(AiCardUi.ProviderHead("chatgpt", "ChatGPT", ChatGptTagline, panel));
        root.Children.Add(ChatGptLines(panel));

        root.Children.Add(AiCardUi.Divider());
        var hint = AiCardUi.Label(Core.Accounts.ClaudeUsage.I.Snapshot.Source == "api"
            ? "Official Claude usage API · OpenCode Go usage endpoint."
            : "Local Claude Code transcripts · sign in to Claude Code for the official limits · OpenCode Go live.", 10.5, Theme.Brush("Lb.Text3"));
        root.Children.Add(AiCardUi.Footer(hint, panel.Refresh));
        return root;
    }

    private static string ChatGptTagline()
    {
        var snap = AiLive.ChatGpt;
        if (!snap.Ok) return snap.Error ?? "Sign in to Codex with ChatGPT";
        var plan = AiLive.ChatGptRows().Plan;
        return (snap.Error is null ? "Live" : "Last known") + " · " + plan;
    }

    /// <summary>ChatGPT's two Codex windows, labelled from the API's window lengths.</summary>
    private static FrameworkElement ChatGptLines(AiLivePanel panel)
    {
        var lines = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
        var first = AiLive.ChatGptRows();
        for (int i = 0; i < 2; i++)
        {
            int idx = i;
            string label = idx < first.Rows.Count ? first.Rows[idx].Label : (idx == 0 ? "5h" : "Weekly");
            lines.Children.Add(AiCardUi.LiveLimit(label, () =>
            {
                var rows = AiLive.ChatGptRows().Rows;
                if (idx >= rows.Count) return ("", "-", 0);
                return (rows[idx].Reset, rows[idx].Value, Math.Max(0, rows[idx].Percent));
            }, panel));
        }
        return lines;
    }

    /// <summary>ChatGPT card: the plan's 5-hour and weekly Codex limits.</summary>
    public static FrameworkElement ChatGpt()
    {
        Core.Accounts.ChatGptUsage.I.Poll();
        var panel = new AiLivePanel();
        var root = AiCardUi.Root(Width);
        root.Children.Add(AiCardUi.Header("chatgpt", "ChatGPT", AiLive.ChatGptRows().Plan));
        root.Children.Add(AiCardUi.Divider());
        root.Children.Add(AiCardUi.ProviderHead("chatgpt", "Codex limits", ChatGptTagline, panel));
        root.Children.Add(ChatGptLines(panel));
        root.Children.Add(AiCardUi.Divider());
        var hint = AiCardUi.Label("ChatGPT usage endpoint, using the Codex sign-in on this PC.", 10.5, Theme.Brush("Lb.Text3"));
        root.Children.Add(AiCardUi.Footer(hint, () => { Core.Accounts.ChatGptUsage.I.Poll(true); panel.Refresh(); }));
        return root;
    }

    /// <summary>All quota groups reported by the local Antigravity CLI session.</summary>
    public static FrameworkElement Gemini()
    {
        var root = AiCardUi.Root(Width);
        root.Children.Add(AiCardUi.Header("gemini", "Antigravity", "Quota remaining"));
        root.Children.Add(AiCardUi.Divider());
        var lines = new StackPanel();
        var guide = AiCardUi.Label("Install the Antigravity CLI, run agy in a terminal and follow the Google sign-in prompts, then select Refresh.", 11);
        guide.TextWrapping = TextWrapping.Wrap;
        var body = new Grid();
        body.Children.Add(lines);
        body.Children.Add(guide);
        // PanelHost measures only at open. Reserve space so a later poll can populate the card.
        root.Children.Add(new ScrollViewer
        {
            Height = 266,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = body
        });
        root.Children.Add(AiCardUi.Divider());
        var hint = AiCardUi.Label("", 10.5, Theme.Brush("Lb.Text3"));
        root.Children.Add(AiCardUi.Footer(hint, () => Core.Accounts.AntigravityUsage.I.Poll(true)));

        IReadOnlyList<Core.Accounts.AntigravityQuota>? shown = null;
        var panel = new AiLivePanel();
        void Refresh()
        {
            var usage = Core.Accounts.AntigravityUsage.I.Snapshot;
            guide.Visibility = usage.Rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            hint.Text = usage.FetchedAt is { } fetched
                ? $"{usage.Status} · {fetched.ToLocalTime():HH:mm}"
                : usage.Status;
            hint.ToolTip = hint.Text;
            if (!ReferenceEquals(shown, usage.Rows))
            {
                shown = usage.Rows;
                panel = new AiLivePanel();
                lines.Children.Clear();
                foreach (var group in usage.Rows.GroupBy(row => row.Group))
                {
                    var heading = AiCardUi.Label(group.Key, 11.5, Theme.Brush("Lb.Text2"), FontWeights.SemiBold);
                    heading.Margin = new Thickness(0, 0, 0, 7);
                    lines.Children.Add(heading);
                    foreach (var quota in group)
                    {
                        var label = quota.Label.EndsWith(" Limit Remaining", StringComparison.OrdinalIgnoreCase)
                            ? quota.Label[..^" Limit Remaining".Length]
                            : quota.Label;
                        lines.Children.Add(AiCardUi.LiveLimit(label, () =>
                            (AiLive.Reset(quota.ResetAt, ""), AiLive.Percent(quota.RemainingPercent), quota.RemainingPercent), panel));
                    }
                }
            }
            panel.Refresh();
        }

        Refresh();
        root.Loaded += (_, _) =>
        {
            AppRuntime.I.Tick += Refresh;
            Core.Accounts.AntigravityUsage.I.Poll();
            Refresh();
        };
        root.Unloaded += (_, _) => AppRuntime.I.Tick -= Refresh;
        return root;
    }

    /// <summary>Claude session card: plan, account, billing and the session window.</summary>
    public static FrameworkElement ClaudeUsage()
    {
        var panel = new AiLivePanel();
        var root = AiCardUi.Root(Width);
        root.Children.Add(AiCardUi.Header("claude", "Claude", AiLive.ClaudePlanLabel));
        root.Children.Add(AiCardUi.Divider());
        root.Children.Add(AiCardUi.Stats("Account",
            string.IsNullOrWhiteSpace(AiLive.ClaudeAccount) ? "-" : AiLive.ClaudeAccount,
            "Last billed", string.IsNullOrWhiteSpace(AiLive.Claude.LastBilled) ? "-" : AiLive.Claude.LastBilled));
        root.Children.Add(AiCardUi.Divider());

        root.Children.Add(AiCardUi.LiveLimit("Session",
            () => (AiLive.ClaudeSessionReset, AiLive.Percent(AiLive.ClaudeSessionPercent), AiLive.ClaudeSessionPercent), panel));
        root.Children.Add(AiCardUi.LiveLimit("Weekly",
            () => (AiLive.ClaudeWeeklyReset, AiLive.Percent(AiLive.ClaudeWeeklyPercent), AiLive.ClaudeWeeklyPercent), panel));
        root.Children.Add(AiCardUi.Detail(ClaudeTokenLine(), panel, ClaudeTokenLine));

        root.Children.Add(AiCardUi.Divider());
        var hint = AiCardUi.Label(ClaudeTagline(), 10.5, Theme.Brush("Lb.Text3"));
        root.Children.Add(AiCardUi.Footer(hint, panel.Refresh));
        return root;
    }

    /// <summary>Claude plan card: session, weekly and the most used model.</summary>
    public static FrameworkElement ClaudePlanUsage()
    {
        var panel = new AiLivePanel();
        var root = AiCardUi.Root(Width);
        root.Children.Add(AiCardUi.Header("claude", "Claude usage", AiLive.ClaudePlanLabel));
        root.Children.Add(AiCardUi.Divider());
        root.Children.Add(AiCardUi.Stats("Account",
            string.IsNullOrWhiteSpace(AiLive.ClaudeAccount) ? "-" : AiLive.ClaudeAccount,
            "Last billed", string.IsNullOrWhiteSpace(AiLive.Claude.LastBilled) ? "-" : AiLive.Claude.LastBilled));
        root.Children.Add(AiCardUi.Divider());

        root.Children.Add(AiCardUi.LiveLimit("Session",
            () => (AiLive.ClaudeSessionReset, AiLive.Percent(AiLive.ClaudeSessionPercent), AiLive.ClaudeSessionPercent), panel, 3));
        root.Children.Add(AiCardUi.LiveLimit("Weekly",
            () => (AiLive.ClaudeWeeklyReset, AiLive.Percent(AiLive.ClaudeWeeklyPercent), AiLive.ClaudeWeeklyPercent), panel, 3));

        var modelRow = new Grid { Margin = new Thickness(0, 2, 0, 4) };
        modelRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        modelRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var modelName = AiCardUi.Value("", 12);
        Grid.SetColumn(modelName, 0);
        modelRow.Children.Add(modelName);
        var modelTokens = AiCardUi.Value("", 12);
        modelTokens.TextAlignment = TextAlignment.Right;
        modelTokens.MinWidth = 56;
        Grid.SetColumn(modelTokens, 1);
        modelRow.Children.Add(modelTokens);
        void ApplyModel() { modelName.Text = AiLive.ClaudeTopModel; modelTokens.Text = AiLive.ClaudeWeekTokens; }
        ApplyModel();
        panel.OnRefresh(ApplyModel);
        root.Children.Add(modelRow);

        var modelHint = AiCardUi.Label("tokens in the last 7 days", 10, Theme.Brush("Lb.Text3"));
        modelHint.Margin = new Thickness(0, 2, 0, 0);
        root.Children.Add(modelHint);

        root.Children.Add(AiCardUi.Divider());
        var hint = AiCardUi.Label(ClaudeTagline(), 10.5, Theme.Brush("Lb.Text3"));
        root.Children.Add(AiCardUi.Footer(hint, panel.Refresh));
        return root;
    }

    /// <summary>OpenCode Go card: rolling, weekly and monthly windows.</summary>
    public static FrameworkElement OpenCode()
    {
        var panel = new AiLivePanel();
        var root = AiCardUi.Root(Width);
        root.Children.Add(AiCardUi.Header("opencode", "OpenCode Go", AiLive.OpenCodeOk ? "Live" : "Not connected"));
        root.Children.Add(AiCardUi.Divider());
        root.Children.Add(AiCardUi.Stats("Source", AiLive.OpenCodeSource,
            "Updated", string.IsNullOrWhiteSpace(AiLive.FetchedText) ? "-" : AiLive.FetchedText));
        root.Children.Add(AiCardUi.Divider());

        root.Children.Add(AiCardUi.LiveLimit("Rolling window",
            () => (AiLive.OpenCodeRollingReset, AiLive.Percent(AiLive.OpenCodeRollingPercent), AiLive.OpenCodeRollingPercent), panel));
        root.Children.Add(AiCardUi.LiveLimit("Weekly",
            () => (AiLive.OpenCodeWeeklyReset, AiLive.Percent(AiLive.OpenCodeWeeklyPercent), AiLive.OpenCodeWeeklyPercent), panel));
        root.Children.Add(AiCardUi.LiveLimit("Monthly",
            () => (AiLive.OpenCodeMonthlyReset, AiLive.Percent(AiLive.OpenCodeMonthlyPercent), AiLive.OpenCodeMonthlyPercent), panel));

        root.Children.Add(AiCardUi.Divider());
        var hint = AiCardUi.Label("Read from opencode.ai/inference/go/v1/usage.", 10.5, Theme.Brush("Lb.Text3"));
        root.Children.Add(AiCardUi.Footer(hint, panel.Refresh));
        return root;
    }
}


