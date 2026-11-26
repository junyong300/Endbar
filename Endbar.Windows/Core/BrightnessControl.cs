using System.Management;

namespace Endbar.Core;

public static class BrightnessControl
{
    public static int? Get()
    {
        try
        {
            using var s = new ManagementObjectSearcher(@"root\WMI", "SELECT CurrentBrightness FROM WmiMonitorBrightness");
            foreach (ManagementObject mo in s.Get()) return Convert.ToInt32(mo["CurrentBrightness"]);
        }
        catch { }
        return null;
    }

    public static void Set(int percent)
    {
        try
        {
            using var s = new ManagementObjectSearcher(@"root\WMI", "SELECT * FROM WmiMonitorBrightnessMethods");
            foreach (ManagementObject mo in s.Get())
            {
                mo.InvokeMethod("WmiSetBrightness", new object[] { 1, percent });
            }
        }
        catch { }
    }
}
