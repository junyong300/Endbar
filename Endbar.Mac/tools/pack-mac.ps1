# Builds Endbar.app for Apple Silicon from this Windows machine.
#   pwsh -File Endbar.Mac\tools\pack-mac.ps1
# Output: dist\Endbar.app and dist\Endbar-macOS-arm64.zip
#
# Two things this script must get right, or macOS refuses to open the app:
#   * zip entries use "/" separators — Compress-Archive writes "\", which macOS extracts as one
#     flat file name instead of an .app bundle;
#   * the bundle is ad-hoc signed on the Mac by the launcher, because an unsigned arm64 binary
#     is rejected by the kernel. We cannot codesign from Windows, so the script does it.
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

# ------------------------------------------------------------------ launcher scripts (LF only)

$common = @'
#!/bin/bash
# Shared setup: clear quarantine, set the executable bit, ad-hoc sign the bundle.
APP="Endbar.app"
BIN="$APP/Contents/MacOS/endbar"

if [ ! -d "$APP" ]; then
    echo "Endbar.app is not next to this script. Run the script from the unzipped folder:" >&2
    echo "    cd \"/path/to/Endbar-macOS-arm64\"" >&2
    exit 1
fi

# 1. Clear the download quarantine flag.
/usr/bin/xattr -dr com.apple.quarantine "$APP" 2>/dev/null || true

# 2. The zip carries no Unix modes, so make the binary executable.
/bin/chmod +x "$BIN" 2>/dev/null || true

# 3. Apple Silicon refuses unsigned code: ad-hoc sign the bundle. Needs no developer account.
if [ -x /usr/bin/codesign ]; then
    if ! /usr/bin/codesign --force --deep --sign - "$APP" 2>/tmp/endbar-codesign.log; then
        echo "Ad-hoc signing failed; see /tmp/endbar-codesign.log" >&2
        head -n 5 /tmp/endbar-codesign.log >&2
    fi
else
    echo "codesign not found (unexpected on macOS); trying to open anyway." >&2
fi
'@

$launcher = $common + @'

# 4. Launch.
/usr/bin/open "$APP"
echo "Endbar should now be running in the menu bar."
'@

$installer = $common + @'

# 4. Install into /Applications and launch from there.
TARGET="/Applications/$APP"
if [ -w /Applications ] || [ -w "$TARGET" ]; then
    /bin/rm -rf "$TARGET"
    /bin/cp -R "$APP" "$TARGET"
    /usr/bin/open "$TARGET"
    echo "Installed to $TARGET"
else
    echo "No write access to /Applications: copy Endbar.app there yourself, or run:" >&2
    echo "    sudo cp -R \"$APP\" /Applications/" >&2
    exit 1
fi
'@

$troubleshooter = @'
#!/bin/bash
# Prints what macOS thinks of this build. Paste the output when reporting a problem.
echo "== Endbar diagnostics =="
echo "macOS:   $(/usr/bin/sw_vers -productVersion) ($(/usr/bin/uname -m))"
echo "folder:  $(/bin/pwd)"
echo
echo "== Archive contents =="
/bin/ls -la
echo
if [ ! -d "Endbar.app" ]; then
    echo "PROBLEM: Endbar.app is missing. If you see a single item whose name contains"
    echo "         backslashes, the zip was built with the wrong separators."
    exit 1
fi
echo "== Bundle =="
/usr/bin/find "Endbar.app" -maxdepth 2 -print | /usr/bin/head -n 20
echo
BIN="Endbar.app/Contents/MacOS/endbar"
echo "== Binary =="
/usr/bin/file "$BIN"
echo "permissions: $(/bin/ls -l "$BIN")"
echo
echo "== Signature =="
/usr/bin/codesign -dv "Endbar.app" 2>&1 | /usr/bin/head -n 8
echo
echo "== Quarantine =="
/usr/bin/xattr -l "Endbar.app" 2>&1 | /usr/bin/head -n 5
echo
echo "== Launch attempt =="
/usr/bin/open "Endbar.app" 2>&1 || true
'@

foreach ($pair in @(
        @{ Name = 'run.command'; Body = $launcher },
        @{ Name = 'install.command'; Body = $installer },
        @{ Name = 'troubleshoot.command'; Body = $troubleshooter })) {
    $path = Join-Path $dist $pair.Name
    [IO.File]::WriteAllText($path, $pair.Body.Replace("`r`n", "`n"))
}

# ------------------------------------------------------------------ zip with forward slashes

if (Test-Path $zip) { Remove-Item $zip -Force }
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$archive = [IO.Compression.ZipFile]::Open($zip, [IO.Compression.ZipArchiveMode]::Create)
try {
    $appFull = [IO.Path]::GetFullPath($app).TrimEnd('\', '/')
    $appParent = Split-Path $appFull -Parent
    Get-ChildItem -LiteralPath $appFull -Recurse -File | ForEach-Object {
        $relative = $_.FullName.Substring($appParent.Length + 1).Replace('\', '/')
        $entry = $archive.CreateEntry($relative, [IO.Compression.CompressionLevel]::Optimal)
        # Preserve an executable bit for Mach-O binaries, plain files otherwise.
        $mode = if ($_.Extension -eq '' -or $_.FullName -like '*MacOS*') { 0x81ED } else { 0x81A4 }  # 0755 / 0644
        $entry.ExternalAttributes = $mode -shl 16
        $source = [IO.File]::OpenRead($_.FullName)
        try {
            $target = $entry.Open()
            try { $source.CopyTo($target) } finally { $target.Dispose() }
        }
        finally { $source.Dispose() }
    }

    foreach ($name in 'run.command', 'install.command', 'troubleshoot.command') {
        $path = Join-Path $dist $name
        $entry = $archive.CreateEntry($name, [IO.Compression.CompressionLevel]::Optimal)
        $entry.ExternalAttributes = 0x81ED -shl 16   # 0755
        $bytes = [IO.File]::ReadAllBytes($path)
        $target = $entry.Open()
        try { $target.Write($bytes, 0, $bytes.Length) } finally { $target.Dispose() }
    }
}
finally { $archive.Dispose() }

# Fail loudly if separators regressed: macOS turns "\" into part of the file name.
$check = [IO.Compression.ZipFile]::OpenRead($zip)
try {
    $bad = $check.Entries | Where-Object { $_.FullName.Contains('\') }
    if ($bad) { throw ("Zip entries use backslashes: " + ($bad | Select-Object -First 1).FullName) }
    $exe = $check.Entries | Where-Object { $_.FullName -eq 'Endbar.app/Contents/MacOS/endbar' }
    if (-not $exe) { throw "Executable entry missing from the archive" }
    Write-Host ("Entries: " + $check.Entries.Count + " (forward slashes verified)")
}
finally { $check.Dispose() }

$sizeMb = [math]::Round((Get-Item $zip).Length / 1MB, 1)
Write-Host "App bundle: $app"
Write-Host "Archive:    $zip ($sizeMb MB)"

