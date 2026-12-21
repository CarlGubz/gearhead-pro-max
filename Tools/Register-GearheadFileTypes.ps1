<#
.SYNOPSIS
    Registers (or unregisters) the Gearhead Pro Max model file types for the current Windows user.

.DESCRIPTION
    .ghpm  Gearhead Pro Max model  - opened by GearheadProMax.exe on a double click, shown with the Gearhead icon.
    .pmx   PrePoMax model          - by default only added to "Open with"; use -IncludePmx to make Gearhead Pro Max the
                                     default program for .pmx files as well.
    .pmh   history (journal)       - added to "Open with".

    Everything is written under HKEY_CURRENT_USER\Software\Classes, so no administrator rights are needed and nothing
    outside the current user changes.

.PARAMETER InstallFolder
    The folder that holds GearheadProMax.exe. Defaults to the folder of this script.

.PARAMETER IncludePmx
    Also make Gearhead Pro Max the default program for .pmx files.

.PARAMETER Unregister
    Removes everything this script registered.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\Register-GearheadFileTypes.ps1
.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\Register-GearheadFileTypes.ps1 -IncludePmx
.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\Register-GearheadFileTypes.ps1 -Unregister
#>
[CmdletBinding()]
param(
    [string] $InstallFolder = $PSScriptRoot,
    [switch] $IncludePmx,
    [switch] $Unregister
)

$ErrorActionPreference = 'Stop'

$classes        = 'HKCU:\Software\Classes'
$nativeExt      = '.ghpm'
$legacyExt      = '.pmx'
$historyExt     = '.pmh'
$nativeProgId   = 'GearheadProMax.Model'
$legacyProgId   = 'GearheadProMax.PmxModel'
$historyProgId  = 'GearheadProMax.History'
$appKeyName     = 'GearheadProMax.exe'

function Set-Default([string] $path, [string] $value) {
    if (-not (Test-Path $path)) { New-Item -Path $path -Force | Out-Null }
    Set-ItemProperty -Path $path -Name '(default)' -Value $value
}

function Register-ProgId([string] $progId, [string] $description, [string] $exe) {
    $key = Join-Path $classes $progId
    Set-Default $key $description
    Set-Default (Join-Path $key 'DefaultIcon') ('"{0}",0' -f $exe)
    Set-Default (Join-Path $key 'shell\open\command') ('"{0}" "%1"' -f $exe)
}

function Add-OpenWith([string] $ext, [string] $progId) {
    $key = Join-Path $classes "$ext\OpenWithProgids"
    if (-not (Test-Path $key)) { New-Item -Path $key -Force | Out-Null }
    New-ItemProperty -Path $key -Name $progId -PropertyType String -Value '' -Force | Out-Null
}

function Remove-Key([string] $path) {
    if (Test-Path $path) { Remove-Item -Path $path -Recurse -Force }
}

function Send-AssociationChanged {
    $signature = '[DllImport("shell32.dll")] public static extern void SHChangeNotify(int eventId, int flags, System.IntPtr item1, System.IntPtr item2);'
    $shell = Add-Type -MemberDefinition $signature -Name 'GearheadShell' -Namespace 'Gearhead' -PassThru
    $shell::SHChangeNotify(0x08000000, 0, [System.IntPtr]::Zero, [System.IntPtr]::Zero)   # SHCNE_ASSOCCHANGED
}

if ($Unregister) {
    foreach ($progId in @($nativeProgId, $legacyProgId, $historyProgId)) { Remove-Key (Join-Path $classes $progId) }
    $nativeKey = Join-Path $classes $nativeExt
    if ((Test-Path $nativeKey) -and ((Get-ItemProperty $nativeKey).'(default)' -eq $nativeProgId)) { Remove-Key $nativeKey }
    $legacyKey = Join-Path $classes $legacyExt
    if ((Test-Path $legacyKey) -and ((Get-ItemProperty $legacyKey).'(default)' -eq $legacyProgId)) {
        Remove-ItemProperty -Path $legacyKey -Name '(default)' -ErrorAction SilentlyContinue
    }
    foreach ($ext in @($legacyExt, $historyExt)) {
        $openWith = Join-Path $classes "$ext\OpenWithProgids"
        if (Test-Path $openWith) {
            Remove-ItemProperty -Path $openWith -Name $legacyProgId, $historyProgId -ErrorAction SilentlyContinue
        }
    }
    Remove-Key (Join-Path $classes "Applications\$appKeyName")
    Send-AssociationChanged
    Write-Host 'Gearhead Pro Max file types were unregistered.'
    return
}

$exe = Join-Path (Resolve-Path $InstallFolder) 'GearheadProMax.exe'
if (-not (Test-Path $exe)) { throw "GearheadProMax.exe was not found in '$InstallFolder'. Build the solution first or pass -InstallFolder." }

# The ProgIDs
Register-ProgId $nativeProgId  'Gearhead Pro Max model'   $exe
Register-ProgId $legacyProgId  'PrePoMax model'           $exe
Register-ProgId $historyProgId 'Gearhead Pro Max history' $exe

# .ghpm belongs to Gearhead Pro Max
$nativeKey = Join-Path $classes $nativeExt
Set-Default $nativeKey $nativeProgId
Set-ItemProperty -Path $nativeKey -Name 'Content Type' -Value 'application/x-gearhead-pro-max-model'
Set-ItemProperty -Path $nativeKey -Name 'PerceivedType' -Value 'document'
Add-OpenWith $nativeExt $nativeProgId

# .pmx and .pmh are shared with other programs of the format: offered in "Open with", the default only on request
Add-OpenWith $legacyExt  $legacyProgId
Add-OpenWith $historyExt $historyProgId
if ($IncludePmx) { Set-Default (Join-Path $classes $legacyExt) $legacyProgId }

# The application entry, so that "Open with" shows the product name
$appKey = Join-Path $classes "Applications\$appKeyName"
Set-ItemProperty -Path (New-Item -Path $appKey -Force).PSPath -Name 'FriendlyAppName' -Value 'Gearhead Pro Max'
Set-Default (Join-Path $appKey 'shell\open\command') ('"{0}" "%1"' -f $exe)
$supported = Join-Path $appKey 'SupportedTypes'
New-Item -Path $supported -Force | Out-Null
foreach ($ext in @($nativeExt, $legacyExt, $historyExt)) {
    New-ItemProperty -Path $supported -Name $ext -PropertyType String -Value '' -Force | Out-Null
}

Send-AssociationChanged
Write-Host "Registered $nativeExt (default), $legacyExt and $historyExt (Open with) for $exe"
if ($IncludePmx) { Write-Host "Gearhead Pro Max is now also the default program for $legacyExt files." }
