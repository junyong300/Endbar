using System.Runtime.InteropServices;
using System.Windows.Automation;

namespace Endbar.Core;

/// <summary>
/// Opens Windows' own "Show hidden icons" tray panel by pressing the taskbar's chevron button
/// through UI Automation, so the real tray icons (menus, badges) behave exactly as usual.
/// </summary>
public static class TrayOverflow
{
    [DllImport("user32.dll")] private static extern IntPtr FindWindow(string? cls, string? win);

    public static void Open()
    {
        // UIA calls into Explorer can take a moment; keep them off the UI thread.
        Task.Run(() =>
        {
            try
            {
                var tray = FindWindow("Shell_TrayWnd", null);
                if (tray == IntPtr.Zero) { App.Log("tray: no Shell_TrayWnd"); return; }
                var root = AutomationElement.FromHandle(tray);
                var cond = new AndCondition(
                    new PropertyCondition(AutomationElement.AutomationIdProperty, "SystemTrayIcon"),
                    new PropertyCondition(AutomationElement.ClassNameProperty, "SystemTray.NormalButton"));
                // the chevron is the first normal tray button in tree order
                var chevron = root.FindFirst(TreeScope.Descendants, cond);
                if (chevron == null) { App.Log("tray: chevron not found"); return; }
                if (chevron.TryGetCurrentPattern(InvokePattern.Pattern, out var inv))
                    ((InvokePattern)inv).Invoke();
                else if (chevron.TryGetCurrentPattern(TogglePattern.Pattern, out var tog))
                    ((TogglePattern)tog).Toggle();
                else App.Log("tray: chevron has no invoke pattern");
            }
            catch (Exception ex) { App.Log("tray: " + ex.Message); }
        });
    }
}
