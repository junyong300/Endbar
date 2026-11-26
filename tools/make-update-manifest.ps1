# Builds latest.json (the updater manifest) from CHANGELOG.md plus the packaged artifacts.
#   pwsh -File tools\make-update-manifest.ps1 -BaseUrl https://example.com/releases
param(
    [string]$BaseUrl = "",
    [string]$WindowsZip = "",
    [string]$MacZip = "",
    [string]$Out = ""
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (-not $Out) { $Out = Join-Path $root 'dist\latest.json' }

function Get-ZipInfo([string]$path) {
    if (-not $path -or -not (Test-Path $path)) { return $null }
    $file = Get-Item $path
    return [pscustomobject]@{
        Name = $file.Name
        Size = $file.Length
        Sha  = (Get-FileHash $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    }
}

# --- parse CHANGELOG.md into versioned note lists -------------------------
$changelog = Join-Path $root 'CHANGELOG.md'
if (-not (Test-Path $changelog)) { throw "CHANGELOG.md not found at $changelog" }

$releases = @()
$current = $null
$lastNote = -1
foreach ($line in Get-Content $changelog) {
    if ($line -match '^##\s+([0-9]+\.[0-9]+\.[0-9]+[0-9A-Za-z\.\-]*)\s*(?:—|-|:)?\s*(.*)$') {
        $current = [pscustomobject]@{
            version = $Matches[1]
            date    = $Matches[2].Trim()
            notes   = [System.Collections.Generic.List[string]]::new()
        }
        $releases += $current
        $lastNote = -1
        continue
    }
    if ($null -eq $current) { continue }
    if ($line -match '^\s*[-*]\s+(.+)$') {
        # A new bullet starts a note; following plain lines are wrapped continuations of it.
        $current.notes.Add($Matches[1].Trim())
        $lastNote = $current.notes.Count - 1
    }
    elseif ($line.Trim().Length -eq 0) {
        $lastNote = -1
    }
    elseif ($lastNote -ge 0) {
        $current.notes[$lastNote] = $current.notes[$lastNote] + ' ' + $line.Trim()
    }
}

if ($releases.Count -eq 0) { throw "No '## <version>' sections found in CHANGELOG.md" }

# --- attach artifacts to the newest release -------------------------------
$assets = @()
$win = Get-ZipInfo $WindowsZip
if ($win) {
    $url = if ($BaseUrl) { "$($BaseUrl.TrimEnd('/'))/$($win.Name)" } else { $win.Name }
    $assets += [ordered]@{ platform = 'windows'; url = $url; size = $win.Size; sha256 = $win.Sha }
}
$mac = Get-ZipInfo $MacZip
if ($mac) {
    $url = if ($BaseUrl) { "$($BaseUrl.TrimEnd('/'))/$($mac.Name)" } else { $mac.Name }
    $assets += [ordered]@{ platform = 'macos'; url = $url; size = $mac.Size; sha256 = $mac.Sha }
}

$manifest = [ordered]@{
    generatedAt = (Get-Date).ToUniversalTime().ToString('o')
    releases    = @($releases | ForEach-Object {
        [ordered]@{
            version     = $_.version
            title       = "Endbar $($_.version)"
            publishedAt = $_.date
            notes       = @($_.notes)
            assets      = if ($_ -eq $releases[0]) { $assets } else { @() }
        }
    })
}

$dir = Split-Path $Out -Parent
if ($dir -and -not (Test-Path $dir)) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
$manifest | ConvertTo-Json -Depth 6 | Set-Content -Path $Out -Encoding UTF8
Write-Host "Manifest: $Out"
Write-Host ("Releases: " + (($releases | ForEach-Object { $_.version }) -join ', '))
if ($assets.Count -gt 0) { Write-Host ("Assets: " + (($assets | ForEach-Object { "$($_.platform) $([math]::Round($_.size/1MB,1)) MB" }) -join ', ')) }


