using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Endbar.Core;
using Endbar.Core.Media;
using Path = System.Windows.Shapes.Path;

namespace Endbar.UI.Widgets;

/// <summary>Small helpers shared by the media / audio widget family.</summary>
internal static class Med
{
    public static bool Light => Theme.IsLight(SettingsStore.Current.Style);
    public static Brush Br(string key) => Theme.Brush(key);
    public static Color C(string key) => Theme.ColorOf(key);
    public static Brush A(Color c, double alpha) => Ui.A(c, alpha);
    public static Brush AT(string key, double alpha) => Ui.A(Theme.ColorOf(key), alpha);

    /// <summary>Overlay that reads correctly on the dark and the white card.</summary>
    public static Brush Ovl(double alpha) => Ui.A(Light ? Colors.Black : Colors.White, alpha);

    public static Path Icon(string data, double size, Brush? stroke = null, double thickness = 1.2, Brush? fill = null)
    {
        var p = new Path
        {
            Data = Geometry.Parse(data),
            Stroke = stroke,
            StrokeThickness = stroke != null ? thickness : 0,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Fill = fill,
            Width = size,
            Height = size,
            Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        return p;
    }

    public static Path IconFill(string data, double size, Brush fill) =>
        Icon(data, size, null, 0, fill);

    public static TextBlock Txt(string text, double size, Brush? brush = null, FontWeight? weight = null, double? lineHeight = null)
    {
        var tb = Ui.Text(text, size, brush, weight);
        tb.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        if (lineHeight.HasValue) tb.LineHeight = lineHeight.Value;
        return tb;
    }

    public static TextBlock Num(string text, double size, Brush? brush = null, double? lineHeight = null)
    {
        var tb = Txt(text, size, brush ?? Br("Lb.Text"), FontWeights.SemiBold, lineHeight);
        tb.FontFamily = Ui.NumFont;
        return tb;
    }

    public static Border Round(UIElement child, double radius, Brush? fill)
    {
        return new Border
        {
            CornerRadius = new CornerRadius(radius),
            Background = fill,
            Child = child,
            SnapsToDevicePixels = true
        };
    }

    /// <summary>A circular tap target with centered content.</summary>
    public static Border Circle(double size, Brush fill, UIElement? child = null)
    {
        var b = new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size / 2),
            Background = fill,
            Child = child,
            Cursor = Cursors.Hand
        };
        return b;
    }

    /// <summary>Transport glyph (play / pause / prev / next) drawn with geometry.</summary>
    public static FrameworkElement Transport(string kind, double size, Brush brush)
    {
        var g = new Grid { Width = size, Height = size };
        switch (kind)
        {
            case "pause":
                g.Children.Add(new Border
                {
                    Width = size * 0.14, Height = size * 0.74, CornerRadius = new CornerRadius(size * 0.07),
                    Background = brush, HorizontalAlignment = HorizontalAlignment.Left,
                    Margin = new Thickness(size * 0.23, 0, 0, 0)
                });
                g.Children.Add(new Border
                {
                    Width = size * 0.14, Height = size * 0.74, CornerRadius = new CornerRadius(size * 0.07),
                    Background = brush, HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(0, 0, size * 0.23, 0)
                });
                break;
            case "play":
                g.Children.Add(IconFill("M3.4,2.6 L13,8 L3.4,13.4 Z", size, brush));
                break;
            case "prev":
                g.Children.Add(IconFill("M12.6,2.8 L4.6,8 L12.6,13.2 Z", size, brush));
                g.Children.Add(new Border
                {
                    Width = size * 0.11, Height = size * 0.66, CornerRadius = new CornerRadius(size * 0.05),
                    Background = brush, HorizontalAlignment = HorizontalAlignment.Left,
                    Margin = new Thickness(size * 0.14, 0, 0, 0)
                });
                break;
            case "next":
                g.Children.Add(IconFill("M3.4,2.8 L11.4,8 L3.4,13.2 Z", size, brush));
                g.Children.Add(new Border
                {
                    Width = size * 0.11, Height = size * 0.66, CornerRadius = new CornerRadius(size * 0.05),
                    Background = brush, HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(0, 0, size * 0.14, 0)
                });
                break;
        }
        return g;
    }

    /// <summary>Album art: real cover when the media session has one, otherwise a procedural cover.</summary>
    public static FrameworkElement Art(double size, double radius)
    {
        var host = new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(radius),
            ClipToBounds = true,
            Background = new SolidColorBrush(Color.FromRgb(0x3A, 0x3A, 0x3C))
        };
        host.Child = new AlbumArt { Radius = radius };
        return host;
    }

    public static void ApplyArt(Border host, ImageSource? art)
    {
        if (art == null)
        {
            if (host.Child is not AlbumArt)
            {
                host.Background = new SolidColorBrush(Color.FromRgb(0x3A, 0x3A, 0x3C));
                host.Child = new AlbumArt { Radius = host.CornerRadius.TopLeft };
                host.Tag = null;
            }
            return;
        }
        if (ReferenceEquals(host.Tag, art)) return;
        host.Tag = art;
        host.Child = null;
        host.Background = new ImageBrush(art) { Stretch = Stretch.UniformToFill };
    }

    /// <summary>Fires the media transport commands without letting a failure escape.</summary>
    public static void Fire(Func<Task> action)
    {
        try { _ = action(); }
        catch { }
    }
}

/// <summary>
/// Procedural album cover used while Windows reports no artwork (and by the
/// reference renders): warm diagonal gradient, five bars and a disc.
/// </summary>
internal sealed class AlbumArt : FrameworkElement
{
    public double Radius { get; set; }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w <= 0 || h <= 0) return;
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1)
        };
        brush.GradientStops.Add(new GradientStop(Color.FromRgb(0xC8, 0x5A, 0x24), 0));
        brush.GradientStops.Add(new GradientStop(Color.FromRgb(0xB4, 0x3A, 0x33), 0.45));
        brush.GradientStops.Add(new GradientStop(Color.FromRgb(0x5A, 0x2A, 0x5A), 0.8));
        brush.GradientStops.Add(new GradientStop(Color.FromRgb(0x38, 0x24, 0x4E), 1));
        dc.DrawRoundedRectangle(brush, null, new Rect(0, 0, w, h), Radius, Radius);

        // disc top-right
        var disc = new SolidColorBrush(Color.FromRgb(0x9A, 0x93, 0x94));
        dc.DrawEllipse(disc, null, new Point(w * 0.72, h * 0.34), w * 0.17, w * 0.17);

        // five bars lower-left
        double barW = w * 0.062, gap = w * 0.052;
        double x = w * 0.14;
        double[] heights = { 0.30, 0.36, 0.34, 0.36, 0.30 };
        for (int i = 0; i < heights.Length; i++)
        {
            double bh = h * heights[i];
            dc.DrawRoundedRectangle(Brushes.White, null, new Rect(x, h * 0.64 - bh / 2, barW, bh), barW * 0.25, barW * 0.25);
            x += barW + gap;
        }
    }
}

/// <summary>Rounded volume / progress slider. No thumb: the fill itself is the value.</summary>
internal sealed class VolSlider : FrameworkElement
{
    private double _value = 50;
    private bool _dragging;
    private double _trackHeight = 6;

    public double Value
    {
        get => _value;
        set
        {
            var v = Math.Clamp(value, 0, 100);
            if (Math.Abs(v - _value) < 0.001) return;
            _value = v;
            InvalidateVisual();
        }
    }

    public double TrackHeight
    {
        get => _trackHeight;
        set
        {
            if (Math.Abs(value - _trackHeight) < 0.001) return;
            _trackHeight = value;
            MinHeight = value;
            InvalidateVisual();
        }
    }

    public Brush? TrackBrush { get; set; }
    public Brush? FillBrush { get; set; }
    public bool ShowThumb { get; set; }
    public double ThumbSize { get; set; } = 10;
    public double MinFill { get; set; }
    public Action<double>? Changed;

    public VolSlider()
    {
        Cursor = Cursors.Hand;
        IsHitTestVisible = true;
        MinHeight = _trackHeight;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        // A slider has no content: give it the track height so alignment
        // (especially VerticalAlignment=Center) does not collapse it to zero.
        double w = double.IsInfinity(availableSize.Width) ? 0 : availableSize.Width;
        double h = Math.Max(_trackHeight, MinHeight);
        return new Size(w, h);
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = Math.Min(Math.Max(TrackHeight, MinHeight), ActualHeight);
        if (w <= 0 || h <= 0) return;
        double y = (ActualHeight - h) / 2;
        double r = h / 2;
        var track = TrackBrush ?? Ui.A(Colors.White, 0.1);
        dc.DrawRoundedRectangle(track, null, new Rect(0, y, w, h), r, r);
        double fw = w * _value / 100.0;
        if (MinFill > 0 && _value > 0) fw = Math.Max(fw, MinFill);
        if (fw > 0.5)
        {
            fw = Math.Min(fw, w);
            dc.DrawRoundedRectangle(FillBrush ?? Brushes.White, null, new Rect(0, y, Math.Max(fw, h), h), r, r);
        }
        if (ShowThumb)
        {
            double cx = Math.Clamp(fw, h / 2, w - h / 2);
            dc.DrawEllipse(Brushes.White, null, new Point(cx, y + h / 2), ThumbSize / 2, ThumbSize / 2);
        }
    }

    private void SetFromX(double x)
    {
        double w = ActualWidth;
        if (w <= 0) return;
        double v = Math.Clamp(x / w * 100, 0, 100);
        Value = v;
        try { Changed?.Invoke(v); } catch { }
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        _dragging = true;
        CaptureMouse();
        SetFromX(e.GetPosition(this).X);
        e.Handled = true;
        base.OnMouseLeftButtonDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_dragging) SetFromX(e.GetPosition(this).X);
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (_dragging)
        {
            _dragging = false;
            ReleaseMouseCapture();
            e.Handled = true;
        }
        base.OnMouseLeftButtonUp(e);
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        double step = e.Delta > 0 ? 5 : -5;
        Value = _value + step;
        try { Changed?.Invoke(_value); } catch { }
        e.Handled = true;
        base.OnMouseWheel(e);
    }
}

/// <summary>Media state for the family: the live session with a reference track fallback.</summary>
internal sealed class MedStore
{
    private static MedStore? _i;
    public static MedStore I => _i ??= new MedStore();

    /// <summary>True when the OS reports a real media session (used to hide Now Playing when idle).</summary>
    public static bool HasActiveSession(AppRuntime rt)
    {
        try { return rt.Media.Current.HasTrack; } catch { return false; }
    }

    public const string SampleTitle = "Golden Hour Drive";
    public const string SampleArtist = "Nova Lane";
    public const string SampleAlbum = "Night Drive";
    public const string SampleApp = "Spotify";

    public string Title { get; private set; } = SampleTitle;
    public string Artist { get; private set; } = SampleArtist;
    public bool Playing { get; private set; } = true;
    public double Progress { get; private set; } = 0.34;
    public bool HasReal { get; private set; }
    public ImageSource? Artwork { get; private set; }
    public string App { get; private set; } = SampleApp;

    private DateTime _lastRealChange = DateTime.MinValue;
    private bool _seeded;

    /// <summary>Updates from the shared media service. Cheap: no I/O.</summary>
    public void Poll(AppRuntime rt)
    {
        try
        {
            var t = rt.Media.Current;
            if (t.HasTrack)
            {
                HasReal = true;
                _seeded = true;
                _lastRealChange = DateTime.UtcNow;
                Title = string.IsNullOrWhiteSpace(t.Title) ? SampleTitle : t.Title;
                Artist = string.IsNullOrWhiteSpace(t.Artist) ? "" : t.Artist;
                Playing = t.Playing;
                App = string.IsNullOrWhiteSpace(t.App) ? "" : t.App;
                Artwork = t.Art;
                if (t.Duration.TotalSeconds > 1)
                    Progress = Math.Clamp(t.Position.TotalSeconds / t.Duration.TotalSeconds, 0, 1);
            }
            else
            {
                HasReal = false;
                Artwork = null;
                Title = SampleTitle;
                Artist = SampleArtist;
                App = SampleApp;
                Playing = true;
                if (!_seeded)
                {
                    _seeded = true;
                    Progress = 0.34;
                }
                else
                {
                    // drift so the placeholder tiles feel alive
                    Progress += 1.0 / 198;
                    if (Progress >= 1) Progress = 0.02;
                }
            }
        }
        catch { }
    }

    public void PlayPause(AppRuntime rt)
    {
        try
        {
            if (rt.Media.Current.HasTrack) Med.Fire(rt.Media.PlayPauseAsync);
            else Playing = !Playing;
        }
        catch { }
    }
}

/// <summary>Default output + capture endpoint names and the render endpoint list.</summary>
internal sealed class AudioDevices
{
    public sealed record Device(string Id, string Name);

    private static readonly object Gate = new();
    private static DateTime _stamp = DateTime.MinValue;
    private static string _output = "Speakers";
    private static string _capture = "Microphone";
    private static List<Device> _outputs = new();

    public static string OutputName => Current().Output;
    public static string CaptureName => Current().Capture;
    public static List<Device> Outputs => Current().List;

    private static (string Output, string Capture, List<Device> List) Current()
    {
        lock (Gate)
        {
            if ((DateTime.UtcNow - _stamp).TotalSeconds < 30)
                return (_output, _capture, _outputs);
            _stamp = DateTime.UtcNow;
            try
            {
                var list = new List<Device>();
                var enumr = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
                try
                {
                    if (enumr.GetDefaultAudioEndpoint(0, 1, out var dev) == 0 && dev != null)
                    {
                        _output = FriendlyName(dev) ?? "Speakers";
                        Release(dev);
                    }
                    if (enumr.GetDefaultAudioEndpoint(1, 1, out var cap) == 0 && cap != null)
                    {
                        _capture = FriendlyName(cap) ?? "Microphone";
                        Release(cap);
                    }
                    if (enumr.EnumAudioEndpoints(0, 1, out var col) == 0 && col != null)
                    {
                        try
                        {
                            col.GetCount(out uint n);
                            for (uint i = 0; i < n && i < 8; i++)
                            {
                                if (col.Item(i, out var item) != 0 || item == null) continue;
                                var name = FriendlyName(item);
                                item.GetId(out var idPtr);
                                var id = idPtr == IntPtr.Zero ? name ?? "" : System.Runtime.InteropServices.Marshal.PtrToStringUni(idPtr) ?? "";
                                if (idPtr != IntPtr.Zero) System.Runtime.InteropServices.Marshal.FreeCoTaskMem(idPtr);
                                if (!string.IsNullOrWhiteSpace(name)) list.Add(new Device(id, name!));
                                Release(item);
                            }
                        }
                        finally { Release(col); }
                    }
                }
                finally { Release(enumr); }
                if (list.Count > 0) _outputs = list;
            }
            catch { }
            if (_outputs.Count == 0)
            {
                _outputs = new List<Device>
                {
                    new("speakers", "Speakers"),
                    new("headphones", "Headphones"),
                    new("airpods", "AirPods Pro")
                };
            }
            return (_output, _capture, _outputs);
        }
    }

    /// <summary>Short label: "Speakers (Realtek(R) Audio)" becomes "Speakers".</summary>
    public static string Short(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "Speakers";
        int cut = name.IndexOfAny(new[] { '(', '@', '[' });
        var s = cut > 1 ? name[..cut].Trim() : name.Trim();
        return string.IsNullOrWhiteSpace(s) ? name.Trim() : s;
    }

    private static string? FriendlyName(IMMDevice dev)
    {
        try
        {
            if (dev.OpenPropertyStore(0, out var storePtr) != 0 || storePtr == IntPtr.Zero) return null;
            var store = (IPropertyStore)System.Runtime.InteropServices.Marshal.GetObjectForIUnknown(storePtr);
            try
            {
                var key = new PROPERTYKEY
                {
                    fmtid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"),
                    pid = 14
                };
                var st = store.GetValue(ref key, out var pv);
                if (st == 0 && pv.vt == 31 && pv.pointerValue != IntPtr.Zero)
                    return System.Runtime.InteropServices.Marshal.PtrToStringUni(pv.pointerValue);
            }
            finally
            {
                System.Runtime.InteropServices.Marshal.ReleaseComObject(store);
                System.Runtime.InteropServices.Marshal.Release(storePtr);
            }
        }
        catch { }
        return null;
    }

    private static void Release(object o)
    {
        try { if (o != null && System.Runtime.InteropServices.Marshal.IsComObject(o)) System.Runtime.InteropServices.Marshal.ReleaseComObject(o); }
        catch { }
    }

    [System.Runtime.InteropServices.ComImport, System.Runtime.InteropServices.Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class MMDeviceEnumeratorComObject { }

    [System.Runtime.InteropServices.ComImport, System.Runtime.InteropServices.Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), System.Runtime.InteropServices.InterfaceType(System.Runtime.InteropServices.ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        int EnumAudioEndpoints(int dataFlow, int stateMask, out IMMDeviceCollection devices);
        int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);
    }

    [System.Runtime.InteropServices.ComImport, System.Runtime.InteropServices.Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), System.Runtime.InteropServices.InterfaceType(System.Runtime.InteropServices.ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceCollection
    {
        int GetCount(out uint count);
        int Item(uint index, out IMMDevice device);
    }

    [System.Runtime.InteropServices.ComImport, System.Runtime.InteropServices.Guid("D666063F-1587-4E43-81F1-B948E807363F"), System.Runtime.InteropServices.InterfaceType(System.Runtime.InteropServices.ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.IUnknown)] out object iface);
        int OpenPropertyStore(int access, out IntPtr properties);
        int GetId(out IntPtr id);
        int GetState(out int state);
    }

    [System.Runtime.InteropServices.ComImport, System.Runtime.InteropServices.Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), System.Runtime.InteropServices.InterfaceType(System.Runtime.InteropServices.ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        int GetCount(out uint count);
        int GetAt(uint index, out PROPERTYKEY key);
        int GetValue(ref PROPERTYKEY key, out PROPVARIANT value);
        int SetValue(ref PROPERTYKEY key, ref PROPVARIANT value);
        int Commit();
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct PROPERTYKEY
    {
        public Guid fmtid;
        public uint pid;
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Explicit)]
    private struct PROPVARIANT
    {
        [System.Runtime.InteropServices.FieldOffset(0)] public ushort vt;
        [System.Runtime.InteropServices.FieldOffset(8)] public IntPtr pointerValue;
    }
}

/// <summary>Mutes / unmutes the default capture endpoint (the microphone).</summary>
internal static class MicControl
{
    public static bool GetMuted()
    {
        try
        {
            var enumr = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
            try
            {
                if (enumr.GetDefaultAudioEndpoint(1, 1, out var dev) != 0 || dev == null) return false;
                try
                {
                    var iid = typeof(IAudioEndpointVolume).GUID;
                    if (dev.Activate(ref iid, 23, IntPtr.Zero, out var obj) != 0 || obj is not IAudioEndpointVolume vol) return false;
                    try { vol.GetMute(out var mute); return mute; }
                    finally { System.Runtime.InteropServices.Marshal.ReleaseComObject(vol); }
                }
                finally { System.Runtime.InteropServices.Marshal.ReleaseComObject(dev); }
            }
            finally { System.Runtime.InteropServices.Marshal.ReleaseComObject(enumr); }
        }
        catch { return false; }
    }

    public static bool SetMuted(bool muted)
    {
        try
        {
            var enumr = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
            try
            {
                if (enumr.GetDefaultAudioEndpoint(1, 1, out var dev) != 0 || dev == null) return false;
                try
                {
                    var iid = typeof(IAudioEndpointVolume).GUID;
                    if (dev.Activate(ref iid, 23, IntPtr.Zero, out var obj) != 0 || obj is not IAudioEndpointVolume vol) return false;
                    try { vol.SetMute(muted, Guid.Empty); return true; }
                    finally { System.Runtime.InteropServices.Marshal.ReleaseComObject(vol); }
                }
                finally { System.Runtime.InteropServices.Marshal.ReleaseComObject(dev); }
            }
            finally { System.Runtime.InteropServices.Marshal.ReleaseComObject(enumr); }
        }
        catch { return false; }
    }

    [System.Runtime.InteropServices.ComImport, System.Runtime.InteropServices.Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class MMDeviceEnumeratorComObject { }

    [System.Runtime.InteropServices.ComImport, System.Runtime.InteropServices.Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), System.Runtime.InteropServices.InterfaceType(System.Runtime.InteropServices.ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
        int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);
    }

    [System.Runtime.InteropServices.ComImport, System.Runtime.InteropServices.Guid("D666063F-1587-4E43-81F1-B948E807363F"), System.Runtime.InteropServices.InterfaceType(System.Runtime.InteropServices.ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.IUnknown)] out object iface);
        int OpenPropertyStore(int access, out IntPtr properties);
        int GetId(out IntPtr id);
        int GetState(out int state);
    }

    [System.Runtime.InteropServices.ComImport, System.Runtime.InteropServices.Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), System.Runtime.InteropServices.InterfaceType(System.Runtime.InteropServices.ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolume
    {
        int RegisterControlChangeNotify(IntPtr notify);
        int UnregisterControlChangeNotify(IntPtr notify);
        int GetChannelCount(out int count);
        int SetMasterVolumeLevel(float level, Guid context);
        int SetMasterVolumeLevelScalar(float level, Guid context);
        int GetMasterVolumeLevel(out float level);
        int GetMasterVolumeLevelScalar(out float level);
        int SetChannelVolumeLevel(int channel, float level, Guid context);
        int SetChannelVolumeLevelScalar(int channel, float level, Guid context);
        int GetChannelVolumeLevel(int channel, out float level);
        int GetChannelVolumeLevelScalar(int channel, out float level);
        int SetMute([System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)] bool mute, Guid context);
        int GetMute([System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)] out bool mute);
    }
}

/// <summary>The audio state shown by the audio-output tile and card.</summary>
internal sealed class AudioState
{
    private static AudioState? _i;
    public static AudioState I => _i ??= new AudioState();

    public int Volume { get; private set; } = 50;
    public bool Muted { get; private set; }
    public bool MicMuted { get; private set; }
    public bool Deafen { get; private set; }

    private DateTime _lastRead = DateTime.MinValue;
    private long _tick;

    /// <summary>Called ~1/s. Only re-reads CoreAudio every few seconds.</summary>
    public void Poll()
    {
        try
        {
            _tick++;
            if ((DateTime.UtcNow - _lastRead).TotalSeconds < 4) return;
            _lastRead = DateTime.UtcNow;
            Volume = VolumeControl.GetVolume();
            Muted = VolumeControl.GetMuted();
            MicMuted = MicControl.GetMuted();
        }
        catch { }
    }

    public void SetVolume(double v)
    {
        try
        {
            Volume = (int)Math.Round(Math.Clamp(v, 0, 100));
            if (Muted && Volume > 0) SetMuted(false);
            AppRuntime.I.Toggles.SetVolume(Volume);
            _lastRead = DateTime.UtcNow;
            OnChanged(this, EventArgs.Empty);
        }
        catch { }
    }

    public void SetMuted(bool muted)
    {
        try
        {
            Muted = muted;
            AppRuntime.I.Toggles.SetMuted(muted);
            _lastRead = DateTime.UtcNow;
            OnChanged(this, EventArgs.Empty);
        }
        catch { }
    }

    public void ToggleMuted() => SetMuted(!Muted);

    public void ToggleMic(bool mic)
    {
        try
        {
            if (mic)
            {
                MicMuted = !MicMuted;
                MicControl.SetMuted(MicMuted);
            }
            else
            {
                Deafen = !Deafen;
                SetMuted(Deafen || Muted);
            }
            OnChanged(this, EventArgs.Empty);
        }
        catch { }
    }

    public event EventHandler? Changed;

    private void OnChanged(object? s, EventArgs e)
    {
        try { Changed?.Invoke(this, e); } catch { }
    }

    public string VolumeText => $"{Volume}%";
}
