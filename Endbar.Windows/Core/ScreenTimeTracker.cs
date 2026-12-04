using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Media;
using Endbar.Core;

namespace Endbar.Core;

public sealed class AppUsage
{
    public string Name { get; set; } = "";
    public string? Path { get; set; }
    public int Seconds { get; set; }
    public ImageSource? Icon { get; set; }
}

/// <summary>How long each app was in the foreground, today and this week.</summary>
public sealed class ScreenTimeTracker
{
    private string _lastApp = "";
    private DateTime _lastSample = DateTime.MinValue;
    private readonly Dictionary<string, int> _today = new();
    private readonly int[] _hours = new int[24];
    private DateTime _day = DateTime.Today;

    public int TodaySeconds => _today.Values.Sum();
    public IReadOnlyDictionary<string, int> TodayApps => _today;
    public IReadOnlyList<int> HourBuckets => _hours;
    public string CurrentApp => _lastApp;

    public IReadOnlyList<(string Name, int Seconds)> TopApps =>
        _today.OrderByDescending(kv => kv.Value).Take(12).Select(kv => (kv.Key, kv.Value)).ToList();

    public void Poll()
    {
        var now = DateTime.Now;
        if ((now - _lastSample).TotalSeconds < 1) return;
        _lastSample = now;
        if (now.Date != _day)
        {
            _day = now.Date;
            _today.Clear();
            Array.Clear(_hours);
        }
        try
        {
            var hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero) return;
            GetWindowThreadProcessId(hwnd, out var pid);
            if (pid == 0) return;
            var proc = Process.GetProcessById((int)pid);
            var name = proc.ProcessName;
            if (name is "endbar" or "Idle" or "") return;
            if (name == _lastApp)
            {
                _today[name] = _today.GetValueOrDefault(name) + 1;
                _hours[now.Hour] += 1;
            }
            else _lastApp = name;
        }
        catch { }
    }

    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
}
