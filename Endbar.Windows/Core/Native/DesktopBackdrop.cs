using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using DBitmap = System.Drawing.Bitmap;
using DImage = System.Drawing.Image;
using DRect = System.Drawing.Rectangle;
using DPF = System.Drawing.Imaging.PixelFormat;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Endbar.Core.Native;

/// <summary>
/// Captures the desktop behind a window region so glass styles can show what is
/// really there (wallpaper, windows) - the same trick endbar describes.
/// </summary>
public static class DesktopBackdrop
{
    [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);
    [DllImport("gdi32.dll")] private static extern bool BitBlt(IntPtr hdcDest, int x, int y, int w, int h, IntPtr hdcSrc, int sx, int sy, uint rop);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr hdc);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int w, int h);
    [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr hdc);
    [DllImport("user32.dll")] private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);

    private const uint SRCCOPY = 0x00CC0020;

    public static DBitmap? CaptureScreenRegion(int x, int y, int w, int h)
    {
        if (w <= 0 || h <= 0) return null;
        IntPtr screenDc = GetDC(IntPtr.Zero);
        IntPtr memDc = CreateCompatibleDC(screenDc);
        IntPtr bmp = CreateCompatibleBitmap(screenDc, w, h);
        IntPtr old = SelectObject(memDc, bmp);
        try
        {
            BitBlt(memDc, 0, 0, w, h, screenDc, x, y, SRCCOPY);
            var result = new DBitmap(w, h, DPF.Format32bppArgb);
            using (var g = Graphics.FromImage(result))
            {
                g.DrawImage(DImage.FromHbitmap(bmp), 0, 0);
            }
            return result;
        }
        catch { return null; }
        finally
        {
            SelectObject(memDc, old);
            DeleteObject(bmp);
            DeleteDC(memDc);
            ReleaseDC(IntPtr.Zero, screenDc);
        }
    }

    /// <summary>Box-blur a bitmap in place (fast, good enough behind heavy tint).</summary>
    public static DBitmap Blur(DBitmap src, int radius, double downscale = 0.5)
    {
        int w = Math.Max(1, (int)(src.Width * downscale));
        int h = Math.Max(1, (int)(src.Height * downscale));
        using var small = new DBitmap(w, h);
        using (var g = Graphics.FromImage(small))
        {
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.Bilinear;
            g.DrawImage(src, 0, 0, w, h);
        }
        // cheap 3-pass box blur using integral image on 32bpp data
        var data = small.LockBits(new DRect(0, 0, w, h), ImageLockMode.ReadWrite, DPF.Format32bppArgb);
        int stride = data.Stride;
        byte[] bytes = new byte[stride * h];
        Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
        BoxBlur(bytes, w, h, stride, radius);
        BoxBlur(bytes, w, h, stride, radius);
        Marshal.Copy(bytes, 0, data.Scan0, bytes.Length);
        small.UnlockBits(data);

        var outBmp = new DBitmap(src.Width, src.Height);
        using (var g = Graphics.FromImage(outBmp))
        {
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
            g.DrawImage(small, 0, 0, src.Width, src.Height);
        }
        return outBmp;
    }

    private static void BoxBlur(byte[] bytes, int w, int h, int stride, int radius)
    {
        if (radius < 1) return;
        var r = new byte[bytes.Length];
        int div = radius * 2 + 1;
        // horizontal
        for (int y = 0; y < h; y++)
        {
            int row = y * stride;
            for (int ch = 0; ch < 4; ch++)
            {
                int sum = 0;
                for (int i = -radius; i <= radius; i++)
                {
                    int x = Math.Clamp(i, 0, w - 1);
                    sum += bytes[row + x * 4 + ch];
                }
                for (int x = 0; x < w; x++)
                {
                    r[row + x * 4 + ch] = (byte)(sum / div);
                    int add = Math.Clamp(x + radius + 1, 0, w - 1);
                    int rem = Math.Clamp(x - radius, 0, w - 1);
                    sum += bytes[row + add * 4 + ch] - bytes[row + rem * 4 + ch];
                }
            }
        }
        Array.Copy(r, bytes, bytes.Length);
        // vertical
        for (int x = 0; x < w; x++)
        {
            for (int ch = 0; ch < 4; ch++)
            {
                int sum = 0;
                for (int i = -radius; i <= radius; i++)
                {
                    int y = Math.Clamp(i, 0, h - 1);
                    sum += bytes[y * stride + x * 4 + ch];
                }
                for (int y = 0; y < h; y++)
                {
                    r[y * stride + x * 4 + ch] = (byte)(sum / div);
                    int add = Math.Clamp(y + radius + 1, 0, h - 1);
                    int rem = Math.Clamp(y - radius, 0, h - 1);
                    sum += bytes[add * stride + x * 4 + ch] - bytes[rem * stride + x * 4 + ch];
                }
            }
        }
        Array.Copy(r, bytes, bytes.Length);
    }

    public static BitmapSource ToBitmapSource(DBitmap bmp)
    {
        using var ms = new MemoryStream();
        bmp.Save(ms, ImageFormat.Png);
        ms.Position = 0;
        var img = new BitmapImage();
        img.BeginInit();
        img.CacheOption = BitmapCacheOption.OnLoad;
        img.StreamSource = ms;
        img.EndInit();
        img.Freeze();
        return img;
    }
}

