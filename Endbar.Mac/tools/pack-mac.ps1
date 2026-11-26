# Builds Endbar.app for Apple Silicon from this Windows machine.
#   powershell -File tools\pack-mac.ps1
# Output: dist\Endbar.app and dist\Endbar-macOS-arm64.zip
[CmdletBinding()]
param(
    [switch]$NoBuild
)

$ErrorActionPreference = 'Stop'
$macRoot = Split-Path $PSScriptRoot -Parent
$repo = Split-Path $macRoot -Parent
$project = Join-Path $macRoot 'Endbar.Mac.csproj'
$publish = Join-Path $repo '_build\mac-arm64'
$dist = Join-Path $repo 'dist'
$app = Join-Path $dist 'Endbar.app'
$zip = Join-Path $dist 'Endbar-macOS-arm64.zip'

if (-not $NoBuild) {
    Write-Host "Publishing Endbar for osx-arm64 ..."
    dotnet publish $project -c Release -r osx-arm64 --self-contained true `
        -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
        -o $publish --nologo
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed ($LASTEXITCODE)" }
}

if (-not (Test-Path (Join-Path $publish 'endbar'))) {
    throw "Published executable not found: $(Join-Path $publish 'endbar')"
}

if (Test-Path $app) { Remove-Item $app -Recurse -Force }
New-Item -ItemType Directory -Force -Path (Join-Path $app 'Contents\MacOS') | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $app 'Contents\Resources') | Out-Null
Copy-Item (Join-Path $publish '*') (Join-Path $app 'Contents\MacOS') -Recurse -Force
Copy-Item (Join-Path $macRoot 'packaging\Info.plist') (Join-Path $app 'Contents\Info.plist') -Force

# The launcher script must be LF-only: CRLF makes bash fail with "bad interpreter".
$launcher = @'
#!/bin/bash
# First run: clears the download quarantine flag, makes the binary executable, then opens Endbar.
set -e
cd "$(dirname "$0")"
xattr -dr com.apple.quarantine Endbar.app 2>/dev/null || true
chmod +x Endbar.app/Contents/MacOS/endbar
open Endbar.app
'@
[IO.File]::WriteAllText((Join-Path $dist 'run.command'), $launcher.Replace("`r`n", "`n"))

# Optional: copy into /Applications so Endbar appears in Spotlight and can start at login.
$installer = @'
#!/bin/bash
# Installs Endbar.app into /Applications and opens it.
set -e
cd "$(dirname "$0")"
xattr -dr com.apple.quarantine Endbar.app 2>/dev/null || true
chmod +x Endbar.app/Contents/MacOS/endbar
if [ -w /Applications ]; then
    rm -rf "/Applications/Endbar.app"
    cp -R "Endbar.app" /Applications/
    open "/Applications/Endbar.app"
else
    echo "Copy Endbar.app into /Applications yourself, then open it."
fi
'@
[IO.File]::WriteAllText((Join-Path $dist 'install.command'), $installer.Replace("`r`n", "`n"))

if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path $app, (Join-Path $dist 'run.command'), (Join-Path $dist 'install.command') -DestinationPath $zip -Force

$sizeMb = [math]::Round((Get-Item $zip).Length / 1MB, 1)
Write-Host "App bundle: $app"
Write-Host "Archive:    $zip ($sizeMb MB)"
