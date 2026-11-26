using System.Windows.Media;
using Endbar.Core.Native;

namespace Endbar.Core;

public sealed class ToggleService
{
    public bool Wifi { get; private set; }
    public bool Bluetooth { get; private set; }
    public bool Airplane { get; private set; }
    public bool Hotspot { get; private set; }
    public bool NightLight { get; private set; }
    public bool DarkMode { get; private set; }
    public bool Dnd { get; private set; }
    public bool Ethernet { get; private set; }
    public bool EnergySaver { get; private set; }
    public bool Microphone { get; private set; } = true;
    public bool Camera { get; private set; } = true;
    public bool KeepAwake { get; private set; }
    public bool DesktopIcons { get; private set; } = true;

    public int Volume { get; private set; } = 50;
    public bool Muted { get; private set; }
    public int? Brightness { get; private set; }

    public event Action? Changed;

    public ToggleService()
    {
        Refresh();
    }

    public void Refresh()
    {
        try
        {
            DarkMode = ReadReg(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme") == 0;
            NightLight = false;
            Dnd = ReadReg(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings", "NOC_GLOBAL_SETTING_TOASTS_ENABLED") == 0;
        }
        catch { }
        Changed?.Invoke();
    }

    public void SetDarkMode(bool on)
    {
        WriteReg(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", on ? 0 : 1);
        WriteReg(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", on ? 0 : 1);
        DarkMode = on;
        Changed?.Invoke();
    }

    public void SetDnd(bool on)
    {
        WriteReg(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings", "NOC_GLOBAL_SETTING_TOASTS_ENABLED", on ? 0 : 1);
        Dnd = on;
        Changed?.Invoke();
    }

    public void SetKeepAwake(bool on)
    {
        KeepAwake = on;
        if (on) SetThreadExecutionState(ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED);
        else SetThreadExecutionState(ES_CONTINUOUS);
        Changed?.Invoke();
    }

    public void SetVolume(int value)
    {
        Volume = Math.Clamp(value, 0, 100);
        VolumeControl.SetVolume(Volume / 100.0);
        Changed?.Invoke();
    }

    public void SetMuted(bool muted)
    {
        Muted = muted;
        VolumeControl.SetMuted(muted);
        Changed?.Invoke();
    }

    public void SetBrightness(int percent)
    {
        Brightness = Math.Clamp(percent, 0, 100);
        BrightnessControl.Set(Brightness.Value);
        Changed?.Invoke();
    }

    private const uint ES_CONTINUOUS = 0x80000000;
    private const uint ES_SYSTEM_REQUIRED = 0x00000001;
    private const uint ES_DISPLAY_REQUIRED = 0x00000002;

    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern uint SetThreadExecutionState(uint flags);

    private static int? ReadReg(string path, string name)
    {
        try
        {
            var value = Microsoft.Win32.Registry.GetValue(path, name, null);
            if (value is int i) return i;
            if (value is byte[] bytes && bytes.Length > 0) return 1;
            return null;
        }
        catch { }
        return null;
    }

    private static void WriteReg(string path, string name, int value)
    {
        try
        {
            var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(path.Replace("HKEY_CURRENT_USER\\", ""));
            key?.SetValue(name, value, Microsoft.Win32.RegistryValueKind.DWord);
        }
        catch { }
    }
}

