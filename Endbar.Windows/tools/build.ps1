# Full snapshot build: copies the whole app tree (minus bin/obj) to _build and builds there,
# so concurrent agent builds cannot lock each other out.
param([switch]$Run, [string]$RenderArgs, [switch]$NoBuild)
$ErrorActionPreference = "Continue"
$root = "C:\Users\jyp\Projects\endbar"
$src = Join-Path $root "Endbar"
$dst = Join-Path $root "_build"
$stamp = Get-Date -Format "HH:mm:ss"

Get-CimInstance Win32_Process -Filter "Name='dotnet.exe'" | Where-Object { $_.CommandLine -match '_build.endbar.dll' } |
  ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }

if (Test-Path $dst) { Remove-Item $dst -Recurse -Force -ErrorAction SilentlyContinue }
New-Item -ItemType Directory -Force -Path $dst | Out-Null
robocopy $src $dst /E /XD bin obj .git tools /NFL /NDL /NJH /NJS /NP /R:1 /W:1 | Out-Null

Push-Location $dst
try {
  if (-not $NoBuild) {
    Write-Host "[$stamp] building snapshot..."
    $out = dotnet build -v q --nologo -m:1 -nodeReuse:false /p:UseSharedCompilation=false 2>&1
    $errs = $out | Select-String -Pattern ": error"
    if ($errs) {
      Write-Host "BUILD ERRORS:"
      $errs | ForEach-Object { $_.Line.Trim() } | Sort-Object -Unique | Select-Object -First 12
      if (-not $Run -and -not $RenderArgs) { return }
    } else { Write-Host "build ok" }
  }
  $exe = Join-Path $dst "bin\Debug\net9.0-windows10.0.19041.0\win-x64\endbar.dll"
  if ($Run) {
    Write-Host "running $exe"
    Start-Process -FilePath "dotnet" -ArgumentList "`"$exe`"" -WindowStyle Hidden
  }
  if ($RenderArgs) {
    Write-Host "rendering..."
    dotnet run --no-build -- $RenderArgs.Split("|") 2>&1 | Select-Object -Last 40
  }
} finally { Pop-Location }

