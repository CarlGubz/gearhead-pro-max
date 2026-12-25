# Builds a self-contained Gearhead Mech Pro release and zips it (BUILD_AND_PUBLISH.md, section 6).
#
# Usage, from any folder:
#   .\build-release.ps1
#   .\build-release.ps1 -MSBuild "C:\path\to\MSBuild.exe"
#
# Result:
#   GearheadMechPro\bin\x64\Release\publish\win-x64\                    the release folder
#   GearheadMechPro\bin\x64\Release\publish\GearheadMechPro-win-x64.zip  the same folder as a zip

param(
    [string]$MSBuild
)

$ErrorActionPreference = "Stop"
$started = Get-Date

# Run from the repository root, where this script is
Set-Location -Path $PSScriptRoot

function Write-Step([string]$text) {
    Write-Host ""
    Write-Host "==> $text" -ForegroundColor Cyan
}

# Find MSBuild: the -MSBuild argument, else any installed Visual Studio, else the default path of VS 18 Community
if (-not $MSBuild) {
    $vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
    if (Test-Path $vswhere) {
        $MSBuild = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild `
            -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
    }
}
if (-not $MSBuild) {
    $MSBuild = "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe"
}
if (-not (Test-Path $MSBuild)) {
    throw "MSBuild was not found. Pass its path with -MSBuild."
}
Write-Host "MSBuild: $MSBuild"

$release = "GearheadMechPro\bin\x64\Release"
$publish = "$release\publish"
$folder  = "$publish\win-x64"
$zip     = "$publish\GearheadMechPro-win-x64.zip"

# 1. Empty the Release folder: files left by a framework-dependent build break a self-contained one
Write-Step "1/3 Cleaning $release"
# A program started from the folder keeps its files open, so the folder cannot be emptied
if (Test-Path $release) {
    $releaseFull = (Resolve-Path $release).Path
    $running = Get-Process | Where-Object { $_.Path -and $_.Path.StartsWith($releaseFull, [StringComparison]::OrdinalIgnoreCase) }
    if ($running) {
        $running | ForEach-Object { Write-Host "  Running: $($_.ProcessName) (PID $($_.Id)) $($_.Path)" -ForegroundColor Yellow }
        throw "Close the programs started from $release, then run the script again."
    }
}
if (Test-Path $release) { Get-ChildItem $release -Force | Remove-Item -Recurse -Force }

# 2. Build self-contained (6 to 10 minutes). No -m: with these properties the libraries are built twice, and two parallel
#    builds write the same .deps.json at once
Write-Step "2/3 Building self-contained Release (6 to 10 minutes)"
& $MSBuild GearheadMechPro.sln -restore -p:Configuration=Release -p:Platform=x64 `
    -p:RuntimeIdentifier=win-x64 -p:SelfContained=true -v:minimal -nologo
if ($LASTEXITCODE -ne 0) {
    throw "The build failed with exit code $LASTEXITCODE."
}

# 3. Copy to a publish folder and zip it
Write-Step "3/3 Packaging $folder"
if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }

# robocopy: exit codes below 8 are success (1 = files copied)
function Invoke-Robocopy([string[]]$arguments) {
    robocopy @arguments /NJH /NJS /NDL /NFL /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "robocopy failed with exit code $LASTEXITCODE." }
    $global:LASTEXITCODE = 0
}

$exclude = Join-Path (Resolve-Path $release).Path "publish"
Invoke-Robocopy @($release, $folder, "/E", "/XD", $exclude)

# The runtime's WinForms translations and createdump.exe belong beside the runtime, in lib
foreach ($culture in "cs", "ko", "pl", "pt-BR", "zh-Hans", "zh-Hant") {
    if (Test-Path "$folder\$culture") {
        Invoke-Robocopy @("$folder\$culture", "$folder\lib\$culture", "/E", "/MOVE")
    }
}
if (Test-Path "$folder\createdump.exe") { Move-Item "$folder\createdump.exe" "$folder\lib\createdump.exe" -Force }

Write-Host "Zipping..."
Compress-Archive -Path "$folder\*" -DestinationPath $zip -Force

# Done
$zipItem = Get-Item $zip
$elapsed = (Get-Date) - $started
Write-Host ""
Write-Host "Release ready in $([int]$elapsed.TotalMinutes) min $($elapsed.Seconds) s" -ForegroundColor Green
Write-Host "  Folder: $((Resolve-Path $folder).Path)"
Write-Host "  Zip:    $($zipItem.FullName) ($([math]::Round($zipItem.Length / 1MB, 1)) MB)"
