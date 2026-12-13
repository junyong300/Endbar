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
using Visual = Windows.UI.Composition.Visual;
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

    // Unicode like the class registration: the ANSI version truncated the window title to "E".
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr DefWindowProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? name);

    [DllImport("user32.dll")]
    private static extern IntPtr LoadCursor(IntPtr instance, int cursor);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateRectRgn(int left, int top, int right, int bottom);

    [DllImport("user32.dll")]
    private static extern int SetWindowRgn(IntPtr hwnd, IntPtr region, bool redraw);

    private static readonly TimeSpan MorphTime = TimeSpan.FromMilliseconds(600);

    private readonly Compositor _compositor;
    /// <summary>Must stay referenced: once collected, DWM drops everything the window shows.</summary>
    private readonly global::Windows.UI.Composition.Desktop.DesktopWindowTarget _target;
    private readonly ContainerVisual _root;
    private readonly Layer _pill;
    private readonly Layer _panel;
    private readonly AiPage _page = new();
    private readonly FrameworkElement _panelView;
    private readonly System.Windows.Threading.DispatcherTimer _settle;
    private readonly CompositionRoundedRectangleGeometry _clip;
    private readonly CompositionGeometricClip _geometricClip;
    private readonly Device _device;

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
        // --- DirectComposition ---------------------------------------------------
        App.Log("gpu: creating compositor");
        _compositor = new Compositor();
        App.Log("gpu: compositor ok");
        App.Log("gpu: creating window");
        var hwnd = CreateWindow();
        App.Log("gpu: creating target");
        _target = DCompInterop.CreateTarget(_compositor, hwnd, true);
        App.Log("gpu: target ok");
        _root = _compositor.CreateContainerVisual();
        // Composition works in physical pixels; everything below the root is laid out in DIPs.
        _root.Scale = new System.Numerics.Vector3((float)_scale, (float)_scale, 1f);
        _clip = _compositor.CreateRoundedRectangleGeometry();
        _clip.Size = new System.Numerics.Vector2(PillWidth, PillHeight);
        _clip.CornerRadius = new System.Numerics.Vector2(PillRadius, PillRadius);
        _clip.Offset = new System.Numerics.Vector2((PanelWidth - PillWidth) / 2f, 0);
        _geometricClip = _compositor.CreateGeometricClip(_clip);
        _root.Clip = _geometricClip;
        _target.Root = _root;

        // Pill and panel are separate layers drawn ahead of time, so a morph never waits for a render
        // and the outgoing content stays visible while the clip moves.
        _panel = new Layer(_device, _compositor, _pixelWidth, _pixelHeight, _dipWidth, _dipHeight);
        _pill = new Layer(_device, _compositor, _pixelWidth, _pixelHeight, _dipWidth, _dipHeight);
        // The panel stays opaque underneath; only the pill fades, so the desktop never shows through.
        _root.Children.InsertAtTop(_panel.Visual);
        _root.Children.InsertAtTop(_pill.Visual);
        _panelView = BuildPanel();

        _settle = new System.Windows.Threading.DispatcherTimer { Interval = MorphTime };
        _settle.Tick += (_, _) => { _settle.Stop(); if (!_expanded) SetHitArea(false); };

        AiUsageWatcher.I.Poll();
        DrawPill();
        DrawPanel();
        SetHitArea(false);
        AppRuntime.I.Tick += OnTick;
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
        _settle.Stop();
        SetHitArea(true);
        AnimateClip(PanelWidth, PanelHeight, PanelRadius, System.Numerics.Vector2.Zero);
        Fade(_pill.Visual, 0, 0);
        // Fresh numbers, requested only after the morph is on its way; OnTick draws them.
        System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(
            new Action(AiUsageWatcher.I.RefreshNow), System.Windows.Threading.DispatcherPriority.Background);
    }

    private void Collapse()
    {
        if (!_expanded) return;
        _expanded = false;
        AnimateClip(PillWidth, PillHeight, PillRadius, new System.Numerics.Vector2((PanelWidth - PillWidth) / 2f, 0));
        Fade(_pill.Visual, 1, 220);
        _settle.Stop();
        _settle.Start();
    }

    private void Fade(Visual visual, float to, int delayMs)
    {
        var fade = _compositor.CreateScalarKeyFrameAnimation();
        fade.Duration = TimeSpan.FromMilliseconds(220);
        fade.DelayTime = TimeSpan.FromMilliseconds(delayMs);
        fade.InsertKeyFrame(1f, to);
        visual.StartAnimation(nameof(Visual.Opacity), fade);
    }

    /// <summary>The window is always panel sized; while collapsed only the pill may take the mouse.</summary>
    private void SetHitArea(bool panel)
    {
        double left = panel ? 0 : (PanelWidth - PillWidth) / 2.0;
        double right = panel ? PanelWidth : left + PillWidth;
        double bottom = panel ? PanelHeight : PillHeight;
        // the system owns the region after this call
        SetWindowRgn(_hwnd, CreateRectRgn((int)(left * _scale), 0,
            (int)Math.Ceiling(right * _scale), (int)Math.Ceiling(bottom * _scale)), true);
    }

    private void AnimateClip(float width, float height, float radius, System.Numerics.Vector2 offset)
    {
        var ease = _compositor.CreateCubicBezierEasingFunction(
            new System.Numerics.Vector2(0.3f, 0.5f), new System.Numerics.Vector2(0.2f, 1f));

        var size = _compositor.CreateVector2KeyFrameAnimation();
        size.Duration = MorphTime;
        size.InsertKeyFrame(1f, new System.Numerics.Vector2(width, height), ease);
        _clip.StartAnimation(nameof(CompositionRoundedRectangleGeometry.Size), size);

        var corner = _compositor.CreateVector2KeyFrameAnimation();
        corner.Duration = MorphTime;
        corner.InsertKeyFrame(1f, new System.Numerics.Vector2(radius, radius), ease);
        _clip.StartAnimation(nameof(CompositionRoundedRectangleGeometry.CornerRadius), corner);

        var offsetAnimation = _compositor.CreateVector2KeyFrameAnimation();
        offsetAnimation.Duration = MorphTime;
        offsetAnimation.InsertKeyFrame(1f, offset, ease);
        _clip.StartAnimation(nameof(CompositionRoundedRectangleGeometry.Offset), offsetAnimation);
    }

    // ------------------------------------------------------------------ content

    private string _drawn = "";

    private void OnTick()
    {
        try
        {
            AiUsageWatcher.I.Poll();
            var now = string.Join("|", AiUsageWatcher.I.Readings.Select(r => r.Key + r.ValueText + r.Reset));
            if (now == _drawn) return;
            _drawn = now;
            DrawPill();
            DrawPanel();
        }
        catch (Exception ex) { App.Log("gpu: draw failed: " + ex.Message); }
    }

    private void DrawPill() => _pill.Draw(BuildPill(), _scale);

    private void DrawPanel()
    {
        _page.Refresh(AppRuntime.I);
        _panel.Draw(_panelView, _scale);
    }

    /// <summary>One composition swapchain and the visual that shows it.</summary>
    private sealed class Layer : IDisposable
    {
        private readonly Device _device;
        private readonly SwapChain1 _swapChain;
        private readonly int _width, _height;
        private readonly double _dipWidth, _dipHeight;
        private readonly byte[] _pixels;

        public SpriteVisual Visual { get; }

        public Layer(Device device, Compositor compositor, int width, int height, double dipWidth, double dipHeight)
        {
            _device = device;
            (_width, _height, _dipWidth, _dipHeight) = (width, height, dipWidth, dipHeight);
            _pixels = new byte[width * 4 * height];

            using var dxgiDevice = device.QueryInterface<SharpDX.DXGI.Device>();
            using var adapter = dxgiDevice.Adapter;
            using var factory = adapter.GetParent<Factory2>();
            var description = new SwapChainDescription1
            {
                Width = width,
                Height = height,
                Format = Format.B8G8R8A8_UNorm,
                SampleDescription = new SampleDescription(1, 0),
                Usage = Usage.RenderTargetOutput,
                BufferCount = 2,
                Scaling = Scaling.Stretch,
                SwapEffect = SwapEffect.FlipSequential,
                AlphaMode = AlphaMode.Premultiplied
            };
            _swapChain = new SwapChain1(factory, dxgiDevice, ref description);

            var interop = WinRT.CastExtensions.As<ICompositorInterop>(compositor);
            interop.CreateCompositionSurfaceForSwapChain(_swapChain.NativePointer, out var abi);
            var surface = WinRT.MarshalInspectable<ICompositionSurface>.FromAbi(abi);
            Marshal.Release(abi);
            var brush = compositor.CreateSurfaceBrush(surface);
            brush.Stretch = CompositionStretch.Fill;
            Visual = compositor.CreateSpriteVisual();
            Visual.Brush = brush;
            Visual.Size = new System.Numerics.Vector2((float)dipWidth, (float)dipHeight);
        }

        public void Draw(FrameworkElement element, double scale)
        {
            element.Measure(new Size(_dipWidth, _dipHeight));
            element.Arrange(new Rect(0, 0, _dipWidth, _dipHeight));
            element.UpdateLayout();
            var bitmap = new RenderTargetBitmap(_width, _height, 96 * scale, 96 * scale, PixelFormats.Pbgra32);
            bitmap.Render(element);
            bitmap.CopyPixels(_pixels, _width * 4, 0);
            using var backBuffer = _swapChain.GetBackBuffer<Texture2D>(0);
            _device.ImmediateContext.UpdateSubresource(_pixels, backBuffer, 0, _width * 4, 0);
            _swapChain.Present(0, PresentFlags.None);
        }

        public void Dispose() => _swapChain.Dispose();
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
        var view = _page.View;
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
        AppRuntime.I.Tick -= OnTick;
        _settle.Stop();
        try { _target.Dispose(); } catch { }
        try { _pill.Dispose(); } catch { }
        try { _panel.Dispose(); } catch { }
        try { _device.Dispose(); } catch { }
    }
}
