using System.Runtime.InteropServices;
using System.Text;

namespace Endbar.Core;

/// <summary>One top-level window that would appear in Alt-Tab / the Windows taskbar.</summary>
public sealed class AppWindow
{
    public IntPtr Hwnd { get; init; }
    public string Title { get; init; } = "";
    public string ExePath { get; init; } = "";
    public bool Minimized { get; init; }
}

/// <summary>Enumerates real app windows (taskbar rules) and activates/closes them.</summary>
public static class WindowService
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOOLWINDOW = 0x80;
    private const int WS_EX_APPWINDOW = 0x40000;
    private const int GW_OWNER = 4;
    private const int DWMWA_CLOAKED = 14;
    private const uint WM_CLOSE = 0x0010;
    private const int SW_RESTORE = 9;

    private delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr h, int idx);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowTextLength(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr h, StringBuilder sb, int max);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] private static extern bool AllowSetForegroundWindow(int pid);
    [DllImport("user32.dll")] private static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
    [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int value, int size);
    [DllImport("kernel32.dll")] private static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern bool QueryFullProcessImageName(IntPtr proc, uint flags, StringBuilder sb, ref int size);

    private static readonly Dictionary<uint, string> PathCache = new();
    private static readonly uint OwnPid = (uint)Environment.ProcessId;

    public static List<AppWindow> Snapshot()
    {
        var list = new List<AppWindow>();
        try
        {
            EnumWindows((h, _) =>
            {
                try
                {
                    if (!IsWindowVisible(h)) return true;
                    int ex = GetWindowLong(h, GWL_EXSTYLE);
                    bool owned = GetWindow(h, GW_OWNER) != IntPtr.Zero;
                    if ((ex & WS_EX_TOOLWINDOW) != 0 && (ex & WS_EX_APPWINDOW) == 0) return true;
                    if (owned && (ex & WS_EX_APPWINDOW) == 0) return true;
                    if (DwmGetWindowAttribute(h, DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0) return true;
                    int len = GetWindowTextLength(h);
                    if (len <= 0) return true;
                    GetWindowThreadProcessId(h, out uint pid);
                    if (pid == OwnPid) return true;
                    var sb = new StringBuilder(len + 1);
                    GetWindowText(h, sb, sb.Capacity);
                    list.Add(new AppWindow
                    {
                        Hwnd = h,
                        Title = sb.ToString(),
                        ExePath = PathOf(pid),
                        Minimized = IsIconic(h)
                    });
                }
                catch { }
                return true;
            }, IntPtr.Zero);
        }
        catch { }
        return list;
    }

    /// <summary>Windows belonging to the app whose executable is <paramref name="exePath"/>.</summary>
    public static List<AppWindow> For(IEnumerable<AppWindow> all, string exePath)
    {
        if (string.IsNullOrWhiteSpace(exePath)) return new List<AppWindow>();
        return all.Where(w => string.Equals(w.ExePath, exePath, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    /// <summary>Top-most (z-order first) window whose process is one of the given exe names.</summary>
    public static AppWindow? FirstWindowOf(IEnumerable<string> exeNames)
    {
        var set = new HashSet<string>(exeNames, StringComparer.OrdinalIgnoreCase);
        return Snapshot().FirstOrDefault(w =>
            set.Contains(System.IO.Path.GetFileNameWithoutExtension(w.ExePath)));
    }

    public static void Activate(IntPtr hwnd)
    {
        try
        {
            if (IsIconic(hwnd)) ShowWindow(hwnd, SW_RESTORE);
            SetForegroundWindow(hwnd);
        }
        catch { }
    }

    /// <summary>Lets the next process we start take the foreground (browser, app).</summary>
    public static void AllowForeground()
    {
        try { AllowSetForegroundWindow(-1); } catch { }
    }

    public static void Close(IntPtr hwnd)
    {
        try { PostMessage(hwnd, WM_CLOSE, IntPtr.Zero, IntPtr.Zero); } catch { }
    }

    private static string PathOf(uint pid)
    {
        lock (PathCache)
        {
            if (PathCache.TryGetValue(pid, out var cached)) return cached;
            if (PathCache.Count > 512) PathCache.Clear();
        }
        string path = "";
        var h = OpenProcess(0x1000 /* PROCESS_QUERY_LIMITED_INFORMATION */, false, pid);
        if (h != IntPtr.Zero)
        {
            try
            {
                var sb = new StringBuilder(1024);
                int size = sb.Capacity;
                if (QueryFullProcessImageName(h, 0, sb, ref size)) path = sb.ToString();
            }
            finally { CloseHandle(h); }
        }
        lock (PathCache) PathCache[pid] = path;
        return path;
    }
}
