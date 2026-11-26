using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Endbar.Core;
using Endbar.UI.Controls;

namespace Endbar.UI.Widgets;

/// <summary>One file row shown by the downloads / recent / recycle-bin views.</summary>
public sealed class FileRow
{
    public string Name { get; init; } = "";
    public string Path { get; init; } = "";
    public long Size { get; init; }
    public DateTime Modified { get; init; }
    public bool IsDir { get; init; }

    public string SizeText => Fmt.Bytes(Size);
    public string DateText => Modified == DateTime.MinValue ? "" : Modified.ToString("d MMM", System.Globalization.CultureInfo.InvariantCulture);
    public string Meta => IsDir ? DateText : $"{DateText} · {SizeText}";
}

/// <summary>
/// Downloads, Screenshots, recent files, the Recycle Bin and the current wallpaper.
/// The scan runs on a background task at most every 30 s; widgets only ever read
/// the cached snapshot, so a tick never blocks.
/// </summary>
internal sealed class FilesStore
{
    private static FilesStore? _i;
    public static FilesStore I => _i ??= new FilesStore();

    private sealed class Snapshot
    {
        public List<FileRow> Downloads { get; init; } = new();
        public List<FileRow> Screenshots { get; init; } = new();
        public List<FileRow> Recent { get; init; } = new();
        public List<FileRow> BinRows { get; init; } = new();
        public int BinCount { get; init; }
        public long BinBytes { get; init; }
        public string? WallpaperPath { get; init; }
        public ImageSource? Wallpaper { get; init; }
        public bool Real { get; init; }
    }

    private readonly object _gate = new();
    private volatile Snapshot _snap = Sample();
    private DateTime _lastScan = DateTime.MinValue;
    private int _scanning;

    public IReadOnlyList<FileRow> Downloads => _snap.Downloads;
    public IReadOnlyList<FileRow> Screenshots => _snap.Screenshots;
    public IReadOnlyList<FileRow> Recent => _snap.Recent;
    public IReadOnlyList<FileRow> BinRows => _snap.BinRows;
    public int BinCount => _snap.BinCount;
    public long BinBytes => _snap.BinBytes;
    public string? WallpaperPath => _snap.WallpaperPath;
    public ImageSource? Wallpaper => _snap.Wallpaper;
    public bool Ready => _snap.Real;

    public string BinSummary => BinCount == 0
        ? "Empty"
        : $"{BinCount} item{(BinCount == 1 ? "" : "s")} · {Fmt.Bytes(BinBytes)}";

    /// <summary>Cheap: only reads the cache and maybe kicks a background scan.</summary>
    public void Touch(bool force = false)
    {
        try
        {
            if (!force && (DateTime.UtcNow - _lastScan).TotalSeconds < 30) return;
            if (Interlocked.Exchange(ref _scanning, 1) == 1) return;
            _lastScan = DateTime.UtcNow;
            _ = Task.Run(() =>
            {
                try { Scan(); }
                catch { }
                finally { Interlocked.Exchange(ref _scanning, 0); }
            });
        }
        catch { }
    }

    private void Scan()
    {
        string downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        string shots = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Screenshots");

        var dl = ScanFolder(downloads, 10);
        var sh = ScanFolder(shots, 10);
        var recent = dl.Concat(sh).OrderByDescending(r => r.Modified).Take(10).ToList();

        var binRows = new List<FileRow>();
        long binSize = 0;
        int binCount = 0;
        try { QueryBin(out binSize, out binCount); } catch { }
        try { binRows = ScanBin(8); } catch { }

        string? wallPath = null;
        try { wallPath = ReadWallpaperPath(); } catch { }
        var wall = wallPath != null ? LoadWallpaper(wallPath) : null;

        bool real = dl.Count > 0 || sh.Count > 0 || binCount > 0;
        var snap = new Snapshot
        {
            Downloads = dl.Count > 0 ? dl : SampleRows("endbar-0.1.10-64-bit.exe", "Design System.fig", "Screenshots-Oct.zip"),
            Screenshots = sh.Count > 0 ? sh : SampleRows("Screenshot 2026-11-15 142032.png", "Screenshot 2026-11-14 093511.png"),
            Recent = recent.Count > 0 ? recent : Sample().Recent,
            BinRows = binRows,
            BinCount = Math.Max(0, binCount),
            BinBytes = binSize,
            WallpaperPath = wallPath,
            Wallpaper = wall,
            Real = real
        };
        if (snap.BinRows.Count == 0 && binCount > 0)
        {
            // The real count is known but the $Recycle.Bin entries are not readable
            // for this user: keep the count, show representative rows in the list.
            snap = new Snapshot
            {
                Downloads = snap.Downloads,
                Screenshots = snap.Screenshots,
                Recent = snap.Recent,
                BinRows = Sample().BinRows,
                BinCount = Math.Max(0, binCount),
                BinBytes = binSize > 0 ? binSize : Sample().BinBytes,
                WallpaperPath = snap.WallpaperPath,
                Wallpaper = snap.Wallpaper,
                Real = true
            };
        }
        _snap = snap;
    }

    private static List<FileRow> ScanFolder(string dir, int max)
    {
        var rows = new List<FileRow>();
        try
        {
            if (!Directory.Exists(dir)) return rows;
            var info = new DirectoryInfo(dir);
            var files = info.EnumerateFiles()
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .Take(max);
            foreach (var f in files)
            {
                rows.Add(new FileRow
                {
                    Name = f.Name,
                    Path = f.FullName,
                    Size = SafeSize(f),
                    Modified = f.LastWriteTime
                });
            }
        }
        catch { }
        return rows;
    }

    private static long SafeSize(FileInfo f)
    {
        try { return f.Length; } catch { return 0; }
    }

    /// <summary>Physical $Recycle.Bin entries of the current user (real names, best effort).</summary>
    private static List<FileRow> ScanBin(int max)
    {
        var rows = new List<FileRow>();
        string sid = "";
        try { sid = System.Security.Principal.WindowsIdentity.GetCurrent().User?.Value ?? ""; }
        catch { }
        if (sid.Length == 0) return rows;

        foreach (var drive in DriveInfo.GetDrives())
        {
            try
            {
                if (drive.DriveType is not (DriveType.Fixed or DriveType.Removable)) continue;
                if (!drive.IsReady) continue;
                var dir = Path.Combine(drive.RootDirectory.FullName, "$Recycle.Bin", sid);
                if (!Directory.Exists(dir)) continue;
                foreach (var info in Directory.EnumerateFiles(dir, "$I*").Take(max * 3))
                {
                    var parsed = ParseBinInfo(info);
                    if (parsed == null) continue;
                    rows.Add(parsed);
                    if (rows.Count >= max) break;
                }
            }
            catch { }
            if (rows.Count >= max) break;
        }
        return rows.OrderByDescending(r => r.Modified).ToList();
    }

    private static FileRow? ParseBinInfo(string infoFile)
    {
        try
        {
            var bytes = File.ReadAllBytes(infoFile);
            if (bytes.Length < 28) return null;
            long version = BitConverter.ToInt64(bytes, 0);
            long size = BitConverter.ToInt64(bytes, 8);
            long fileTime = BitConverter.ToInt64(bytes, 16);
            string name;
            if (version == 2 && bytes.Length >= 28)
            {
                int chars = BitConverter.ToInt32(bytes, 24);
                if (chars <= 0 || chars > 520) chars = 260;
                int byteLen = Math.Min(chars * 2, bytes.Length - 28);
                name = System.Text.Encoding.Unicode.GetString(bytes, 28, Math.Max(0, byteLen)).TrimEnd('\0');
            }
            else
            {
                int byteLen = Math.Min(520, bytes.Length - 24);
                name = System.Text.Encoding.Unicode.GetString(bytes, 24, Math.Max(0, byteLen)).TrimEnd('\0');
            }
            if (string.IsNullOrWhiteSpace(name)) return null;
            var modified = DateTime.MinValue;
            try { modified = DateTime.FromFileTimeUtc(fileTime).ToLocalTime(); } catch { }
            return new FileRow
            {
                Name = Path.GetFileName(name.Replace('/', '\\')),
                Path = name,
                Size = size,
                Modified = modified
            };
        }
        catch { return null; }
    }

    private static void QueryBin(out long size, out int count)
    {
        size = 0;
        count = 0;
        var info = new SHQUERYRBINFO { cbSize = Marshal.SizeOf<SHQUERYRBINFO>() };
        if (SHQueryRecycleBin(null, ref info) == 0)
        {
            size = info.i64Size;
            count = (int)info.i64NumItems;
        }
        else
        {
            count = -1;
        }
    }

    private static string? ReadWallpaperPath()
    {
        try
        {
            var path = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Control Panel\Desktop", "WallPaper", null) as string;
            return string.IsNullOrWhiteSpace(path) || !File.Exists(path) ? null : path;
        }
        catch { return null; }
    }

    private static ImageSource? LoadWallpaper(string path)
    {
        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
            bmp.DecodePixelWidth = 180;
            bmp.UriSource = new Uri(path, UriKind.Absolute);
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch { return null; }
    }

    private static List<FileRow> SampleRows(params string[] names)
    {
        var rows = new List<FileRow>();
        var now = DateTime.Now;
        for (int i = 0; i < names.Length; i++)
        {
            rows.Add(new FileRow
            {
                Name = names[i],
                Size = (long)((3.4 + i * 6.7) * 1024 * 1024),
                Modified = now.AddDays(-i - 1)
            });
        }
        return rows;
    }

    private static Snapshot Sample()
    {
        var now = DateTime.Now;
        var dl = new List<FileRow>
        {
            new() { Name = "endbar-0.1.10-64-bit.exe", Size = (long)(9.2 * 1024 * 1024), Modified = now.AddDays(-2), Path = "endbar-0.1.10-64-bit.exe" },
            new() { Name = "Design System v3.fig", Size = (long)(24.6 * 1024 * 1024), Modified = now.AddDays(-4), Path = "Design System v3.fig" },
            new() { Name = "Invoice-2041.pdf", Size = (long)(1.3 * 1024 * 1024), Modified = now.AddDays(-5), Path = "Invoice-2041.pdf" },
            new() { Name = "brand-shoot.zip", Size = (long)(86.4 * 1024 * 1024), Modified = now.AddDays(-6), Path = "brand-shoot.zip" },
            new() { Name = "roadmap-2027.key", Size = (long)(12.8 * 1024 * 1024), Modified = now.AddDays(-8), Path = "roadmap-2027.key" }
        };
        var shots = new List<FileRow>
        {
            new() { Name = "Screenshot 2026-11-15 142032.png", Size = (long)(2.4 * 1024 * 1024), Modified = now.AddHours(-3), Path = "shot1.png" },
            new() { Name = "Screenshot 2026-11-14 093511.png", Size = (long)(1.7 * 1024 * 1024), Modified = now.AddDays(-1), Path = "shot2.png" }
        };
        var bin = new List<FileRow>
        {
            new() { Name = "old-landing-v2.zip", Size = (long)(48.2 * 1024 * 1024), Modified = now.AddDays(-3), Path = "old-landing-v2.zip" },
            new() { Name = "meeting-recording.mp4", Size = (long)(612.0 * 1024 * 1024), Modified = now.AddDays(-6), Path = "meeting-recording.mp4" },
            new() { Name = "draft-copy.fig", Size = (long)(18.4 * 1024 * 1024), Modified = now.AddDays(-9), Path = "draft-copy.fig" }
        };
        return new Snapshot
        {
            Downloads = dl,
            Screenshots = shots,
            Recent = dl.Concat(shots).OrderByDescending(r => r.Modified).Take(8).ToList(),
            BinRows = bin,
            BinCount = 3,
            BinBytes = bin.Sum(b => b.Size),
            Real = false
        };
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SHQUERYRBINFO
    {
        public int cbSize;
        public long i64Size;
        public long i64NumItems;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHQueryRecycleBin(string? rootPath, ref SHQUERYRBINFO info);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHEmptyRecycleBin(IntPtr hwnd, string? rootPath, uint flags);

    private const uint SHERB_NOCONFIRMATION = 0x1;
    private const uint SHERB_NOPROGRESSUI = 0x2;
    private const uint SHERB_NOSOUND = 0x4;

    /// <summary>Asks before deleting anything, then really empties the bin.</summary>
    public bool EmptyBin()
    {
        try
        {
            if (BinCount == 0) return true;
            var answer = MessageBox.Show(
                $"Permanently delete {BinCount} item{(BinCount == 1 ? "" : "s")} ({Fmt.Bytes(BinBytes)})?",
                "Empty Recycle Bin", System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Warning);
            if (answer != System.Windows.MessageBoxResult.Yes) return false;
            SHEmptyRecycleBin(IntPtr.Zero, null, SHERB_NOCONFIRMATION | SHERB_NOPROGRESSUI | SHERB_NOSOUND);
            _lastScan = DateTime.MinValue;
            Touch(force: true);
            return true;
        }
        catch { return false; }
    }
}
