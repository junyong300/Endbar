using System;
using System.Runtime.InteropServices;
using Windows.UI.Composition;
using Windows.UI.Composition.Desktop;

namespace Endbar.UI.CompositionIsland;

/// <summary>Desktop interop for Windows.UI.Composition (not projected by CsWinRT).</summary>
[ComImport, Guid("29E691FA-4567-4DCA-B319-D0F207EB6807"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ICompositorDesktopInterop
{
    void CreateDesktopWindowTarget(IntPtr hwnd, [MarshalAs(UnmanagedType.Bool)] bool isTopmost, out IntPtr result);

    void EnsureOnThread(uint threadId);
}

/// <summary>Lets the compositor wrap a DXGI composition swapchain as a surface.</summary>
[ComImport, Guid("25297D5C-3AD4-4C9C-B5CF-E36A38512330"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ICompositorInterop
{
    void CreateCompositionSurfaceForHandle(IntPtr swapChainHandle, out IntPtr surface);

    void CreateCompositionSurfaceForSwapChain(IntPtr swapChain, out IntPtr surface);

    void CreateGraphicsDevice(IntPtr renderingDevice, out IntPtr graphicsDevice);
}

internal static class DCompInterop
{
    public static DesktopWindowTarget CreateTarget(Compositor compositor, IntPtr hwnd, bool topmost)
    {
        var interop = WinRT.CastExtensions.As<ICompositorDesktopInterop>(compositor);
        interop.CreateDesktopWindowTarget(hwnd, topmost, out var abi);
        try
        {
            return WinRT.MarshalInspectable<DesktopWindowTarget>.FromAbi(abi);
        }
        finally
        {
            Marshal.Release(abi);
        }
    }
}
