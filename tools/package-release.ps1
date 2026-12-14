[CmdletBinding()]
param(
    [string]$BaseUrl = ''
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$windowsProject = Join-Path $repo 'Endbar.Windows/Endbar.Windows.csproj'
$version = ([xml](Get-Content $windowsProject -Raw)).Project.PropertyGroup |
    Where-Object Version | Select-Object -First 1 -ExpandProperty Version
if (-not $version) { throw 'Could not read the Windows project version.' }
if ($env:GITHUB_EVENT_NAME -eq 'release' -and [string]::IsNullOrWhiteSpace($BaseUrl)) {
    throw 'A release build must provide the GitHub release asset URL base.'
}
if ($BaseUrl) {
    $baseUri = $null
    if (-not [Uri]::TryCreate($BaseUrl, [UriKind]::Absolute, [ref]$baseUri) -or $baseUri.Scheme -notin 'https', 'http') {
        throw "BaseUrl must be an absolute HTTP(S) URL: $BaseUrl"
    }
}
if ($env:GITHUB_EVENT_NAME -eq 'release' -and $env:GITHUB_REF_NAME) {
    $tagVersion = $env:GITHUB_REF_NAME -replace '^v', ''
    if ($tagVersion -ne $version) {
        throw "Release tag $($env:GITHUB_REF_NAME) does not match project version $version."
    }
}

$releaseDir = Join-Path $repo 'dist/release'
$windowsPublish = Join-Path $repo '_build/release/windows-x64'
$releaseBuildRoot = Join-Path $repo '_build/release/windows-build'
$updateManifestUrl = if ($BaseUrl) { "$($BaseUrl.TrimEnd('/'))/latest.json" } else { '' }
$windowsZip = Join-Path $releaseDir "Endbar-$version-windows-x64.zip"
New-Item -ItemType Directory -Force -Path $releaseDir | Out-Null

Write-Host 'Publishing Windows x64...'
$publishArgs = @(
    'publish', $windowsProject, '-c', 'Release', '-r', 'win-x64', '--self-contained', 'true',
    '-p:PublishSingleFile=true', '-p:IncludeNativeLibrariesForSelfExtract=true',
    "-p:BaseOutputPath=$(Join-Path $releaseBuildRoot 'bin')/",
    '-o', $windowsPublish, '--nologo'
)
if ($updateManifestUrl) { $publishArgs += "-p:EndbarUpdateManifestUrl=$updateManifestUrl" }
& dotnet @publishArgs
if ($LASTEXITCODE -ne 0) { throw "Windows publish failed ($LASTEXITCODE)." }
if (-not (Test-Path (Join-Path $windowsPublish 'endbar.exe'))) {
    throw 'Windows executable was not produced.'
}

if (Test-Path $windowsZip) { Remove-Item -LiteralPath $windowsZip -Force }
Compress-Archive -Path (Join-Path $windowsPublish '*') -DestinationPath $windowsZip -CompressionLevel Optimal

Write-Host 'Packaging the universal macOS build...'
& (Join-Path $repo 'Endbar.Mac/tools/pack-mac.ps1') -UpdateManifestUrl $updateManifestUrl
if ($LASTEXITCODE -and $LASTEXITCODE -ne 0) { throw "macOS packaging failed ($LASTEXITCODE)." }

$expected = @(
    (Join-Path $releaseDir "Endbar-$version-windows-x64.zip"),
    (Join-Path $releaseDir "Endbar-$version-macos-universal.zip")
)
foreach ($archive in $expected) {
    if (-not (Test-Path -LiteralPath $archive)) { throw "Missing release archive: $archive" }
}

& (Join-Path $PSScriptRoot 'make-update-manifest.ps1') `
    -BaseUrl $BaseUrl -WindowsZip $expected[0] -MacZip $expected[1] `
    -Out (Join-Path $releaseDir 'latest.json')
if ($LASTEXITCODE -and $LASTEXITCODE -ne 0) { throw "Release manifest generation failed ($LASTEXITCODE)." }

$manifest = Get-Content -LiteralPath (Join-Path $releaseDir 'latest.json') -Raw | ConvertFrom-Json
$latest = $manifest.releases | Sort-Object { [version]($_.version -split '-')[0] } -Descending | Select-Object -First 1
if ($latest.version -ne $version) { throw "Manifest version $($latest.version) does not match project version $version." }
if (@($latest.assets).Count -ne 2) { throw 'The latest manifest must list exactly the Windows and macOS assets.' }
foreach ($platform in 'windows', 'macos') {
    $asset = $latest.assets | Where-Object platform -eq $platform | Select-Object -First 1
    if (-not $asset) { throw "Manifest is missing the $platform asset." }
    $assetName = [IO.Path]::GetFileName($asset.url.Replace('/', '\'))
    $archive = $expected | Where-Object { (Get-Item -LiteralPath $_).Name -eq $assetName } | Select-Object -First 1
    if (-not $archive) { throw "Manifest $platform URL does not name a packaged archive: $($asset.url)" }
    if ($BaseUrl) {
        $assetUri = $null
        if (-not [Uri]::TryCreate($asset.url, [UriKind]::Absolute, [ref]$assetUri) -or $assetUri.Scheme -notin 'https', 'http') {
            throw "Release asset URL is not an absolute HTTP(S) URL: $($asset.url)"
        }
    }
    $actualSha = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($actualSha -ne $asset.sha256.ToLowerInvariant()) { throw "Manifest checksum mismatch for $platform." }
}

# Remove the legacy duplicate archives after both new archives and the manifest exist.
$legacyAssets = @(
    'dist/Endbar-macOS-arm64.zip',
    'dist/Endbar-macOS.zip',
    'setup/Endbar-win-x64.zip',
    'setup/Endbar-win-x64_2.7z'
)
foreach ($relativePath in $legacyAssets) {
    $legacyPath = Join-Path $repo $relativePath
    if (Test-Path -LiteralPath $legacyPath -PathType Leaf) {
        $resolvedPath = (Resolve-Path -LiteralPath $legacyPath).Path
        if (-not $resolvedPath.StartsWith($repo + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
            throw "Refusing to remove a path outside the repository: $resolvedPath"
        }
        Remove-Item -LiteralPath $resolvedPath -Force
    }
}

# Keep the official download directory to two platform archives and updater metadata.
$allowed = @($expected[0], $expected[1], (Join-Path $releaseDir 'latest.json'))
Get-ChildItem -LiteralPath $releaseDir -File | Where-Object { $_.FullName -notin $allowed } |
    Remove-Item -Force

Write-Host 'Release archives:'
$expected | ForEach-Object { Get-Item -LiteralPath $_ | Select-Object Name, Length }
