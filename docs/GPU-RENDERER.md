# GPU island renderer (DirectComposition)

The island renders with WPF controls today. That path is smooth at 60 fps but its animation is
produced on the UI thread, so it cannot match a compositor-driven app (the Mac model). This file
records what was tried, what the platform allows, and the plan.

## Finding: Win2D cannot draw a Win32 DComp target

Two facts, both verified on this machine:

1. `Microsoft.Graphics.Win2D` 1.3 targets the **Windows App SDK** compositor
   (`Microsoft.UI.Composition`), not the system one.
2. The Windows App SDK compositor has **no public desktop-window target**. `DesktopWindowTarget`
   exists only in the system `Windows.UI.Composition`, and the WinAppSDK headers ship no
   `CreateDesktopWindowTarget` (`include/winrt/Microsoft.UI.Composition.Interop.h` declares only
   the drawing-surface, graphics-device, compositor and visual-interaction interops).

So Win2D can only paint inside WinUI 3 XAML hosting, not on an HWND-owned composition target. That
rules out "Win2D + DComp on a plain island window".

## What does work on Windows

- **System `Windows.UI.Composition` + `DesktopWindowTarget`** — already scaffolded in
  `Endbar.Windows/CompositionIsland/DCompInterop.cs` (`Compositor` →
  `ICompositorDesktopInterop` (raw COM, CsWinRT doesn't project it) → `DesktopWindowTarget`).
- **Content** for that surface: `ICompositionDrawingSurfaceInterop.BeginDraw` (IID
  `2D6355C2-AD57-4EAE-92E4-4C3EFF65D578`) hands back an `ID2D1DeviceContext`. Drawing on it needs
  Direct2D/DirectWrite interop. Two workable options:
  - **GDI content, D2D upload** — render the island into a 32-bit DIB with GDI (ClearType text,
    rounded rects, bars), upload it as a `ID2D1Bitmap` once per content change, and let the
    compositor own the morph. No DWrite needed.
  - **Raw D2D/DWrite** — declare `ID2D1Factory1`/`ID2D1DeviceContext`/`IDWriteFactory` by hand
    (SharpDX's D2D/DComp/DXGI packages are available; `SharpDX.DirectWrite` is no longer
    published, so text is hand-interop either way).

## Build tooling (solved, no install needed)

Win2D *builds* on this machine once MSBuild comes from **Visual Studio Community**, which already
has the AppxPackaging tasks:

```powershell
& "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" `
  Endbar.Windows\Endbar.Windows.csproj /restore /p:Configuration=Debug
```

The standalone `dotnet` SDK cannot do it (`MSB4062`, missing
`Microsoft\VisualStudio\v17.0\AppxPackage\Microsoft.Build.AppxPackage.dll`). The packages stay
commented out in the csproj for reference.

## Plan

1. Win32 island window (`WS_EX_NOREDIRECTIONBITMAP`, tool window, no activate, topmost).
2. `Compositor` + `DesktopWindowTarget` from `DCompInterop`.
3. `CompositionGraphicsDevice` → `CompositionDrawingSurface`; content rasterised to a DIB (GDI)
   and uploaded as a D2D bitmap once per content change.
4. **Morph on the compositor**: `CompositionAnimation`s on the visual's offset/size and a
   `CompositionRoundedRectangleGeometry` clip, so DWM interpolates at the display refresh,
   independent of the app thread.
5. Pages ported one at a time (AI usage first) behind `IslandRenderer = Composition`; the WPF
   shell stays the fallback until parity.

## Current state

- `CompositionIsland/DCompInterop.cs` — system-compositor `DesktopWindowTarget` interop (compiles).
- No `IslandRenderer` switch yet; the WPF shell is the only renderer.
