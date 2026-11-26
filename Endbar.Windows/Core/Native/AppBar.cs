using System.Runtime.InteropServices;

namespace Endbar.Core.Native;

/// <summary>
/// Registers the dock with the shell as an application desktop toolbar (the same
/// SHAppBarMessage protocol the Windows taskbar uses), so Windows takes the dock's
/// strip out of the work area and maximized windows stop at its edge instead of
/// covering it.
/// </summary>
public sealed class AppBar
{
    [StructLayout(LayoutKind.Sequential)]
    private struct APPBARDATA
    {
        public int cbSize;
        public IntPtr hWnd;
        public uint uCallbackMessage;
        public uint uEdge;
        public Win32.RECT rc;
        public IntPtr lParam;
    }

    [DllImport("shell32.dll")] private static extern UIntPtr SHAppBarMessage(uint msg, ref APPBARDATA data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern uint RegisterWindowMessage(string name);

    private const uint ABM_NEW = 0, ABM_REMOVE = 1, ABM_QUERYPOS = 2, ABM_SETPOS = 3, ABM_ACTIVATE = 6, ABM_WINDOWPOSCHANGED = 9;
    private const uint ABE_LEFT = 0, ABE_TOP = 1, ABE_RIGHT = 2, ABE_BOTTOM = 3;
    public const int ABN_POSCHANGED = 1;
    public const int WM_ACTIVATE = 0x0006;
    public const int WM_WINDOWPOSCHANGED = 0x0047;

    private readonly IntPtr _hwnd;
    private Win32.RECT? _held;

    public uint CallbackMessage { get; }
    public bool Registered { get; private set; }

    public AppBar(IntPtr hwnd)
    {
        _hwnd = hwnd;
        CallbackMessage = RegisterWindowMessage("Endbar.AppBarMessage");
    }

    private APPBARDATA Data() => new()
    {
        cbSize = Marshal.SizeOf<APPBARDATA>(),
        hWnd = _hwnd,
        uCallbackMessage = CallbackMessage
    };

    /// <summary>
    /// Reserve a strip <paramref name="thickness"/> device pixels wide/tall on the given edge of
    /// the window's monitor. Returns the strip Windows granted (already moved clear of the
    /// taskbar and any other bars), in device pixels.
    /// </summary>
    public Win32.RECT? Reserve(DockEdge edge, int thickness)
    {
        try
        {
            var data = Data();
            if (!Registered)
            {
                if (SHAppBarMessage(ABM_NEW, ref data) == UIntPtr.Zero) return null;
                Registered = true;
                _held = null;
            }
            var mon = Win32.MonitorFromWindow(_hwnd, Win32.MONITOR_DEFAULTTOPRIMARY);
            var info = new Win32.MONITORINFO { cbSize = Marshal.SizeOf<Win32.MONITORINFO>() };
            if (!Win32.GetMonitorInfo(mon, ref info)) return null;

            data.uEdge = edge switch
            {
                DockEdge.Top => ABE_TOP,
                DockEdge.Left => ABE_LEFT,
                DockEdge.Right => ABE_RIGHT,
                _ => ABE_BOTTOM
            };
            data.rc = info.rcMonitor;
            Fit(ref data.rc, edge, thickness);
            SHAppBarMessage(ABM_QUERYPOS, ref data);     // shell pushes the rect clear of other bars
            Fit(ref data.rc, edge, thickness);           // keep our thickness from the side it moved to
            if (_held is not { } held || !Same(held, data.rc))
            {
                SHAppBarMessage(ABM_SETPOS, ref data);
                _held = data.rc;
            }
            return _held;
        }
        catch { return null; }
    }

    public void Remove()
    {
        if (!Registered) return;
        try
        {
            var data = Data();
            SHAppBarMessage(ABM_REMOVE, ref data);
        }
        catch { }
        Registered = false;
        _held = null;
    }

    /// <summary>Forward the two window messages the protocol asks bars to report.</summary>
    public void OnWindowMessage(int msg)
    {
        if (!Registered) return;
        try
        {
            var data = Data();
            if (msg == WM_ACTIVATE) SHAppBarMessage(ABM_ACTIVATE, ref data);
            else if (msg == WM_WINDOWPOSCHANGED) SHAppBarMessage(ABM_WINDOWPOSCHANGED, ref data);
        }
        catch { }
    }

    private static void Fit(ref Win32.RECT rc, DockEdge edge, int thickness)
    {
        switch (edge)
        {
            case DockEdge.Top: rc.Bottom = rc.Top + thickness; break;
            case DockEdge.Left: rc.Right = rc.Left + thickness; break;
            case DockEdge.Right: rc.Left = rc.Right - thickness; break;
            default: rc.Top = rc.Bottom - thickness; break;
        }
    }

    private static bool Same(Win32.RECT a, Win32.RECT b) =>
        a.Left == b.Left && a.Top == b.Top && a.Right == b.Right && a.Bottom == b.Bottom;
}
