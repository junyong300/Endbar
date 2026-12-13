using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SharpDX.Direct3D11;
using SharpDX.DXGI;
using Windows.UI.Composition;
using ContainerVisual = Windows.UI.Composition.ContainerVisual;
using Device = SharpDX.Direct3D11.Device;
using Endbar.Core;
using Endbar.UI.Island;

namespace Endbar.UI.CompositionIsland;

/// <summary>
/// DirectComposition island: a Win32 window (no redirection bitmap) whose content is a DXGI
/// composition swapchain filled from a WPF render of the island, composited and animated by DWM.
/// The pill/panel morph is a compositor animation on the visual's rounded clip, so it runs on the
/// compositor thread at display refresh and cannot be disturbed by the UI thread.
/// </summary>
public sealed class CompositionIslandHost : IDisposable
{
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int WS_EX_NOACTIVATE = 0x08000000;
    private const int WS_EX_NOREDIRECTIONBITMAP = 0x00200000;
    private const int WS_POPUP = unchecked((int)0x80000000);
    private const int SW_SHOWNOACTIVATE = 4;
    private const uint WM_DESTROY = 0x0002;
    private const uint WM_MOUSEMOVE = 0x0200;
    private const uint WM_LBUTTONDOWN = 0x0201;
    private const uint WM_LBUTTONUP = 0x0202;
    private const uint WM_MOUSELEAVE = 0x02A3;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WNDCLASSEX
    {
        public uint cbSize;
        public uint style;
        public IntPtr lpfnWndProc;
        public int cbClsExtra;
        public int cbWndExtra;
        public IntPtr hInstance;
        public IntPtr hIcon;
        public IntPtr hCursor;
        public IntPtr hbrBackground;
        public string? lpszMenuName;
        public string lpszClassName;
        public IntPtr hIconSm;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern ushort RegisterClassEx(ref WNDCLASSEX windowClass);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateWindowEx(int exStyle, string className, string windowName, int style,
        int x, int y, int width, int height, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hwnd, int cmd);

    [DllImport("user32.dll")]
    private static extern bool DestroyWindow(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern IntPtr DefWindowProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? name);

    [DllImport("user32.dll")]
    private static extern IntPtr LoadCursor(IntPtr instance, int cursor);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT point);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X, Y; }

    private readonly Compositor _compositor;
    private readonly ContainerVisual _root;
    private readonly SpriteVisual _content;
    private readonly CompositionRoundedRectangleGeometry _clip;
    private readonly CompositionGeometricClip _geometricClip;
    private readonly SwapChain1 _swapChain;
    private readonly Device _device;
    private readonly Texture2D _upload;

    private readonly int _pixelWidth;
    private readonly int _pixelHeight;
    private readonly double _dipWidth;
    private readonly double _dipHeight;
    private readonly double _scale;

    private delegate IntPtr WndProcDelegate(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

    private WndProcDelegate _wndProc;
    private IntPtr _dispatcherQueueController;
    private IntPtr _hwnd;
    private bool _expanded;
    private bool _trackingLeave;
    private bool _disposed;

    private const int PanelWidth = 566;
    private const int PanelHeight = 402;
    private const int PillWidth = 200;
    private const int PillHeight = 36;
    private const int PillRadius = 18;
    private const int PanelRadius = 26;

    public CompositionIslandHost()
    {
        // Compositor requires a DispatcherQueue on the creating thread (WPF has none), so create
        // one with the CoreMessaging API before touching Windows.UI.Composition.
        InitializeDispatcherQueue();
        _scale = DpiScale();
        _dipWidth = PanelWidth;
        _dipHeight = PanelHeight;
        _pixelWidth = (int)Math.Round(_dipWidth * _scale);
        _pixelHeight = (int)Math.Round(_dipHeight * _scale);

        // --- Direct3D / DXGI composition swapchain -------------------------------
        App.Log("gpu: creating device");
        _device = new Device(SharpDX.Direct3D.DriverType.Hardware, DeviceCreationFlags.BgraSupport);
        App.Log("gpu: device ok");
        using var dxgiDevice = _device.QueryInterface<SharpDX.DXGI.Device>();
        using var adapter = dxgiDevice.Adapter;
        using var factory = adapter.GetParent<Factory2>();
        var description = new SwapChainDescription1
        {
            Width = _pixelWidth,
            Height = _pixelHeight,
            Format = Format.B8G8R8A8_UNorm,
            Stereo = false,
            SampleDescription = new SampleDescription(1, 0),
            Usage = Usage.RenderTargetOutput,
            BufferCount = 2,
            Scaling = Scaling.Stretch,
            SwapEffect = SwapEffect.FlipSequential,
            AlphaMode = AlphaMode.Premultiplied,
            Flags = SwapChainFlags.None
        };
        App.Log("gpu: creating swapchain");
        _swapChain = new SwapChain1(factory, dxgiDevice, ref description);
        App.Log("gpu: swapchain ok");
        _upload = new Texture2D(_device, new Texture2DDescription
        {
            Width = _pixelWidth,
            Height = _pixelHeight,
            MipLevels = 1,
            ArraySize = 1,
            Format = Format.B8G8R8A8_UNorm,
            SampleDescription = new SampleDescription(1, 0),
            Usage = ResourceUsage.Default,
            BindFlags = BindFlags.None,
            CpuAccessFlags = CpuAccessFlags.None,
            OptionFlags = ResourceOptionFlags.None
        });

        // --- DirectComposition ---------------------------------------------------
        App.Log("gpu: creating compositor");
        _compositor = new Compositor();
        App.Log("gpu: compositor ok");
        App.Log("gpu: creating window");
        var hwnd = CreateWindow();
        App.Log("gpu: creating target");
        var target = DCompInterop.CreateTarget(_compositor, hwnd, true);
        App.Log("gpu: target ok");
        _root = _compositor.CreateContainerVisual();
        _clip = _compositor.CreateRoundedRectangleGeometry();
        _clip.Size = new System.Numerics.Vector2(PillWidth, PillHeight);
        _clip.CornerRadius = new System.Numerics.Vector2(PillRadius, PillRadius);
        _clip.Offset = new System.Numerics.Vector2((PanelWidth - PillWidth) / 2f, 0);
        _geometricClip = _compositor.CreateGeometricClip(_clip);
        _root.Clip = _geometricClip;
        target.Root = _root;

        App.Log("gpu: creating surface");
        var interop = WinRT.CastExtensions.As<ICompositorInterop>(_compositor);
        interop.CreateCompositionSurfaceForSwapChain(_swapChain.NativePointer, out var surfaceAbi);
        var surface = WinRT.MarshalInspectable<ICompositionSurface>.FromAbi(surfaceAbi);
        Marshal.Release(surfaceAbi);

        App.Log("gpu: surface ok");
        var brush = _compositor.CreateSurfaceBrush(surface);
        brush.Stretch = CompositionStretch.Fill;
        _content = _compositor.CreateSpriteVisual();
        _content.Brush = brush;
        _content.Size = new System.Numerics.Vector2((float)_dipWidth, (float)_dipHeight);
        _root.Children.InsertAtTop(_content);

        App.Log("gpu: first draw");
        Redraw();
        App.Log("gpu: first draw ok");
        Show();
        App.Log("gpu: shown");
    }

    // ------------------------------------------------------------------ window

    private IntPtr CreateWindow()
    {
        _wndProc = WndProc;
        var instance = GetModuleHandle(null);
        var wc = new WNDCLASSEX
        {
            cbSize = (uint)Marshal.SizeOf<WNDCLASSEX>(),
            style = 0,
            lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_wndProc),
            hInstance = instance,
            hCursor = LoadCursor(IntPtr.Zero, 32512),
            lpszClassName = "EndbarCompositionIsland"
        };
        RegisterClassEx(ref wc);

        int screenW = (int)Math.Round(SystemParameters.PrimaryScreenWidth * _scale);
        int screenH = (int)Math.Round(SystemParameters.PrimaryScreenHeight * _scale);
        int x = (screenW - _pixelWidth) / 2;
        int y = (int)Math.Round(6 * _scale);

        _hwnd = CreateWindowEx(WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_NOREDIRECTIONBITMAP,
            wc.lpszClassName, "Endbar Island", WS_POPUP, x, y, _pixelWidth, _pixelHeight,
            IntPtr.Zero, IntPtr.Zero, instance, IntPtr.Zero);
        return _hwnd;
    }

    private void Show()
    {
        ShowWindow(_hwnd, SW_SHOWNOACTIVATE);
        SetWindowPos(_hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0040);
    }

    private IntPtr WndProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        switch (msg)
        {
            case WM_MOUSEMOVE:
                if (!_trackingLeave)
                {
                    _trackingLeave = true;
                    var tme = new TRACKMOUSEEVENT { cbSize = Marshal.SizeOf<TRACKMOUSEEVENT>(), dwFlags = 2, hwndTrack = hwnd };
                    TrackMouseEvent(ref tme);
                }
                if (!_expanded) Expand();
                break;
            case WM_LBUTTONDOWN:
                if (_expanded) Collapse(); else Expand();
                break;
            case WM_MOUSELEAVE:
                _trackingLeave = false;
                Collapse();
                break;
            case WM_DESTROY:
                return IntPtr.Zero;
        }
        return DefWindowProc(hwnd, msg, wParam, lParam);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TRACKMOUSEEVENT
    {
        public int cbSize;
        public uint dwFlags;
        public IntPtr hwndTrack;
        public uint dwHoverTime;
    }

    [DllImport("user32.dll")]
    private static extern bool TrackMouseEvent(ref TRACKMOUSEEVENT tme);

    // ------------------------------------------------------------------ morph

    private void Expand()
    {
        _expanded = true;
        AnimateClip(PanelWidth, PanelHeight, PanelRadius, System.Numerics.Vector2.Zero);
        Redraw();
    }

    private void Collapse()
    {
        _expanded = false;
        AnimateClip(PillWidth, PillHeight, PillRadius, new System.Numerics.Vector2((PanelWidth - PillWidth) / 2f, 0));
        Redraw();
    }

    private void AnimateClip(float width, float height, float radius, System.Numerics.Vector2 offset)
    {
        var ease = _compositor.CreateCubicBezierEasingFunction(
            new System.Numerics.Vector2(0.2f, 0.9f), new System.Numerics.Vector2(0.1f, 1f));

        var size = _compositor.CreateVector2KeyFrameAnimation();
        size.Duration = TimeSpan.FromMilliseconds(320);
        size.InsertKeyFrame(1f, new System.Numerics.Vector2(width, height), ease);
        _clip.StartAnimation(nameof(CompositionRoundedRectangleGeometry.Size), size);

        var corner = _compositor.CreateVector2KeyFrameAnimation();
        corner.Duration = TimeSpan.FromMilliseconds(320);
        corner.InsertKeyFrame(1f, new System.Numerics.Vector2(radius, radius), ease);
        _clip.StartAnimation(nameof(CompositionRoundedRectangleGeometry.CornerRadius), corner);

        var offsetAnimation = _compositor.CreateVector2KeyFrameAnimation();
        offsetAnimation.Duration = TimeSpan.FromMilliseconds(320);
        offsetAnimation.InsertKeyFrame(1f, offset, ease);
        _clip.StartAnimation(nameof(CompositionRoundedRectangleGeometry.Offset), offsetAnimation);
    }

    // ------------------------------------------------------------------ content

    private void Redraw()
    {
        var visual = _expanded ? BuildPanel() : BuildPill();
        var bitmap = new RenderTargetBitmap(_pixelWidth, _pixelHeight, 96 * _scale, 96 * _scale, PixelFormats.Pbgra32);
        visual.Measure(new Size(_dipWidth, _dipHeight));
        visual.Arrange(new Rect(0, 0, _dipWidth, _dipHeight));
        visual.UpdateLayout();
        bitmap.Render(visual);

        int stride = _pixelWidth * 4;
        var pixels = new byte[stride * _pixelHeight];
        bitmap.CopyPixels(pixels, stride, 0);
        _device.ImmediateContext.UpdateSubresource(pixels, _upload, 0, stride, 0);
        using var backBuffer = _swapChain.GetBackBuffer<Texture2D>(0);
        _device.ImmediateContext.CopyResource(_upload, backBuffer);
        _swapChain.Present(1, PresentFlags.None);
    }

    private FrameworkElement BuildPill()
    {
        var plate = new Border
        {
            CornerRadius = new CornerRadius(PillRadius),
            Background = new SolidColorBrush(Theme.ColorOf("Eb.Dock")),
            Width = PillWidth,
            Height = PillHeight
        };
        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 14, 0) };
        row.Children.Add(new TextBlock
        {
            Text = "Endbar",
            Foreground = Theme.Brush("Eb.Text"),
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center
        });
        var readings = AiUsageWatcher.I.Readings;
        var top = readings.Count > 0 ? readings[0] : null;
        var detail = new TextBlock
        {
            Text = top is null ? "" : "  ·  " + top.Provider + " " + top.ValueText,
            Foreground = Theme.Brush("Eb.Text2"),
            FontSize = 11,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(6, 0, 0, 0)
        };
        row.Children.Add(detail);
        plate.Child = row;
        var host = new Grid { Width = PanelWidth, Height = PanelHeight };
        plate.HorizontalAlignment = HorizontalAlignment.Center;
        plate.VerticalAlignment = VerticalAlignment.Top;
        host.Children.Add(plate);
        return host;
    }

    private FrameworkElement BuildPanel()
    {
        var grid = new Grid { Width = PanelWidth, Height = PanelHeight, Background = new SolidColorBrush(Theme.ColorOf("Eb.Dock")) };
        var page = new AiPage();
        page.Activate();
        var view = page.View;
        view.Margin = new Thickness(18, 46, 18, 12);
        grid.Children.Add(view);
        return grid;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DispatcherQueueOptions
    {
        public int Size;
        public int ThreadType;
        public int ApartmentType;
    }

    [DllImport("CoreMessaging.dll")]
    private static extern int CreateDispatcherQueueController(DispatcherQueueOptions options, out IntPtr controller);

    private void InitializeDispatcherQueue()
    {
        try
        {
            var options = new DispatcherQueueOptions
            {
                Size = Marshal.SizeOf<DispatcherQueueOptions>(),
                ThreadType = 2,      // DQTYPE_THREAD_CURRENT
                ApartmentType = 2    // STA, matching the WPF UI thread
            };
            int hr = CreateDispatcherQueueController(options, out _dispatcherQueueController);
            Endbar.App.Log($"dispatcher queue: hr=0x{hr:X8} ptr=0x{_dispatcherQueueController.ToInt64():X}");
        }
        catch { }
    }

    private static double DpiScale()
    {
        try
        {
            using var graphics = System.Drawing.Graphics.FromHwnd(IntPtr.Zero);
            return graphics.DpiX / 96.0;
        }
        catch { return 1.0; }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { DestroyWindow(_hwnd); } catch { }
        try { _upload.Dispose(); } catch { }
        try { _swapChain.Dispose(); } catch { }
        try { _device.Dispose(); } catch { }
    }
}
