using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Endbar.Core.Native;

public static class IconUtil
{
    private static readonly ConcurrentDictionary<string, ImageSource?> Cache = new();
    private static readonly string IconCacheDir = Path.Combine(
        Endbar.Core.AppPaths.DataDir, "icons");

    public static ImageSource? FromFile(string? path, int size = 64)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        var key = path + "|" + size;
        if (Cache.TryGetValue(key, out var cached)) return cached;
        ImageSource? result = null;
        try
        {
            if (File.Exists(path))
            {
                result = FromShell(path, size) ?? FromAssociatedIcon(path);
            }
        }
        catch { }
        Cache[key] = result;
        return result;
    }

    /// <summary>PNG next to the user's settings, used by the picker and settings lists.</summary>
    public static string? IconPathFor(string path)
    {
        try
        {
            var img = FromFile(path);
            if (img == null) return null;
            Directory.CreateDirectory(IconCacheDir);
            var file = Path.Combine(IconCacheDir, Hash(path) + ".png");
            if (!File.Exists(file))
            {
                var png = img as BitmapSource ?? throw new InvalidOperationException();
                var enc = new PngBitmapEncoder();
                enc.Frames.Add(BitmapFrame.Create(png));
                using var fs = File.Create(file);
                enc.Save(fs);
            }
            return file;
        }
        catch { return null; }
    }

    private static string Hash(string s)
    {
        using var md5 = System.Security.Cryptography.MD5.Create();
        var bytes = md5.ComputeHash(System.Text.Encoding.UTF8.GetBytes(s));
        return Convert.ToHexString(bytes)[..16].ToLowerInvariant();
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHCreateItemFromParsingName(string path, IntPtr pbc, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out object shellItem);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    private static ImageSource? FromShell(string path, int size)
    {
        try
        {
            var iid = new Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"); // IShellItemImageFactory
            int hr = SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out var item);
            if (hr != 0 || item is null) return null;
            var factory = (IShellItemImageFactory)item;
            factory.GetImage(new SIZE { cx = size, cy = size }, 0x0, out var hbmp);
            if (hbmp == IntPtr.Zero) return null;
            var src = Imaging.CreateBitmapSourceFromHBitmap(hbmp, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            src.Freeze();
            DeleteObject(hbmp);
            return src;
        }
        catch { return null; }
    }

    private static ImageSource? FromAssociatedIcon(string path)
    {
        try
        {
            using var icon = System.Drawing.Icon.ExtractAssociatedIcon(path);
            if (icon == null) return null;
            using var bmp = icon.ToBitmap();
            var src = ToImageSource(bmp);
            src.Freeze();
            return src;
        }
        catch { return null; }
    }

    public static ImageSource ToImageSource(System.Drawing.Bitmap bmp)
    {
        using var ms = new MemoryStream();
        bmp.Save(ms, ImageFormat.Png);
        ms.Position = 0;
        var img = new BitmapImage();
        img.BeginInit();
        img.CacheOption = BitmapCacheOption.OnLoad;
        img.StreamSource = ms;
        img.EndInit();
        return img;
    }

    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr hObject);

    [StructLayout(LayoutKind.Sequential)]
    private struct SIZE { public int cx, cy; }

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory
    {
        [PreserveSig]
        int GetImage(SIZE size, int flags, out IntPtr phbm);
    }
}

public static class ShellLink
{
    public static string? ResolveTarget(string lnkPath)
    {
        try
        {
            var shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return null;
            dynamic shell = Activator.CreateInstance(shellType)!;
            dynamic link = shell.CreateShortcut(lnkPath);
            string target = link.TargetPath;
            return string.IsNullOrWhiteSpace(target) ? null : target;
        }
        catch { return null; }
    }

    public static void Open(string path, string? args = null)
    {
        try
        {
            var psi = new ProcessStartInfo(path) { UseShellExecute = true };
            if (!string.IsNullOrWhiteSpace(args)) psi.Arguments = args;
            Process.Start(psi);
        }
        catch { }
    }

    public static void OpenAppId(string appUserModelId)
    {
        try { ShellExecute(IntPtr.Zero, "open", "shell:AppsFolder\\" + appUserModelId, null, null, 1); }
        catch { }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr ShellExecute(IntPtr hwnd, string op, string file, string? parameters, string? dir, int show);
}

