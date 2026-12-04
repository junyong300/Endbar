# Builds Endbar for macOS from this Windows machine: one archive with both Apple Silicon and
# Intel bundles, so a single download runs on either Mac.
#   pwsh -File Endbar.Mac\tools\pack-mac.ps1
# Output: dist\release\Endbar-<version>-macos-universal.zip
#
# Two things this script must get right, or macOS refuses to open the app:
#   * zip entries use "/" separators — Compress-Archive writes "\", which macOS extracts as one
#     flat file name instead of an .app bundle;
#   * the bundle is ad-hoc signed on the Mac by the launcher, because an unsigned arm64 binary
#     is rejected by the kernel. We cannot codesign from Windows, so the script does it.
[CmdletBinding()]
param(
    [switch]$NoBuild,
    [string]$UpdateManifestUrl = ''
)

$ErrorActionPreference = 'Stop'
$macRoot = Split-Path $PSScriptRoot -Parent
$repo = Split-Path $macRoot -Parent
$project = Join-Path $macRoot 'Endbar.Mac.csproj'
$dist = Join-Path $repo 'dist'
$releaseDir = Join-Path $dist 'release'
$packageDir = Join-Path $repo '_build/release/macos'
$version = ([xml](Get-Content $project -Raw)).Project.PropertyGroup | Where-Object Version | Select-Object -First 1 -ExpandProperty Version
if (-not $version) { throw 'Could not read the macOS project version.' }
$zip = Join-Path $releaseDir "Endbar-$version-macos-universal.zip"
New-Item -ItemType Directory -Force -Path $releaseDir | Out-Null
New-Item -ItemType Directory -Force -Path $packageDir | Out-Null

$targets = @(
    @{ Rid = 'osx-arm64'; Publish = Join-Path $repo '_build\mac-arm64'; App = Join-Path $dist 'Endbar.app' },
    @{ Rid = 'osx-x64';   Publish = Join-Path $repo '_build\mac-x64';   App = Join-Path $dist 'Endbar-x64.app' }
)

foreach ($target in $targets) {
    if ($NoBuild -and (Test-Path (Join-Path $target.Publish 'endbar'))) { continue }
    Write-Host "Publishing Endbar for $($target.Rid) ..."
    $publishArgs = @(
        'publish', $project, '-c', 'Release', '-r', $target.Rid, '--self-contained', 'true',
        '-p:PublishSingleFile=true', '-p:IncludeNativeLibrariesForSelfExtract=true',
        '-o', $target.Publish, '--nologo'
    )
    if (-not [string]::IsNullOrWhiteSpace($UpdateManifestUrl)) {
        $publishArgs += "-p:EndbarUpdateManifestUrl=$UpdateManifestUrl"
    }
    & dotnet @publishArgs
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed for $($target.Rid) ($LASTEXITCODE)" }
}

foreach ($target in $targets) {
    if (-not (Test-Path (Join-Path $target.Publish 'endbar'))) {
        throw "Published executable not found: $(Join-Path $target.Publish 'endbar')"
    }
    if (Test-Path $target.App) { Remove-Item $target.App -Recurse -Force }
    New-Item -ItemType Directory -Force -Path (Join-Path $target.App 'Contents\MacOS') | Out-Null
    New-Item -ItemType Directory -Force -Path (Join-Path $target.App 'Contents\Resources') | Out-Null
    Copy-Item (Join-Path $target.Publish '*') (Join-Path $target.App 'Contents\MacOS') -Recurse -Force
    Copy-Item (Join-Path $macRoot 'packaging\Info.plist') (Join-Path $target.App 'Contents\Info.plist') -Force
}

# ------------------------------------------------------------------ launcher scripts (LF only)

$common = @'
#!/bin/bash
# Shared setup: pick the right architecture, clear quarantine, set the exec bit, ad-hoc sign.
set -u
cd "$(dirname "$0")" || exit 1

ARCH=$(/usr/bin/uname -m)
if [ "$ARCH" = "arm64" ]; then
    SOURCE="Endbar.app"
else
    SOURCE="Endbar-x64.app"
fi

if [ ! -d "$SOURCE" ]; then
    echo "Expected $SOURCE next to this script." >&2
    echo "Unzip the Endbar macOS release archive and run the script from inside that folder." >&2
    exit 1
fi

APP="Endbar.app"
if [ "$SOURCE" != "$APP" ]; then
    # Keep the bundle name the installer and LaunchAgent expect.
    /bin/rm -rf "$APP"
    /bin/mv "$SOURCE" "$APP"
fi

BIN="$APP/Contents/MacOS/endbar"
echo "Mac architecture: $ARCH  →  using $SOURCE"

/usr/bin/xattr -dr com.apple.quarantine "$APP" 2>/dev/null || true
/bin/chmod +x "$BIN" 2>/dev/null || true

if [ -x /usr/bin/codesign ]; then
    if ! /usr/bin/codesign --force --deep --sign - "$APP" 2>/tmp/endbar-codesign.log; then
        echo "Ad-hoc signing failed (see /tmp/endbar-codesign.log):" >&2
        /usr/bin/head -n 5 /tmp/endbar-codesign.log >&2
    fi
fi

# Fail with the real reason instead of launchd's generic message.
FILE_INFO=$(/usr/bin/file "$BIN" 2>/dev/null)
case "$FILE_INFO" in
    *arm64*) ;;
    *x86_64*) ;;
    *) echo "Unexpected binary: $FILE_INFO" >&2 ;;
esac
'@

$launcher = $common + @'

/usr/bin/open "$APP" || {
    echo "Launch failed. Run 'bash troubleshoot.command' and paste the output." >&2
    exit 1
}
echo "Endbar should now be running in the menu bar."
'@

$installer = $common + @'

TARGET="/Applications/Endbar.app"
if [ -w /Applications ] || [ -w "$TARGET" ]; then
    /bin/rm -rf "$TARGET"
    /bin/cp -R "$APP" "$TARGET" || { echo "Copy to /Applications failed." >&2; exit 1; }
    /usr/bin/open "$TARGET" || { echo "Installed, but launching failed." >&2; exit 1; }
    echo "Installed to $TARGET"
else
    echo "No write access to /Applications. Run:" >&2
    echo "    sudo cp -R \"$APP\" /Applications/" >&2
    exit 1
fi
'@

$troubleshooter = @'
#!/bin/bash
# Prints what macOS thinks of this build. Paste the output when reporting a problem.
echo "== Endbar diagnostics =="
echo "macOS:   $(/usr/bin/sw_vers -productVersion)"
echo "chip:    $(/usr/bin/uname -m)   (arm64 = Apple Silicon, x86_64 = Intel)"
echo "folder:  $(/bin/pwd)"
echo
echo "== Archive contents =="
/bin/ls -la
echo
for CANDIDATE in Endbar.app Endbar-x64.app; do
    [ -d "$CANDIDATE" ] || continue
    echo "== $CANDIDATE =="
    BIN="$CANDIDATE/Contents/MacOS/endbar"
    /usr/bin/file "$BIN" 2>&1
    /bin/ls -l "$BIN" 2>&1
    /usr/bin/codesign -dv "$CANDIDATE" 2>&1 | /usr/bin/head -n 6
    /usr/bin/xattr -l "$CANDIDATE" 2>&1 | /usr/bin/head -n 4
    echo
done
if [ ! -d "Endbar.app" ] && [ ! -d "Endbar-x64.app" ]; then
    echo "PROBLEM: no .app bundle found. If the folder contains one item whose name has"
    echo "         backslashes in it, the zip was built with the wrong separators."
    exit 1
fi
echo "== Launch attempt =="
/usr/bin/open Endbar.app 2>&1 || true
echo
echo "If you see 'Bad CPU type', the bundle does not match this Mac:"
echo "  Apple Silicon needs Endbar.app (arm64); Intel needs Endbar-x64.app."
'@

$readme = @'
Endbar for macOS
================

1. Unzip this folder.
2. In Terminal, inside this folder, run:

       bash install.command      # copies to /Applications and opens it

   or, to try it without installing:

       bash run.command

Use "bash <script>", not "./<script>": Finder's unzip does not keep the executable bit.

The script picks the right bundle for your Mac (Apple Silicon or Intel), clears the download
quarantine flag and ad-hoc signs it. No Apple developer account, no sudo needed.

If Endbar refuses to start, run:

       bash troubleshoot.command

and send the output.
'@

foreach ($pair in @(
        @{ Name = 'run.command'; Body = $launcher },
        @{ Name = 'install.command'; Body = $installer },
        @{ Name = 'troubleshoot.command'; Body = $troubleshooter },
        @{ Name = 'README.txt'; Body = ($readme + "`n") })) {
    $path = Join-Path $packageDir $pair.Name
    [IO.File]::WriteAllText($path, $pair.Body.Replace("`r`n", "`n"))
}

# ------------------------------------------------------------------ zip with forward slashes

if (Test-Path $zip) { Remove-Item $zip -Force }
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$archive = [IO.Compression.ZipFile]::Open($zip, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($target in $targets) {
        $appFull = [IO.Path]::GetFullPath($target.App).TrimEnd('\', '/')
        $appParent = Split-Path $appFull -Parent
        Get-ChildItem -LiteralPath $appFull -Recurse -File | ForEach-Object {
            $relative = $_.FullName.Substring($appParent.Length + 1).Replace('\', '/')
            $entry = $archive.CreateEntry($relative, [IO.Compression.CompressionLevel]::Optimal)
            $mode = if ($_.Extension -eq '' -or $_.FullName -like '*MacOS*') { 0x81ED } else { 0x81A4 }  # 0755 / 0644
            $entry.ExternalAttributes = $mode -shl 16
            $source = [IO.File]::OpenRead($_.FullName)
            try {
                $outStream = $entry.Open()
                try { $source.CopyTo($outStream) } finally { $outStream.Dispose() }
            }
            finally { $source.Dispose() }
        }
    }

    foreach ($name in 'run.command', 'install.command', 'troubleshoot.command') {
        $path = Join-Path $packageDir $name
        $entry = $archive.CreateEntry($name, [IO.Compression.CompressionLevel]::Optimal)
        $entry.ExternalAttributes = 0x81ED -shl 16   # 0755
        $bytes = [IO.File]::ReadAllBytes($path)
        $outStream = $entry.Open()
        try { $outStream.Write($bytes, 0, $bytes.Length) } finally { $outStream.Dispose() }
    }

    $readmeEntry = $archive.CreateEntry('README.txt', [IO.Compression.CompressionLevel]::Optimal)
    $readmeEntry.ExternalAttributes = 0x81A4 -shl 16
    $readmeBytes = [IO.File]::ReadAllBytes((Join-Path $packageDir 'README.txt'))
    $outStream = $readmeEntry.Open()
    try { $outStream.Write($readmeBytes, 0, $readmeBytes.Length) } finally { $outStream.Dispose() }
}
finally { $archive.Dispose() }

# Fail loudly if separators regressed: macOS turns "\" into part of the file name.
$check = [IO.Compression.ZipFile]::OpenRead($zip)
try {
    $bad = $check.Entries | Where-Object { $_.FullName.Contains('\') }
    if ($bad) { throw ("Zip entries use backslashes: " + ($bad | Select-Object -First 1).FullName) }
    foreach ($required in 'Endbar.app/Contents/MacOS/endbar', 'Endbar-x64.app/Contents/MacOS/endbar') {
        if (-not ($check.Entries | Where-Object { $_.FullName -eq $required })) {
            throw "Missing from archive: $required"
        }
    }
    Write-Host ("Entries: " + $check.Entries.Count + " (forward slashes verified)")
}
finally { $check.Dispose() }

$sizeMb = [math]::Round((Get-Item $zip).Length / 1MB, 1)
Write-Host "Bundles:    $($targets.App -join ', ')"
Write-Host "Archive:    $zip ($sizeMb MB)"
