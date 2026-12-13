using System.IO;
using System.Diagnostics;
using System.Management;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace Endbar.Core;

public sealed class ProcInfo
{
    public int Pid { get; set; }
    public string Name { get; set; } = "";
    public double CpuPercent { get; set; }
    public long MemBytes { get; set; }
    public double MemPercent { get; set; }
}

public sealed class BatteryInfo
{
    public bool HasBattery { get; set; }
    public int Percent { get; set; }
    public bool Charging { get; set; }
    public bool AcOnline { get; set; }
    public int MinutesLeft { get; set; }
}

public sealed class NetInfo
{
    public double Down { get; set; }
    public double Up { get; set; }
    public bool Online { get; set; }
    public bool IsWifi { get; set; }
    public string Interface { get; set; } = "";
    public string? Ssid { get; set; }
    public bool Ethernet { get; set; }
}

public sealed class DriveInfo2
{
    public string Name { get; set; } = "C:";
    public string Label { get; set; } = "";
    public long Total { get; set; }
    public long Free { get; set; }
    public double Percent => Total > 0 ? (Total - Free) * 100.0 / Total : 0;
}

/// <summary>Polls everything the system widgets need, once a second.</summary>
public sealed class SystemMonitor : IDisposable
{
    private readonly DispatcherTimer _timer;
    private ulong _prevIdle, _prevKernel, _prevUser;
    private long _prevRx, _prevTx;
    private readonly Dictionary<int, TimeSpan> _prevProcCpu = new();
    private DateTime _prevProcSample = DateTime.UtcNow;
    private readonly List<ProcInfo> _topCpu = new();
    private readonly List<ProcInfo> _topMem = new();
    private readonly Queue<(double rx, double tx)> _netHistory = new();
    private double _prevLoad;
    private int _tick;

    public double CpuLoad { get; private set; }
    public double CpuTemp { get; private set; }
    public string CpuName { get; private set; } = "";
    public int CpuCores { get; private set; }
    public double MemPercent { get; private set; }
    public long MemTotal { get; private set; }
    public long MemUsed { get; private set; }
    public BatteryInfo Battery { get; private set; } = new();
    public NetInfo Net { get; private set; } = new();
    public List<DriveInfo2> Drives { get; private set; } = new();
    public IReadOnlyList<ProcInfo> TopCpu => _topCpu;
    public IReadOnlyList<ProcInfo> TopMem => _topMem;
    public List<(string Label, double Value)> Sensors { get; private set; } = new();
    public List<double> CpuHistory { get; } = new();
    public List<double> NetHistory => _netHistory.Select(x => x.rx).ToList();
    public string Hostname { get; private set; } = "";
    public TimeSpan Uptime { get; private set; }

    public event Action? Updated;

    public SystemMonitor()
    {
        Hostname = Environment.MachineName;
        CpuCores = Environment.ProcessorCount;
        Apply(Read(slow: true));
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => Tick();
        _timer.Start();
    }

    /// <summary>One round of readings. Null means "not read this time" or "could not be read".</summary>
    private sealed class Sample
    {
        public double CpuLoad;
        public MEMORYSTATUSEX? Memory;
        public BatteryInfo Battery = new();
        public NetInfo Net = new();
        public string? CpuName;
        public List<DriveInfo2>? Drives;
        public List<(string Label, double Value)>? Sensors;
        public double SensorMax;
    }

    /// <summary>Everything slow. Runs off the UI thread, where the network, WMI and drive queries
    /// cost 13-60 ms and dropped animation frames; touches no state the UI reads.</summary>
    private Sample Read(bool slow)
    {
        var sample = new Sample { CpuLoad = CpuLoadNow(), Battery = BatteryNow(), Net = NetNow() };
        var mem = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
        if (GlobalMemoryStatusEx(ref mem)) sample.Memory = mem;
        if (slow) ReadSlow(sample);
        return sample;
    }

    private static void ReadSlow(Sample sample)
    {
        try
        {
            sample.CpuName = GetWmi("Win32_Processor", "Name") ?? "";
            var drives = new List<DriveInfo2>();
            foreach (var d in DriveInfo.GetDrives())
            {
                if (d.DriveType is DriveType.Fixed or DriveType.Removable && d.IsReady)
                {
                    drives.Add(new DriveInfo2
                    {
                        Name = d.Name.TrimEnd('\\'),
                        Label = d.VolumeLabel ?? "",
                        Total = d.TotalSize,
                        Free = d.AvailableFreeSpace
                    });
                }
            }
            sample.Drives = drives;
        }
        catch { }
        ReadSensors(sample);
    }

    private static void ReadSensors(Sample sample)
    {
        var sensors = sample.Sensors = new List<(string Label, double Value)>();
        double best = 0;
        try
        {
            using var searcher = new ManagementObjectSearcher(@"root\WMI", "SELECT * FROM MSAcpi_ThermalZoneTemperature");
            foreach (ManagementObject mo in searcher.Get())
            {
                var raw = Convert.ToDouble(mo["CurrentTemperature"]);
                var c = raw / 10.0 - 273.15;
                if (c is > 0 and < 130)
                {
                    var name = mo["InstanceName"]?.ToString() ?? "Sensor";
                    sensors.Add((ShortSensor(name), Math.Round((double)c)));
                    if (c > best) best = c;
                }
            }
        }
        catch { }
        if (sensors.Count <= 1)
        {
            try
            {
                using var searcher = new ManagementObjectSearcher(@"root\WMI", "SELECT * FROM MSAcpi_ThermalZoneTemperature");
                foreach (ManagementObject mo in searcher.Get())
                {
                    var raw = Convert.ToDouble(mo["CurrentTemperature"]);
                    var c = raw / 10.0 - 273.15;
                    if (c is > 0 and < 130)
                    {
                        sensors.Add(("CPU", Math.Round((double)c)));
                        best = Math.Max(best, c);
                    }
                }
            }
            catch { }
        }
        sample.SensorMax = best;
    }

    private static string ShortSensor(string s)
    {
        var t = s.Replace("ACPI\\ThermalZone\\", "").Replace("_0", "").Trim();
        return string.IsNullOrWhiteSpace(t) ? "CPU" : t.Length > 14 ? t[..14] : t;
    }

    private static string? GetWmi(string cls, string prop)
    {
        try
        {
            using var s = new ManagementObjectSearcher($"SELECT {prop} FROM {cls}");
            foreach (ManagementObject mo in s.Get()) return mo[prop]?.ToString();
        }
        catch { }
        return null;
    }

    private bool _reading;

    private async void Tick()
    {
        if (_reading) return;   // a slow round is still out; never run two at once
        _reading = true;
        try
        {
            _tick++;
            bool slow = _tick % 5 == 0;
            Apply(await Task.Run(() => Read(slow)));
        }
        catch { }
        finally { _reading = false; }
    }

    private void Apply(Sample sample)
    {
        CpuLoad = sample.CpuLoad;
        CpuHistory.Add(CpuLoad);
        if (CpuHistory.Count > 60) CpuHistory.RemoveAt(0);

        if (sample.Memory is { } mem)
        {
            MemTotal = (long)mem.ullTotalPhys;
            MemUsed = (long)(mem.ullTotalPhys - mem.ullAvailPhys);
            MemPercent = mem.dwMemoryLoad;
        }

        Battery = sample.Battery;
        Net = sample.Net;
        _netHistory.Enqueue((Net.Down, Net.Up));
        while (_netHistory.Count > 60) _netHistory.Dequeue();

        if (sample.CpuName != null) CpuName = sample.CpuName;
        if (sample.Drives != null) Drives = sample.Drives;
        if (sample.Sensors != null) Sensors = sample.Sensors;
        if (sample.SensorMax > 0) CpuTemp = Math.Round(sample.SensorMax);

        Uptime = TimeSpan.FromMilliseconds(Environment.TickCount64);
        Updated?.Invoke();
    }

    private double CpuLoadNow()
    {
        if (!GetSystemTimes(out var idle, out var kernel, out var user)) return _prevLoad;
        ulong i = ToUlong(idle), k = ToUlong(kernel), u = ToUlong(user);
        double idleDelta = i - _prevIdle;
        double totalDelta = (k - _prevKernel) + (u - _prevUser);
        _prevIdle = i; _prevKernel = k; _prevUser = u;
        if (totalDelta <= 0) return _prevLoad;
        return _prevLoad = Math.Round(Math.Clamp((1 - idleDelta / totalDelta) * 100, 0, 100));
    }

    private static ulong ToUlong(FILETIME f) => ((ulong)f.dwHighDateTime << 32) | f.dwLowDateTime;

    private BatteryInfo BatteryNow()
    {
        var s = new SYSTEM_POWER_STATUS();
        if (!GetSystemPowerStatus(ref s)) return new BatteryInfo();
        int pct = s.BatteryLifePercent == 255 ? 0 : s.BatteryLifePercent;
        return new BatteryInfo
        {
            HasBattery = s.BatteryFlag != 128,
            Percent = pct,
            Charging = (s.BatteryFlag & 8) != 0,
            AcOnline = s.ACLineStatus == 1,
            MinutesLeft = s.BatteryLifeTime == -1 ? 0 : s.BatteryLifeTime / 60
        };
    }

    private NetInfo NetNow()
    {
        double rx = 0, tx = 0;
        bool wifi = false, eth = false;
        string name = "";
        foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (ni.OperationalStatus != OperationalStatus.Up) continue;
            if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
            try
            {
                var st = ni.GetIPStatistics();
                rx += st.BytesReceived;
                tx += st.BytesSent;
            }
            catch { }
            if (ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211) { wifi = true; name = ni.Name; }
            if (ni.NetworkInterfaceType == NetworkInterfaceType.Ethernet) { eth = true; if (name.Length == 0) name = ni.Name; }
        }
        double dRx = Math.Max(0, rx - _prevRx);
        double dTx = Math.Max(0, tx - _prevTx);
        _prevRx = (long)rx; _prevTx = (long)tx;
        return new NetInfo
        {
            Down = dRx,
            Up = dTx,
            Online = wifi || eth,
            IsWifi = wifi,
            Ethernet = eth,
            Interface = name
        };
    }

    public void SampleProcesses()
    {
        try
        {
            var now = DateTime.UtcNow;
            var elapsed = (now - _prevProcSample).TotalMilliseconds;
            if (elapsed < 500) return;
            _prevProcSample = now;
            var list = new List<ProcInfo>();
            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    if (p.Id <= 4 || p.Id == Environment.ProcessId) continue;
                    var cpu = p.TotalProcessorTime;
                    double pct = 0;
                    if (_prevProcCpu.TryGetValue(p.Id, out var prev))
                        pct = Math.Clamp((cpu - prev).TotalMilliseconds / (elapsed * Environment.ProcessorCount) * 100, 0, 100.0 * Environment.ProcessorCount);
                    _prevProcCpu[p.Id] = cpu;
                    long mem = p.WorkingSet64;
                    if (mem < 8 * 1024 * 1024) continue;
                    list.Add(new ProcInfo
                    {
                        Pid = p.Id,
                        Name = p.ProcessName,
                        CpuPercent = Math.Round(pct, 1),
                        MemBytes = mem,
                        MemPercent = MemTotal > 0 ? Math.Round(mem * 100.0 / MemTotal, 1) : 0
                    });
                }
                catch { }
                finally { p.Dispose(); }
            }
            _topCpu.Clear();
            _topCpu.AddRange(list.OrderByDescending(x => x.CpuPercent).Take(10));
            _topMem.Clear();
            _topMem.AddRange(list.OrderByDescending(x => x.MemBytes).Take(10));
        }
        catch { }
    }

    public void Dispose() => _timer.Stop();

    // ---------------- interop ----------------
    [StructLayout(LayoutKind.Sequential)]
    private struct FILETIME { public uint dwLowDateTime; public uint dwHighDateTime; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength, dwMemoryLoad;
        public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SYSTEM_POWER_STATUS
    {
        public byte ACLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag;
        public int BatteryLifeTime;
        public int BatteryFullLifeTime;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX buffer);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemPowerStatus(ref SYSTEM_POWER_STATUS status);
}



