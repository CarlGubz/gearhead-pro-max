<#
.SYNOPSIS
    Builds Gearhead Mech Pro Web into one folder (and a zip) that runs on a Windows server without .NET installed.

.DESCRIPTION
    The folder holds:
        GearheadMechPro.Web.exe, wwwroot\, appsettings.json, web.config   the web host (self-contained, win-x64)
        app\                                                                the Gearhead Mech Pro worker (self-contained
                                                                            desktop release: lib\, Meshers\, Solver\,
                                                                            Python\, Models\, Tools\)
    The web host finds the worker in app\ by itself. Copy the folder to the server, then run
    Install-GearheadWebService.ps1, or point an IIS site at it, or build the container image (Dockerfile).

    The desktop release is built exactly as BUILD_AND_PUBLISH.md section 6 describes (self-contained, no -m).

.PARAMETER OutputDirectory
    Where the folder is made. Default: publish\GearheadMechProWeb under the repository root.

.PARAMETER MesaDirectory
    A folder with the x64 DLLs of a Mesa3D (llvmpipe) build - opengl32.dll, libgallium_wgl.dll and, for older
    builds, libglapi.dll. They are copied beside the worker so it renders without a GPU driver (servers, services,
    containers). See Install-SoftwareOpenGL.ps1.

.PARAMETER SkipDesktopBuild
    Reuses GearheadMechPro\bin\x64\Release as it is (it must already be a self-contained build).

.PARAMETER Zip
    Also writes <OutputDirectory>.zip.

.EXAMPLE
    .\deploy\Publish-GearheadWeb.ps1 -Zip
#>
[CmdletBinding()]
param(
    [string] $OutputDirectory,
    [string] $MesaDirectory,
    [switch] $SkipDesktopBuild,
    [switch] $Zip
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $root 'publish\GearheadMechProWeb' }
$release = Join-Path $root 'GearheadMechPro\bin\x64\Release'

function Find-MSBuild {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (Test-Path $vswhere) {
        $found = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' |
                 Select-Object -First 1
        if ($found) { return $found }
    }
    throw 'MSBuild of Visual Studio 2026 (or its Build Tools) was not found. See BUILD_AND_PUBLISH.md section 2.'
}

Push-Location $root
try {
    if (-not $SkipDesktopBuild) {
        $msbuild = Find-MSBuild
        Write-Host "1/3 Building the self-contained desktop release (6 to 10 minutes)..." -ForegroundColor Cyan
        if (Test-Path $release) { Get-ChildItem $release -Force | Remove-Item -Recurse -Force }
        # No -m: with these properties the libraries are built twice, and parallel builds collide (BUILD_AND_PUBLISH.md 6.2)
        & $msbuild GearheadMechPro.sln -restore -nologo -v:m -p:Configuration=Release -p:Platform=x64 `
            -p:RuntimeIdentifier=win-x64 -p:SelfContained=true
        if ($LASTEXITCODE -ne 0) { throw "The desktop build failed (exit code $LASTEXITCODE)." }
    }
    if (-not (Test-Path (Join-Path $release 'GearheadMechPro.com'))) {
        throw "There is no desktop release in $release. Run without -SkipDesktopBuild."
    }

    Write-Host "2/3 Publishing the web host..." -ForegroundColor Cyan
    if (Test-Path $OutputDirectory) { Remove-Item $OutputDirectory -Recurse -Force }
    dotnet publish GearheadMechPro.Web\GearheadMechPro.Web.csproj -c Release -r win-x64 --self-contained true `
        -p:Platform=x64 -o $OutputDirectory -nologo
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed (exit code $LASTEXITCODE)." }

    Write-Host "3/3 Copying the worker into app\..." -ForegroundColor Cyan
    $app = Join-Path $OutputDirectory 'app'
    # Files a desktop run leaves behind (settings with an access token, history, traces) are not part of a release
    robocopy $release $app /E /XD (Join-Path $release 'publish') /XF settings.json history.pmh trace.info `
        startup.jitprofile *.runtimeconfig.dev.json /NJH /NJS /NDL /NFL /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Copying the worker failed (robocopy exit code $LASTEXITCODE)." }
    # The runtime's WinForms translations and createdump.exe belong beside the runtime, in lib (BUILD_AND_PUBLISH.md 6.3)
    foreach ($culture in 'cs', 'ko', 'pl', 'pt-BR', 'zh-Hans', 'zh-Hant') {
        if (Test-Path "$app\$culture") { robocopy "$app\$culture" "$app\lib\$culture" /E /MOVE /NJH /NJS /NDL /NFL /NP | Out-Null }
    }
    if (Test-Path "$app\createdump.exe") { Move-Item "$app\createdump.exe" "$app\lib\createdump.exe" -Force }

    if ($MesaDirectory) {
        & (Join-Path $PSScriptRoot 'Install-SoftwareOpenGL.ps1') -WorkerDirectory $app -MesaDirectory $MesaDirectory
    }

    # Data of local runs never goes into a release (workspaces, session settings with tokens)
    Get-ChildItem $OutputDirectory -Directory -Filter 'App_Data*' | Remove-Item -Recurse -Force
    Copy-Item (Join-Path $PSScriptRoot 'appsettings.Production.example.json') $OutputDirectory
    Copy-Item (Join-Path $PSScriptRoot 'Install-GearheadWebService.ps1') $OutputDirectory
    Copy-Item (Join-Path $PSScriptRoot 'Uninstall-GearheadWebService.ps1') $OutputDirectory
    Copy-Item (Join-Path $PSScriptRoot 'Install-SoftwareOpenGL.ps1') $OutputDirectory
    Copy-Item (Join-Path $root 'LICENSE') $OutputDirectory
    New-Item -ItemType Directory -Force (Join-Path $OutputDirectory 'App_Data') | Out-Null

    if ($Zip) {
        $zipFile = "$OutputDirectory.zip"
        if (Test-Path $zipFile) { Remove-Item $zipFile -Force }
        Compress-Archive -Path "$OutputDirectory\*" -DestinationPath $zipFile
        Write-Host "Zip: $zipFile" -ForegroundColor Green
    }
    $size = (Get-ChildItem $OutputDirectory -Recurse -File | Measure-Object Length -Sum).Sum / 1MB
    Write-Host ("Done: {0} ({1:N0} MB)" -f $OutputDirectory, $size) -ForegroundColor Green
}
finally {
    Pop-Location
}
# robocopy answers 1 for "files copied"; the script itself succeeded
exit 0
