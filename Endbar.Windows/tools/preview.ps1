# Builds a private snapshot of the app that only contains the Lead's shell + builtin widgets.
# Teammates' in-progress folders are excluded so a half-written widget cannot block the Lead's checks.
param([switch]$Run, [string]$RenderArgs)
$ErrorActionPreference = "Continue"
$root = "C:\Users\jyp\Projects\endbar"
$src  = Join-Path $root "Endbar"
$dst  = Join-Path $root "_preview"

# stop any running copy so the copy/build is not blocked by locked files
Get-CimInstance Win32_Process -Filter "Name='dotnet.exe'" |
  Where-Object { $_.CommandLine -match 'endbar.dll' } |
  ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
Get-Process endbar -ErrorAction SilentlyContinue | ForEach-Object { $_.Kill() }
Start-Sleep -Milliseconds 400

if (Test-Path $dst) {
  Remove-Item $dst -Recurse -Force -ErrorAction SilentlyContinue
  if (Test-Path $dst) { $dst = Join-Path $root "_preview2"; if (Test-Path $dst) { Remove-Item $dst -Recurse -Force -ErrorAction SilentlyContinue } }
}
New-Item -ItemType Directory -Force -Path $dst | Out-Null
robocopy $src $dst /E /XD bin obj .git /NFL /NDL /NJH /NJS /NP /R:2 /W:1 | Out-Null
$drop = @("UI\Widgets\System","UI\Widgets\Ai","UI\Widgets\Finance","UI\Widgets\Productivity","UI\Widgets\Clocks",
          "UI\Widgets\Media","UI\Widgets\Files","UI\Widgets\Web","UI\Widgets\WeatherData","UI\Windows","tools")
foreach ($d in $drop) { $p = Join-Path $dst $d; if (Test-Path $p) { Remove-Item $p -Recurse -Force -ErrorAction SilentlyContinue } }

@"
using System.Windows;
namespace Endbar.UI;
public sealed class PickerWindow : Window
{
    private static PickerWindow? _i;
    public static void ShowSingleton() { _i ??= new PickerWindow { Width = 900, Height = 600, Title = "Widgets" }; _i.Show(); _i.Activate(); }
}
"@ | Set-Content (Join-Path $dst "UI\PickerWindow.cs") -Encoding utf8
@"
using System.Windows;
namespace Endbar.UI;
public sealed class SettingsWindow : Window
{
    private static SettingsWindow? _i;
    public static void ShowSingleton() { _i ??= new SettingsWindow { Width = 900, Height = 620, Title = "Settings" }; _i.Show(); _i.Activate(); }
}
"@ | Set-Content (Join-Path $dst "UI\SettingsWindow.cs") -Encoding utf8

Push-Location $dst
try {
  $build = dotnet build -v q --nologo 2>&1
  $errs = $build | Select-String -Pattern ": error"
  if ($errs) { Write-Host "BUILD ERRORS:"; $errs | Select-Object -First 10 }
  if ($Run) { dotnet run --no-build }
  if ($RenderArgs) { dotnet run --no-build -- $RenderArgs.Split("|") }
} finally { Pop-Location }
