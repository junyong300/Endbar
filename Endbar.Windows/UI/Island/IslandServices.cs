using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
using Endbar.Core;
using Endbar.Core.Native;

namespace Endbar.UI.Island;

/// <summary>One clipboard entry, with the kind of "smart action" it supports.</summary>
public sealed class ClipItem
{
    public string Text { get; set; } = "";
    public DateTime At { get; set; } = DateTime.Now;
    public bool Pinned { get; set; }
    /// <summary>text | link | color | email | code</summary>
    public string Kind { get; set; } = "text";

    public string Preview => Text.Replace("\r", " ").Replace("\n", " ").Trim();
    public string Subtitle => Kind switch
    {
        "link" => "link",
        "color" => "colour",
        "email" => "email",
        "code" => Math.Max(1, Text.Split('\n').Length) + " lines",
        _ => Text.Length + " chars"
    };
}

/// <summary>Clipboard history for the island. Polls on the UI thread (STA-safe) and keeps a
/// searchable, pinnable list on disk.</summary>
public sealed class ClipboardHistory
{
    private static ClipboardHistory? _instance;
    public static ClipboardHistory I => _instance ??= new ClipboardHistory();

    private readonly List<ClipItem> _items = new();
    private readonly DispatcherTimer _timer;
    private string _lastSeen = "";
    private bool _paused;
    private DateTime _lastSave = DateTime.MinValue;

    private static string FilePath => Path.Combine(AppPaths.DataDir, "island-clipboard.json");
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = false };

    public IReadOnlyList<ClipItem> Items => _items;
    public event Action? Changed;

    public ClipboardHistory()
    {
        Load();
        _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(600) };
        _timer.Tick += (_, _) => Poll();
        _timer.Start();
    }

    private void Poll()
    {
        if (_paused) return;
        try
        {
            if (!Clipboard.ContainsText()) return;
            var text = Clipboard.GetText();
            if (string.IsNullOrWhiteSpace(text) || text.Length > 40_000) return;
            if (text == _lastSeen) return;
            _lastSeen = text;
            Add(text);
        }
        catch
        {
            // the clipboard is locked by another process for a moment; the next tick retries
        }
    }

    public void Add(string text, bool pinned = false)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        var existing = _items.FirstOrDefault(i => i.Text == text);
        if (existing != null)
        {
            existing.At = DateTime.Now;
            _items.Remove(existing);
            _items.Insert(0, existing);
        }
        else
        {
            _items.Insert(0, new ClipItem { Text = text, At = DateTime.Now, Pinned = pinned, Kind = Classify(text) });
            // Keep pins and the newest 80 unpinned entries.
            var keep = _items.Where(i => i.Pinned).Concat(_items.Where(i => !i.Pinned).Take(80)).ToList();
            _items.Clear();
            _items.AddRange(keep);
        }
        Save();
        Changed?.Invoke();
    }

    public void Copy(ClipItem item)
    {
        try
        {
            _paused = true;
            Clipboard.SetText(item.Text);
            _lastSeen = item.Text;
            _paused = false;
            item.At = DateTime.Now;
            _items.Remove(item);
            _items.Insert(0, item);
            Save();
            Changed?.Invoke();
        }
        catch { _paused = false; }
    }

    /// <summary>Copy and paste into the window the user is working in.</summary>
    public void PasteInto(ClipItem item)
    {
        try
        {
            _paused = true;
            Clipboard.SetText(item.Text);
            _lastSeen = item.Text;
        }
        finally { _paused = false; }
        SendPaste();
    }

    private static void SendPaste()
    {
        try
        {
            var inputs = new[]
            {
                new INPUT { type = 1, u = new INPUTUNION { ki = new KEYBDINPUT { wVk = 0x11 } } },
                new INPUT { type = 1, u = new INPUTUNION { ki = new KEYBDINPUT { wVk = 0x56 } } },
                new INPUT { type = 1, u = new INPUTUNION { ki = new KEYBDINPUT { wVk = 0x56, dwFlags = 2 } } },
                new INPUT { type = 1, u = new INPUTUNION { ki = new KEYBDINPUT { wVk = 0x11, dwFlags = 2 } } }
            };
            Core.Native.Win32.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
        }
        catch { }
    }

    public void TogglePin(ClipItem item)
    {
        item.Pinned = !item.Pinned;
        Save();
        Changed?.Invoke();
    }

    public void Delete(ClipItem item)
    {
        _items.Remove(item);
        Save();
        Changed?.Invoke();
    }

    public void Clear()
    {
        _items.RemoveAll(i => !i.Pinned);
        Save();
        Changed?.Invoke();
    }

    public IEnumerable<ClipItem> Search(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return _items;
        var terms = query.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return _items.Where(i => terms.All(t => i.Text.Contains(t, StringComparison.OrdinalIgnoreCase)));
    }

    private static string Classify(string text)
    {
        var trimmed = text.Trim();
        if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            return "link";
        if (trimmed.Length is 4 or 7 && trimmed[0] == '#' && trimmed.Skip(1).All(Uri.IsHexDigit)) return "color";
        if (trimmed.Contains('@') && !trimmed.Contains(' ') && trimmed.Contains('.')) return "email";
        if (text.Contains('\n') || trimmed.EndsWith(';') || trimmed.EndsWith('}') || trimmed.StartsWith('{')) return "code";
        return "text";
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return;
            var list = JsonSerializer.Deserialize<List<ClipItem>>(File.ReadAllText(FilePath), Json);
            if (list != null) _items.AddRange(list);
        }
        catch { }
    }

    private void Save()
    {
        if ((DateTime.UtcNow - _lastSave).TotalMilliseconds < 800) return;
        try
        {
            Directory.CreateDirectory(AppPaths.DataDir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(_items.Take(100).ToList(), Json));
            _lastSave = DateTime.UtcNow;
        }
        catch { }
    }
}

/// <summary>One file parked on the island shelf.</summary>
public sealed class ShelfItem
{
    public string Path { get; set; } = "";
    public string Name { get; set; } = "";
    public bool IsDir { get; set; }
    public DateTime Added { get; set; } = DateTime.Now;

    public System.Windows.Media.ImageSource? Icon => Core.Native.IconUtil.FromFile(Path, 40);
}

/// <summary>The File Shelf: drop files on the island, drag them back out later.</summary>
public sealed class FileShelf
{
    private static FileShelf? _instance;
    public static FileShelf I => _instance ??= new FileShelf();

    private readonly List<ShelfItem> _items = new();
    private static string FilePath => Path.Combine(AppPaths.DataDir, "island-shelf.json");

    public IReadOnlyList<ShelfItem> Items => _items;
    public event Action? Changed;

    public FileShelf() => Load();

    public int Add(IEnumerable<string> paths)
    {
        int added = 0;
        foreach (var path in paths)
        {
            try
            {
                if (!File.Exists(path) && !Directory.Exists(path)) continue;
                if (_items.Any(i => string.Equals(i.Path, path, StringComparison.OrdinalIgnoreCase))) continue;
                _items.Insert(0, new ShelfItem
                {
                    Path = path,
                    Name = System.IO.Path.GetFileName(path),
                    IsDir = Directory.Exists(path)
                });
                added++;
            }
            catch { }
        }
        if (added > 0) { Save(); Changed?.Invoke(); }
        return added;
    }

    public void Remove(ShelfItem item)
    {
        _items.Remove(item);
        Save();
        Changed?.Invoke();
    }

    public void Clear() { _items.Clear(); Save(); Changed?.Invoke(); }

    public void Open(ShelfItem item)
    {
        try { ShellLink.Open(item.Path); } catch { }
    }

    public void Reveal(ShelfItem item)
    {
        try
        {
            var args = item.IsDir ? $"/select,\"{item.Path}\"" : $"/select,\"{item.Path}\"";
            Process.Start(new ProcessStartInfo("explorer.exe", args) { UseShellExecute = true });
        }
        catch { }
    }

    /// <summary>Begin dragging a shelf item out to Explorer / another app.</summary>
    public void BeginDrag(ShelfItem item, UIElement? source)
    {
        try
        {
            if (!File.Exists(item.Path) && !Directory.Exists(item.Path)) return;
            var data = new DataObject(DataFormats.FileDrop, new[] { item.Path });
            System.Windows.DragDrop.DoDragDrop(source ?? (DependencyObject)Application.Current.MainWindow, data, DragDropEffects.Copy | DragDropEffects.Move);
        }
        catch { }
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return;
            var list = JsonSerializer.Deserialize<List<ShelfItem>>(File.ReadAllText(FilePath));
            if (list != null) _items.AddRange(list.Where(i => File.Exists(i.Path) || Directory.Exists(i.Path)));
        }
        catch { }
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(AppPaths.DataDir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(_items, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }
}

/// <summary>Keeps the machine awake while the user asked for it.</summary>
public static class KeepAwake
{
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint SetThreadExecutionState(uint flags);

    private const uint ES_CONTINUOUS = 0x80000000;
    private const uint ES_SYSTEM_REQUIRED = 0x00000001;
    private const uint ES_DISPLAY_REQUIRED = 0x00000002;

    private static DispatcherTimer? _timer;
    public static bool Active { get; private set; }
    public static DateTime? Until { get; private set; }
    public static event Action? Changed;

    public static void Toggle(TimeSpan? duration = null)
    {
        if (Active) { Stop(); return; }
        SetThreadExecutionState(ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED);
        Active = true;
        Until = duration is { } d ? DateTime.Now + d : null;
        if (Until is not null)
        {
            _timer ??= new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _timer.Tick -= OnTick;
            _timer.Tick += OnTick;
            _timer.Start();
        }
        Changed?.Invoke();
    }

    private static void OnTick(object? sender, EventArgs e)
    {
        if (Until is { } until && DateTime.Now >= until) Stop();
    }

    public static void Stop()
    {
        SetThreadExecutionState(ES_CONTINUOUS);
        Active = false;
        Until = null;
        _timer?.Stop();
        Changed?.Invoke();
    }

    public static string Label => !Active
        ? "Keep awake"
        : Until is { } until ? "Awake · " + Math.Max(0, (int)(until - DateTime.Now).TotalMinutes) + "m" : "Awake";
}

/// <summary>Window snapping (halves, thirds, quarters) for the active window.</summary>
public static class WindowSnap
{
    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
    [DllImport("user32.dll")] private static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hwnd, int cmd);
    [DllImport("user32.dll")] private static extern IntPtr GetDesktopWindow();

    private const uint SWP_NOZORDER = 0x0004;
    private const uint SWP_NOACTIVATE = 0x0010;
    private const uint SWP_FRAMECHANGED = 0x0020;
    private const int SW_RESTORE = 9;

    public static bool Snap(SnapZone zone)
    {
        var hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero || hwnd == GetDesktopWindow()) return false;
        var monitor = MonitorFromWindow(hwnd, 2 /* nearest */);
        var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        if (!GetMonitorInfo(monitor, ref info)) return false;
        var work = info.rcWork;
        int left = work.Left, top = work.Top, right = work.Right, bottom = work.Bottom;
        int w = right - left, h = bottom - top;

        int x = left, y = top, cw = w, ch = h;
        switch (zone)
        {
            case SnapZone.LeftHalf: cw = w / 2; break;
            case SnapZone.RightHalf: x = left + w / 2; cw = w - w / 2; break;
            case SnapZone.TopHalf: ch = h / 2; break;
            case SnapZone.BottomHalf: y = top + h / 2; ch = h - h / 2; break;
            case SnapZone.TopLeft: cw = w / 2; ch = h / 2; break;
            case SnapZone.TopRight: x = left + w / 2; cw = w - w / 2; ch = h / 2; break;
            case SnapZone.BottomLeft: cw = w / 2; y = top + h / 2; ch = h - h / 2; break;
            case SnapZone.BottomRight: x = left + w / 2; y = top + h / 2; cw = w - w / 2; ch = h - h / 2; break;
            case SnapZone.LeftThird: cw = w / 3; break;
            case SnapZone.CenterThird: x = left + w / 3; cw = w / 3; break;
            case SnapZone.RightThird: x = left + 2 * w / 3; cw = w - 2 * w / 3; break;
            case SnapZone.Center: cw = (int)(w * 0.68); ch = (int)(h * 0.78); x = left + (w - cw) / 2; y = top + (h - ch) / 2; break;
            case SnapZone.Maximize: break;
        }

        ShowWindow(hwnd, SW_RESTORE);
        return SetWindowPos(hwnd, IntPtr.Zero, x, y, cw, ch, SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
    }

    /// <summary>Move the active window to the monitor to the left/right of its own.</summary>
    public static bool MoveToOtherMonitor(int direction)
    {
        var hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return false;
        if (!GetWindowRect(hwnd, out var rect)) return false;
        var screen = System.Windows.Forms.Screen.FromHandle(hwnd);
        var screens = System.Windows.Forms.Screen.AllScreens.OrderBy(s => s.Bounds.Left).ToList();
        int index = screens.IndexOf(screen);
        index = direction < 0 ? index - 1 : index + 1;
        if (index < 0 || index >= screens.Count) return false;
        var target = screens[index].WorkingArea;
        int w = Math.Min(rect.Right - rect.Left, target.Width);
        int h = Math.Min(rect.Bottom - rect.Top, target.Height);
        return SetWindowPos(hwnd, IntPtr.Zero, target.Left + (target.Width - w) / 2, target.Top + (target.Height - h) / 2, w, h,
            SWP_NOZORDER | SWP_NOACTIVATE);
    }
}

public enum SnapZone
{
    LeftHalf, RightHalf, TopHalf, BottomHalf,
    TopLeft, TopRight, BottomLeft, BottomRight,
    LeftThird, CenterThird, RightThird,
    Center, Maximize
}
