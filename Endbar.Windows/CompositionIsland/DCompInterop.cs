using System;
using System.Runtime.InteropServices;
using Windows.UI.Composition;
using Windows.UI.Composition.Desktop;

namespace Endbar.UI.CompositionIsland;

/// <summary>Desktop interop for Windows.UI.Composition (not projected by CsWinRT).</summary>
[ComImport, Guid("29E691FA-4567-4DCA-B319-D0F207EB6807"), InterfaceType(ComInterfaceType.InterfaceIsIInspectable)]
internal interface ICompositorDesktopInterop
{
    void CreateDesktopWindowTarget(IntPtr hwnd, [MarshalAs(UnmanagedType.Bool)] bool isTopmost, out IntPtr result);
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
