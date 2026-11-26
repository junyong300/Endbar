using System.Globalization;
using System.Windows.Media;

namespace Endbar.UI.Widgets;

internal sealed record QueryRow(string Query, int Clicks, int Impressions, double Position);
internal sealed record PageRow(string Page, int Value, double Share);
internal sealed record IssueRow(string Title, string Team, string State, string Key);
internal sealed record MailRow(string Sender, string Subject, string Snippet, string Time, bool Unread, Color Avatar);
internal sealed record PostRow(string Title, string Meta, string Likes, string Time);
internal sealed record NotifRow(string Repo, string Title, string Reason, string Time, bool Unread);
internal sealed record RepoRow(string Name, int Pulls, int Stars, Color Accent);

/// <summary>
/// Seeded sample data for the analytics / developer / social / online tiles.
/// Numbers, labels and series match the reference renders; every tile total is the
/// sum of the series it charts, and the deltas are derived from the previous window.
/// </summary>
internal sealed class WebStatsStore
{
    private static readonly WebStatsStore _i = new();
    public static WebStatsStore I => _i;

    private WebStatsStore()
    {
        TopQueries = new List<QueryRow>
        {
            new("endbar widgets", 148, 2140, 2.1),
            new("windows 11 dock", 121, 3980, 4.6),
            new("taskbar replacement", 96, 2870, 3.8),
            new("glass dock windows", 74, 1180, 1.9),
            new("windows widgets taskbar", 63, 1640, 5.2),
            new("endbar", 58, 720, 1.1)
        };

        TopPages = new List<PageRow>
        {
            new("/", 284, 0.34),
            new("/widgets", 196, 0.235),
            new("/pricing", 118, 0.141),
            new("/docs", 87, 0.104),
            new("/changelog", 54, 0.065),
            new("/blog/glass-dock", 41, 0.049)
        };

        DataFastPages = new List<PageRow>
        {
            new("/", 1491, 0.368),
            new("/widgets", 942, 0.233),
            new("/pricing", 613, 0.151),
            new("/docs", 486, 0.12),
            new("/changelog", 292, 0.072),
            new("/blog/liquid-glass", 225, 0.056)
        };

        LinearIssues = new List<IssueRow>
        {
            new("Dock magnification jitter on 4K", "Core", "In progress", "LUM-412"),
            new("Glass refraction pass", "Rendering", "In progress", "LUM-408"),
            new("Widget picker search", "App", "Todo", "LUM-401"),
            new("Calendar iCal import", "App", "Todo", "LUM-397"),
            new("Battery telemetry spikes", "Core", "Review", "LUM-392"),
            new("Docs: widget API", "Docs", "Todo", "LUM-388")
        };

        Inbox = new List<MailRow>
        {
            new("Linear", "6 issues assigned to you this week", "Dock magnification jitter, glass refraction pass and 4 more", "9:41", true, Color.FromRgb(0x5E, 0x6A, 0xD2)),
            new("Stripe", "Payout of $2,480.00 is on the way", "Expected in your bank account on Friday", "9:12", true, Color.FromRgb(0x63, 0x5B, 0xFF)),
            new("Vercel", "Deployment ready for endbar.xyz", "Production deployment finished in 48s", "8:47", true, Color.FromRgb(0x0A, 0x0A, 0x0A)),
            new("GitHub", "[endbar/app] Review requested on #412", "Dock magnification jitter on 4K displays", "8:20", true, Color.FromRgb(0x24, 0x29, 0x2E)),
            new("Plausible", "Weekly traffic report", "8,214 visitors · 7 days, up 16%", "Yesterday", false, Color.FromRgb(0x57, 0x50, 0xEB)),
            new("Raycast", "Your April invoice", "Receipt for your team plan", "Yesterday", false, Color.FromRgb(0xFF, 0x63, 0x66))
        };

        XPosts = new List<PostRow>
        {
            new("shipped liquid glass docks for windows 11", "2.4K views · pinned", "312", "2d"),
            new("widgets that live on your taskbar, not in a side panel", "1.1K views", "146", "5d"),
            new("building in public: week 18", "840 views", "92", "1w")
        };

        TikTokPosts = new List<PostRow>
        {
            new("windows 11 but the dock is glass", "128K plays", "12.4K", "3d"),
            new("rating every taskbar replacement", "64K plays", "6.1K", "1w"),
            new("my desk setup tour 2026", "41K plays", "3.8K", "2w")
        };

        YouTubeVideos = new List<PostRow>
        {
            new("I rebuilt the Windows taskbar", "48K views", "3.1K", "4d"),
            new("Endbar 2.0 walkthrough", "22K views", "1.4K", "2w"),
            new("Every widget, ranked", "11K views", "860", "1mo")
        };

        InstagramPosts = new List<PostRow>
        {
            new("glass dock, first light", "4,120 likes", "212", "1d"),
            new("widget wall in the studio", "3,480 likes", "168", "4d"),
            new("behind the refraction pass", "2,910 likes", "143", "1w")
        };

        GithubNotifications = new List<NotifRow>
        {
            new("endbar/app", "Dock magnification jitter on 4K displays", "review requested", "12m", true),
            new("endbar/core", "Glass refraction pass", "mention", "38m", true),
            new("endbar/site", "Fix changelog layout on mobile", "ci activity", "2h", true),
            new("endbar/app", "Calendar iCal import", "assigned", "5h", false),
            new("endbar/core", "Battery telemetry spikes", "comment", "1d", false)
        };

        Repos = new List<RepoRow>
        {
            new("endbar/app", 2, 186, Color.FromRgb(0x5E, 0x6A, 0xD2)),
            new("endbar/core", 1, 54, Color.FromRgb(0x30, 0xD1, 0x58)),
            new("endbar/site", 0, 8, Color.FromRgb(0xFF, 0x9F, 0x0A))
        };
    }

    // ------------------------------------------------------------- analytics
    public static readonly double[] SearchClicks =
        { 92, 101, 97, 88, 110, 105, 108, 96, 104, 99, 118, 112, 127, 178 };

    public static readonly double[] SearchImpressions =
        { 3105, 3220, 3080, 3095, 3180, 3210, 3220, 3305, 3410, 3395, 3600, 3520, 3690, 3398 };

    public static readonly double[] DataFastVisitors =
        { 470, 460, 450, 440, 430, 420, 397, 520, 548, 566, 592, 612, 590, 621 };

    public static readonly double[] PlausibleVisitors =
        { 1002, 1018, 1005, 1024, 1010, 1026, 996, 1090, 1120, 1145, 1132, 1178, 1240, 1309 };

    public static readonly double[] DubClicks =
        { 498, 512, 506, 521, 509, 518, 519, 530, 548, 556, 571, 589, 542, 570 };

    public int SearchClicks7 => (int)SearchClicks.Skip(7).Sum();
    public int SearchClicksPrev7 => (int)SearchClicks.Take(7).Sum();
    public int SearchImpressions7 => (int)SearchImpressions.Skip(7).Sum();
    public int SearchClicksDelta => (int)Math.Round((SearchClicks7 / (double)SearchClicksPrev7 - 1) * 100);
    public int SearchImpressionsDelta => (int)Math.Round((SearchImpressions7 / (double)SearchImpressions.Take(7).Sum() - 1) * 100);
    public string SearchClicksText => SearchClicks7.ToString("#,##0", CultureInfo.InvariantCulture);
    public string SearchImpressionsText => (SearchImpressions7 / 1000.0).ToString("0.#", CultureInfo.InvariantCulture) + "K";
    public double SearchCtr => SearchImpressions7 > 0 ? SearchClicks7 * 100.0 / SearchImpressions7 : 0;
    public IReadOnlyList<QueryRow> TopQueries { get; }
    public IReadOnlyList<PageRow> TopPages { get; }

    public int DataFastTotal => (int)DataFastVisitors.Skip(7).Sum();
    public int DataFastPrev => (int)DataFastVisitors.Take(7).Sum();
    public int DataFastDelta => (int)Math.Round((DataFastTotal / (double)DataFastPrev - 1) * 100);
    public string DataFastText => DataFastTotal.ToString("#,##0", CultureInfo.InvariantCulture);
    public IReadOnlyList<PageRow> DataFastPages { get; }

    public int PlausibleTotal => (int)PlausibleVisitors.Skip(7).Sum();
    public int PlausibleDelta => (int)Math.Round((PlausibleTotal / PlausibleVisitors.Take(7).Sum() - 1) * 100);
    public string PlausibleText => PlausibleTotal.ToString("#,##0", CultureInfo.InvariantCulture);

    public int DubTotal => (int)DubClicks.Skip(7).Sum();
    public int DubDelta => (int)Math.Round((DubTotal / DubClicks.Take(7).Sum() - 1) * 100);
    public string DubText => DubTotal.ToString("#,##0", CultureInfo.InvariantCulture);

    // ------------------------------------------------------------- developer
    public static readonly double[] ResendEmails =
        { 152, 158, 149, 163, 157, 166, 169, 160, 172, 168, 182, 186, 190, 190 };

    public int ResendTotal => (int)ResendEmails.Skip(7).Sum();
    public int ResendDelta => (int)Math.Round((ResendTotal / ResendEmails.Take(7).Sum() - 1) * 100);
    public string ResendText => ResendTotal.ToString("#,##0", CultureInfo.InvariantCulture);
    public int ResendDelivered => (int)Math.Round(ResendTotal * 0.982);
    public int ResendOpened => (int)Math.Round(ResendTotal * 0.612);
    public int ResendBounced => ResendTotal - ResendDelivered;
    public IReadOnlyList<MailRow> ResendRecent => new List<MailRow>
    {
        new("diego@northwind.studio", "Your Endbar receipt", "delivered", "9:40", false, Color.FromRgb(0x30, 0xD1, 0x58)),
        new("hello@endbar.xyz", "Magic link", "delivered · opened", "9:12", false, Color.FromRgb(0x30, 0xD1, 0x58)),
        new("team@vercel.com", "Deployment ready", "delivered", "8:47", false, Color.FromRgb(0x30, 0xD1, 0x58)),
        new("noreply@github.com", "Review requested", "delivered", "8:20", false, Color.FromRgb(0x30, 0xD1, 0x58))
    };

    public int LinearAssigned { get; } = 6;
    public int LinearInProgress { get; } = 2;
    public static readonly double[] LinearSeries = { 3, 5, 4, 6, 5, 7, 6, 8, 6, 7, 9, 6 };
    public IReadOnlyList<IssueRow> LinearIssues { get; }

    public static readonly double[] Supabase24 =
    {
        1231, 1201, 1171, 1151, 1136, 1131, 1171, 1251,
        1341, 1451, 1571, 1691, 1791, 1881, 1961, 2051,
        2151, 2261, 2351, 2431, 2471, 2381, 2321, 2257
    };

    public int SupabaseTotal => (int)Supabase24.Sum();
    public int SupabaseDelta => 7;   // +7% vs the previous 24 hours
    public string SupabaseText => (SupabaseTotal / 1000.0).ToString("0.#", CultureInfo.InvariantCulture) + "K";
    public IReadOnlyList<PageRow> SupabaseTables => new List<PageRow>
    {
        new("public.profiles", 18420, 0.44),
        new("public.widgets", 9310, 0.222),
        new("auth.users", 6280, 0.15),
        new("public.presets", 4120, 0.099),
        new("storage.objects", 2180, 0.052),
        new("public.licenses", 1490, 0.036)
    };

    // ---------------------------------------------------------------- social
    public static readonly double[] XFollowers =
        { 2262, 2274, 2285, 2294, 2305, 2318, 2327, 2338, 2349, 2361, 2372, 2384, 2393, 2400 };

    public static readonly double[] TikTokFollowers =
        { 8410, 8455, 8490, 8544, 8602, 8647, 8698, 8741, 8780, 8812, 8843, 8866, 8884, 8900 };

    public static readonly double[] YouTubeSubs =
        { 11420, 11505, 11590, 11662, 11740, 11815, 11884, 11940, 12002, 12068, 12138, 12196, 12260, 12400 };

    public static readonly double[] InstagramFollowers =
        { 19540, 19720, 19910, 20080, 20260, 20430, 20610, 20780, 20940, 21110, 21280, 21430, 21570, 21700 };

    public static readonly double[] GmailUnreadSeries = { 8, 9, 7, 11, 10, 9, 12 };

    public string XFollowersText => K(XFollowers[^1]);
    public string TikTokText => K(TikTokFollowers[^1]);
    public string YouTubeText => K(YouTubeSubs[^1]);
    public string InstagramText => K(InstagramFollowers[^1]);
    public string XHandle => "@northwind.studio";
    public string TikTokHandle => "@yourname";
    public string YouTubeHandle => "@yourchannel";
    public string InstagramHandle => "@northwind.studio";
    public string YouTubeName => "Endbar";
    public string TikTokName => "Endbar";
    public string InstagramName => "northwind.studio";
    public string XName => "Northwind Studio";
    public IReadOnlyList<PostRow> XPosts { get; }
    public IReadOnlyList<PostRow> TikTokPosts { get; }
    public IReadOnlyList<PostRow> YouTubeVideos { get; }
    public IReadOnlyList<PostRow> InstagramPosts { get; }

    public int GmailUnread { get; } = 12;
    public int GmailToday { get; } = 4;
    public IReadOnlyList<MailRow> Inbox { get; }

    // ----------------------------------------------------------- online/mail
    public int GitHubToday { get; } = 6;
    public int GitHubWeek { get; } = 37;
    public int GitHubStreak { get; } = 23;
    public string GitHubUser => "yourname";

    public static readonly int[] GitHubLevels =
    {
        3, 2, 0, 3, 2, 2, 0, 2, 3, 1, 0, 2, 2, 3, 1, 0, 2, 3, 2, 3,
        2, 0, 2, 1, 3, 2, 0, 3, 2, 1, 3, 2, 2, 2, 1, 2, 2, 2, 2
    };

    public int GitHubUnread { get; } = 7;
    public IReadOnlyList<NotifRow> GithubNotifications { get; }

    public int GhovUnread { get; } = 7;
    public int GhovPrs { get; } = 3;
    public int GhovStars { get; } = 248;
    public IReadOnlyList<RepoRow> Repos { get; }

    /// <summary>Stars accumulated over the last 14 days (ends at <see cref="GhovStars"/>-ish growth).</summary>
    public static readonly double[] StarSeries = { 196, 202, 205, 211, 214, 218, 222, 226, 229, 233, 236, 239, 243, 248 };
    public int StarsThisWeek => (int)(StarSeries[^1] - StarSeries[6]);

    public int LeetCodeSolved { get; } = 412;
    public int LeetCodeStreak { get; } = 14;
    public int LeetCodeTotal { get; } = 640;

    public static readonly int[] LeetCodeLevels =
    {
        2, 1, 0, 3, 2, 1, 0, 2, 3, 1, 0, 2, 1, 3, 0, 1, 2, 1, 0, 3,
        2, 1, 0, 2, 1, 3, 1, 0, 2, 1, 0, 2, 3, 1, 2, 0, 2, 1, 3
    };

    // ------------------------------------------------------------- palettes
    public static Brush[] GitHubPalette() => Theme.IsLight(Core.SettingsStore.Current.Style)
        ? new Brush[]
        {
            Brush("#EDEFF2"), Brush("#9BE9A8"), Brush("#40C463"), Brush("#2B9C4C")
        }
        : new Brush[]
        {
            Brush("#3D3D3E"), Brush("#006E32"), Brush("#26A642"), Brush("#3BD35C")
        };

    public static Brush[] LeetCodePalette() => Theme.IsLight(Core.SettingsStore.Current.Style)
        ? new Brush[]
        {
            Brush("#EDEDED"), Brush("#FBD9A5"), Brush("#F5A623"), Brush("#D97F12")
        }
        : new Brush[]
        {
            Brush("#3D3D3E"), Brush("#704E1E"), Brush("#A76E1B"), Brush("#DD8F15")
        };

    private static Brush Brush(string hex) => new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));

    private static string K(double v) =>
        v >= 1000
            ? (v / 1000.0).ToString("0.#", CultureInfo.InvariantCulture) + "K"
            : v.ToString("0", CultureInfo.InvariantCulture);

    // --------------------------------------------------------------- helpers
    public static string Comma(int v) => v.ToString("#,##0", CultureInfo.InvariantCulture);

    /// <summary>Short date labels for the chart axes (oldest first).</summary>
    public static string DayLabel(int indexFromEnd, bool longFormat = false)
    {
        var d = DateTime.Today.AddDays(-indexFromEnd);
        return d.ToString(longFormat ? "d MMM" : "d", CultureInfo.InvariantCulture);
    }

    public static string MonthLabel(int indexFromEnd)
    {
        var d = DateTime.Today.AddDays(-indexFromEnd);
        return d.ToString("d MMM", CultureInfo.InvariantCulture);
    }
}
