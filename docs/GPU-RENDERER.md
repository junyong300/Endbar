# GPU island renderer (DirectComposition + Win2D)

The island currently renders with WPF controls. That path is smooth at 60 fps but its animation is
produced on the UI thread, so it cannot match a compositor-driven app (the Mac model). This
document records the replacement plan and the one prerequisite it needs on the machine.

## Prerequisite (once per machine)

Win2D 1.3 targets the **Windows App SDK** compositor (`Microsoft.UI.Composition`), and the Windows
App SDK's MSBuild targets need Visual Studio's AppxPackaging tasks:

```
Microsoft\VisualStudio\v17.0\AppxPackage\Microsoft.Build.AppxPackage.dll
Microsoft\VisualStudio\v17.0\AppxPackage\Microsoft.Build.Packaging.Pri.Tasks.dll
```

Install **Visual Studio 2022 Build Tools** with:

- `Microsoft.VisualStudio.Workload.ManagedDesktop`
- `Microsoft.VisualStudio.Workload.Universal` (ships the AppxPackage tasks)
- a Windows 11 SDK component

Verify:

```powershell
$vs = "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools"
Test-Path "$vs\MSBuild\Microsoft\VisualStudio\v17.0\AppxPackage\Microsoft.Build.AppxPackage.dll"
Test-Path "$vs\MSBuild\Microsoft\VisualStudio\v17.0\AppxPackage\Microsoft.Build.Packaging.Pri.Tasks.dll"
& "$vs\MSBuild\Current\Bin\MSBuild.exe" -version
```

Both paths must print `True`.

## Packages to add to Endbar.Windows.csproj

`Endbar.Windows.csproj` carries these commented out until the prerequisite is satisfied. Once it
is, uncomment them and build with the VS MSBuild (the AppxPackage tasks live under the VS install,
not the standalone `dotnet` SDK, which is why `dotnet build` reports MSB4062):

```xml
<PackageReference Include="Microsoft.WindowsAppSDK" Version="1.6.241114003" />
<PackageReference Include="Microsoft.Graphics.Win2D" Version="1.3.2" />
```

Unpackaged desktop apps also need:

```xml
<WindowsPackageType>None</WindowsPackageType>
```

and the Windows App SDK bootstrapper (or `WindowsAppSDKSelfContained=true`) so the runtime is
present at launch.

Build:

```powershell
& "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\MSBuild.exe" `
  Endbar.Windows\Endbar.Windows.csproj /restore /p:Configuration=Release
```

## Implementation order

1. **Host** — `Compositor` (Microsoft.UI.Composition) + `DesktopWindowTarget` on the island HWND
   (`CompositionIsland/DCompInterop.cs` already shows the interop shape for the system compositor;
   the WinAppSDK one has the same `ICompositorDesktopInterop` contract under its own namespace).
2. **Surface** — one `CompositionDrawingSurface` per layer; draw the pill, panel plate, rim and
   content with Win2D (`CanvasComposition.CreateDrawingSession`), once per content change.
3. **Morph on the compositor** — animate the visual's `Offset`, size and a
   `CompositionRoundedRectangleGeometry` clip with `CompositionAnimation`s so DWM interpolates at
   the display refresh rate, independent of our thread.
4. **Pages** — port one at a time (AI usage first), each behind `IslandRenderer = Composition`
   so the WPF shell remains the fallback until parity.

## Current state

- `CompositionIsland/DCompInterop.cs` — scaffold: system-compositor `DesktopWindowTarget` interop.
- `IslandRenderer` setting not yet added; the WPF shell is still the only renderer.
- The Win2D packages are added and reverted once already because of the missing tooling above;
  re-add them when the prerequisite passes.
