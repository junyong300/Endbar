[CmdletBinding()]
param(
    [switch]$Deploy,
    [switch]$Run,
    [switch]$NoBuild
)

$ErrorActionPreference = 'Stop'
$project = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$repo = Split-Path $project -Parent
$publish = Join-Path $repo '_build\endbar-publish'
$install = Join-Path $env:LOCALAPPDATA 'Programs\Endbar'
$backupRoot = Join-Path $repo '_backup\installed'
$exeName = 'endbar.exe'

if (-not $NoBuild) {
    Write-Host "Publishing Endbar from $project ..."
    dotnet publish (Join-Path $project 'Endbar.Windows.csproj') -c Release -o $publish --nologo
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed ($LASTEXITCODE); installed app was not touched." }
}
if (-not (Test-Path (Join-Path $publish $exeName))) {
    throw "Published executable not found: $(Join-Path $publish $exeName)"
}

# Refuse to install a build that does not match the project version. A stale -NoBuild publish
# was how the installed app ended up older than the source.
$projectVersion = ([xml](Get-Content (Join-Path $project 'Endbar.Windows.csproj'))).Project.PropertyGroup.Version |
    Where-Object { $_ } | Select-Object -First 1
$publishedVersion = (Get-Item (Join-Path $publish 'endbar.dll')).VersionInfo.FileVersion
if ($projectVersion -and $publishedVersion -and $publishedVersion -notlike "$projectVersion*") {
    throw "Published build is $publishedVersion but the project is $projectVersion. Run without -NoBuild."
}

if ($Deploy) {
    $install = [IO.Path]::GetFullPath($install)
    if (-not $install.StartsWith([IO.Path]::GetFullPath($env:LOCALAPPDATA), [StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to deploy outside LocalAppData: $install"
    }
    $running = Get-CimInstance Win32_Process -Filter "Name='$exeName'" -ErrorAction SilentlyContinue |
        Where-Object { $_.ExecutablePath -and $_.ExecutablePath.StartsWith($install, [StringComparison]::OrdinalIgnoreCase) }
    foreach ($process in $running) { Stop-Process -Id $process.ProcessId -Force }
    Start-Sleep -Milliseconds 500

    if (Test-Path $install) {
        New-Item -ItemType Directory -Force -Path $backupRoot | Out-Null
        $backup = Join-Path $backupRoot (Get-Date -Format 'yyyyMMdd-HHmmss')
        Copy-Item -Path $install -Destination $backup -Recurse
        Write-Host "Backup: $backup"
    } else {
        New-Item -ItemType Directory -Force -Path $install | Out-Null
    }

    robocopy $publish $install /MIR /R:2 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Copy to install failed (robocopy $LASTEXITCODE). Backup is retained." }
    Write-Host "Installed to $install"
}

if ($Run -or $Deploy) {
    $runPath = if ($Deploy) { Join-Path $install $exeName } else { Join-Path $publish $exeName }
    Start-Process -FilePath $runPath
    Write-Host "Launched $runPath"
}



