using System.Runtime.InteropServices;
using System.Text;
using Endbar.Core;
using Endbar.Core.Accounts;

namespace Endbar.Mac;

/// <summary>
/// Headless self-report used to verify a build on a real Mac:
/// <c>Endbar.app/Contents/MacOS/endbar --diagnose</c>.
/// Prints platform facts and the current reading of every data source. No secrets are printed.
/// </summary>
public static class MacDiagnostics
{
    public static int Run()
    {
        var report = new StringBuilder();
        report.AppendLine("Endbar macOS diagnostics");
        report.AppendLine("========================");

        SettingsStore.Load();
        var settings = SettingsStore.Current;

        report.AppendLine($"runtime      : {RuntimeInformation.OSDescription} / {RuntimeInformation.OSArchitecture}");
        report.AppendLine($"framework    : {RuntimeInformation.FrameworkDescription}");
        report.AppendLine($"data dir     : {AppPaths.DataDir}");
        report.AppendLine($"settings     : style={settings.Style} size={settings.Size} edge={settings.Edge} " +
                          $"autohide={settings.AutoHide} magnify={settings.Magnification} widgets={settings.Widgets.Count}");
        report.AppendLine($"widgets      : {string.Join(", ", settings.Widgets.Select(w => w.Id))}");
        report.AppendLine();

        var antigravity = AntigravityUsage.I;
        var cli = AntigravityUsage.FindCli();
        report.AppendLine($"agy cli      : {(cli is null ? "not found" : cli)}");
        antigravity.Poll(true);
        WaitUntil(() => !antigravity.Snapshot.Status.StartsWith("Checking", StringComparison.Ordinal), 20);
        var antigravitySnapshot = antigravity.Snapshot;
        report.AppendLine($"antigravity  : {antigravitySnapshot.Status} ({antigravitySnapshot.Rows.Count} rows)");
        foreach (var row in antigravitySnapshot.Rows)
        {
            report.AppendLine($"               {row.Id,-24} {row.RemainingPercent,6:0.0}%  reset {row.ResetAt:u}");
        }

        var claude = ClaudeUsage.I;
        claude.Poll(true);
        WaitUntil(() => claude.Snapshot.FetchedAt > DateTime.MinValue, 12);
        var claudeSnapshot = claude.Snapshot;
        report.AppendLine($"claude       : ok={claudeSnapshot.Ok} source={claudeSnapshot.Source} plan={claudeSnapshot.Plan} " +
                          $"session={claudeSnapshot.SessionPercent:0}% weekly={claudeSnapshot.WeeklyPercent:0}% " +
                          $"error={claudeSnapshot.Error ?? "-"}");

        var chatgpt = ChatGptUsage.I;
        chatgpt.Poll(true);
        WaitUntil(() => chatgpt.Snapshot.FetchedAt > DateTime.MinValue, 12);
        var chatgptSnapshot = chatgpt.Snapshot;
        report.AppendLine($"chatgpt      : ok={chatgptSnapshot.Ok} plan={chatgptSnapshot.Plan} " +
                          $"primary={chatgptSnapshot.PrimaryPercent:0}% secondary={chatgptSnapshot.SecondaryPercent:0}% " +
                          $"error={chatgptSnapshot.Error ?? "-"}");

        var opencode = OpenCodeGoUsage.I;
        opencode.Poll(true);
        WaitUntil(() => opencode.Snapshot.FetchedAt > DateTime.MinValue, 12);
        var opencodeSnapshot = opencode.Snapshot;
        report.AppendLine($"opencode     : ok={opencodeSnapshot.Ok} rolling={opencodeSnapshot.RollingPercent:0}% " +
                          $"weekly={opencodeSnapshot.WeeklyPercent:0}% monthly={opencodeSnapshot.MonthlyPercent:0}% " +
                          $"error={opencodeSnapshot.Error ?? "-"}");
        report.AppendLine();

        var system = MacSystemService.I;
        system.Poll();
        system.Poll();
        system.PollMemory();
        system.PollBattery();
        system.PollNetwork();
        report.AppendLine($"cpu          : {system.CpuPercent:0}% load {system.Load1:0.00}");
        report.AppendLine($"memory       : {system.RamUsedGb:0.0} / {system.RamTotalGb:0} GB ({system.RamPercent:0}%)");
        report.AppendLine($"battery      : {system.BatteryPercent}% charging={system.BatteryCharging} ac={system.BatteryOnAc} {system.BatteryTime}");

        var screenTime = MacScreenTimeService.I;
        screenTime.Poll();
        report.AppendLine($"screen time  : active {MacScreenTimeService.Format(screenTime.ActiveToday)} idle " +
                          $"{(screenTime.Available ? MacScreenTimeService.Format(screenTime.Idle) : "unknown")}");

        var wifi = MacWifiService.I;
        wifi.Poll();
        report.AppendLine($"wifi         : device={wifi.Device} on={wifi.Powered} network={wifi.Network}");

        var volume = MacVolumeService.I;
        volume.Poll();
        report.AppendLine($"volume       : {(volume.Available ? volume.Volume + "%" : "unavailable")} muted={volume.Muted}");

        var appearance = MacAppearanceService.I;
        appearance.Poll();
        report.AppendLine($"appearance   : {(appearance.Known ? (appearance.IsDark ? "dark" : "light") : "unknown")} {appearance.Status}");

        var media = MacMediaService.I;
        media.Poll();
        report.AppendLine($"media        : {(media.Current is null ? media.Status : media.Current.Title + " — " + media.Current.Artist)}");

        var recents = MacRecents.Scan(3);
        report.AppendLine($"recent files : {recents.Count} newest={recents.FirstOrDefault()?.Name ?? "-"}");
        report.AppendLine();

        var weather = Endbar.UI.Widgets.WeatherService.I;
        weather.Poll();
        WaitUntil(() => weather.IsLive, 12);
        report.AppendLine(weather.IsLive
            ? $"weather      : {weather.City} {weather.TempC:0.#}C code={weather.Code} (live)"
            : "weather      : unavailable (no fresh fetch)");

        var calendar = MacCalendarService.I;
        calendar.Refresh(true);
        WaitUntil(() => calendar.Events.Count > 0 || settings.Calendars.Count == 0, 12);
        report.AppendLine($"calendar     : feeds={settings.Calendars.Count} events={calendar.Events.Count}");

        Console.Out.Write(report.ToString());
        Console.Out.Flush();
        return 0;
    }

    private static void WaitUntil(Func<bool> condition, int seconds)
    {
        var until = DateTime.UtcNow.AddSeconds(Math.Max(1, seconds));
        while (DateTime.UtcNow < until && !condition()) Thread.Sleep(150);
    }
}
