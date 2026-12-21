<#
.SYNOPSIS
    Puts a software OpenGL (Mesa3D llvmpipe) beside the Gearhead Mech Pro worker, so it renders on a machine without
    a GPU driver: a VM, a Windows service in session 0, a Windows container.

.DESCRIPTION
    The 3D view (VTK 9.7) needs OpenGL 3.2. The OpenGL of Windows without a vendor driver is 1.1, so on such a
    machine the workers cannot draw. Mesa3D's llvmpipe is a complete software OpenGL; its opengl32.dll placed in the
    folder of GearheadMechPro.exe is loaded instead of the system one, for this program only.

    Give the folder of an unpacked x64 Mesa build with -MesaDirectory, or let the script download the latest
    "release-msvc" build of https://github.com/pal1000/mesa-dist-win with -Download (needs internet access; the 7z
    archive is unpacked with the tar.exe of Windows). Mesa3D is under the MIT license.

.EXAMPLE
    .\Install-SoftwareOpenGL.ps1 -WorkerDirectory C:\GearheadWeb\app -Download
.EXAMPLE
    .\Install-SoftwareOpenGL.ps1 -WorkerDirectory C:\GearheadWeb\app -MesaDirectory C:\Downloads\mesa\x64
#>
[CmdletBinding(DefaultParameterSetName = 'Folder')]
param(
    [Parameter(Mandatory)] [string] $WorkerDirectory,
    [Parameter(ParameterSetName = 'Folder', Mandatory)] [string] $MesaDirectory,
    [Parameter(ParameterSetName = 'Download', Mandatory)] [switch] $Download
)

$ErrorActionPreference = 'Stop'
if (-not (Test-Path (Join-Path $WorkerDirectory 'GearheadMechPro.exe'))) {
    throw "$WorkerDirectory does not hold GearheadMechPro.exe."
}

if ($Download) {
    $release = Invoke-RestMethod 'https://api.github.com/repos/pal1000/mesa-dist-win/releases/latest' -Headers @{ 'User-Agent' = 'gearhead-web-setup' }
    $asset = $release.assets | Where-Object { $_.name -match 'release-msvc\.7z$' } | Select-Object -First 1
    if (-not $asset) { throw 'The latest mesa-dist-win release has no release-msvc.7z asset; download one and use -MesaDirectory.' }
    $work = Join-Path ([IO.Path]::GetTempPath()) ('mesa-' + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory $work | Out-Null
    $archive = Join-Path $work $asset.name
    Write-Host "Downloading $($asset.name) ($([math]::Round($asset.size / 1MB)) MB)..."
    Invoke-WebRequest $asset.browser_download_url -OutFile $archive -Headers @{ 'User-Agent' = 'gearhead-web-setup' }
    tar.exe -xf $archive -C $work
    if ($LASTEXITCODE -ne 0) { throw 'The Mesa archive could not be unpacked; unpack it with 7-Zip and use -MesaDirectory.' }
    $MesaDirectory = Join-Path $work 'x64'
}

$copied = @()
foreach ($name in 'opengl32.dll', 'libgallium_wgl.dll', 'libglapi.dll', 'dxil.dll') {
    $source = Join-Path $MesaDirectory $name
    if (Test-Path $source) {
        Copy-Item $source $WorkerDirectory -Force
        $copied += $name
    }
}
if ($copied -notcontains 'opengl32.dll') { throw "$MesaDirectory has no opengl32.dll; give the x64 folder of a Mesa build." }
Write-Host "Copied $($copied -join ', ') to $WorkerDirectory. The workers now render with Mesa llvmpipe." -ForegroundColor Green
Write-Host 'To go back to the system OpenGL (a GPU driver), delete these files again.'
