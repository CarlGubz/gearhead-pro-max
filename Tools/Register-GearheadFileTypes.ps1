<#
.SYNOPSIS
    Registers (or unregisters) the Gearhead Mech Pro model file types for the current Windows user.

.DESCRIPTION
    .ghp   Gearhead Mech Pro model - the native model file; opened by GearheadMechPro.exe on a double click, shown
                                     with the Gearhead icon.
    .ghpm  Gearhead Pro Max model  - the model file of the application under its former name; also opened by
                                     GearheadMechPro.exe on a double click.
    .pmx   PrePoMax model          - by default only added to "Open with"; use -IncludePmx to make Gearhead Mech Pro
                                     the default program for .pmx files as well.
    .pmh   history (journal)       - added to "Open with".

    Registering also removes what the script of the former Gearhead Pro Max registered (the GearheadProMax.* ProgIDs
    and the GearheadProMax.exe application entry), because those point at an executable that no longer exists.

    Everything is written under HKEY_CURRENT_USER\Software\Classes, so no administrator rights are needed and nothing
    outside the current user changes.

.PARAMETER InstallFolder
    The folder that holds GearheadMechPro.exe. Defaults to the folder of this script.

.PARAMETER IncludePmx
    Also make Gearhead Mech Pro the default program for .pmx files.

.PARAMETER Unregister
    Removes everything this script registered, and what the former Gearhead Pro Max script registered.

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

$classes          = 'HKCU:\Software\Classes'
$nativeExt        = '.ghp'
$formerNativeExt  = '.ghpm'
$legacyExt        = '.pmx'
$historyExt       = '.pmh'
$nativeProgId       = 'GearheadMechPro.Model'
$formerNativeProgId = 'GearheadMechPro.GhpmModel'
$legacyProgId       = 'GearheadMechPro.PmxModel'
$historyProgId      = 'GearheadMechPro.History'
$appKeyName         = 'GearheadMechPro.exe'
# What the script of the former Gearhead Pro Max registered
$oldProgIds     = @('GearheadProMax.Model', 'GearheadProMax.PmxModel', 'GearheadProMax.History')
$oldAppKeyName  = 'GearheadProMax.exe'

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

# An extension this script owns: its default program is the ProgID, and it is listed in "Open with"
function Register-OwnedExtension([string] $ext, [string] $progId, [string] $contentType) {
    $key = Join-Path $classes $ext
    Set-Default $key $progId
    Set-ItemProperty -Path $key -Name 'Content Type' -Value $contentType
    Set-ItemProperty -Path $key -Name 'PerceivedType' -Value 'document'
    Add-OpenWith $ext $progId
}

function Remove-Key([string] $path) {
    if (Test-Path $path) { Remove-Item -Path $path -Recurse -Force }
}

# Removes the ProgIDs from the "Open with" list of the extension, and the extension's default program if it is one of
# them; the extension key itself is removed when nothing is left in it
function Remove-ExtensionProgIds([string] $ext, [string[]] $progIds) {
    $key = Join-Path $classes $ext
    if (-not (Test-Path $key)) { return }
    $openWith = Join-Path $key 'OpenWithProgids'
    if (Test-Path $openWith) {
        foreach ($progId in $progIds) { Remove-ItemProperty -Path $openWith -Name $progId -ErrorAction SilentlyContinue }
        if (-not (Get-Item $openWith).Property) { Remove-Key $openWith }
    }
    if ($progIds -contains (Get-ItemProperty $key).'(default)') {
        Remove-ItemProperty -Path $key -Name '(default)' -ErrorAction SilentlyContinue
        Remove-ItemProperty -Path $key -Name 'Content Type', 'PerceivedType' -ErrorAction SilentlyContinue
    }
    if (-not (Get-ChildItem $key) -and -not (Get-Item $key).Property) { Remove-Key $key }
}

function Remove-FormerRegistration {
    foreach ($progId in $oldProgIds) { Remove-Key (Join-Path $classes $progId) }
    foreach ($ext in @($formerNativeExt, $legacyExt, $historyExt)) { Remove-ExtensionProgIds $ext $oldProgIds }
    Remove-Key (Join-Path $classes "Applications\$oldAppKeyName")
}

function Send-AssociationChanged {
    $signature = '[DllImport("shell32.dll")] public static extern void SHChangeNotify(int eventId, int flags, System.IntPtr item1, System.IntPtr item2);'
    $shell = Add-Type -MemberDefinition $signature -Name 'GearheadShell' -Namespace 'Gearhead' -PassThru
    $shell::SHChangeNotify(0x08000000, 0, [System.IntPtr]::Zero, [System.IntPtr]::Zero)   # SHCNE_ASSOCCHANGED
}

$allProgIds = @($nativeProgId, $formerNativeProgId, $legacyProgId, $historyProgId)

if ($Unregister) {
    foreach ($ext in @($nativeExt, $formerNativeExt, $legacyExt, $historyExt)) { Remove-ExtensionProgIds $ext $allProgIds }
    foreach ($progId in $allProgIds) { Remove-Key (Join-Path $classes $progId) }
    Remove-Key (Join-Path $classes "Applications\$appKeyName")
    Remove-FormerRegistration
    Send-AssociationChanged
    Write-Host 'Gearhead Mech Pro file types were unregistered.'
    return
}

$exe = Join-Path (Resolve-Path $InstallFolder) $appKeyName
if (-not (Test-Path $exe)) { throw "$appKeyName was not found in '$InstallFolder'. Build the solution first or pass -InstallFolder." }

# The registration of the former Gearhead Pro Max points at GearheadProMax.exe, which no longer exists
Remove-FormerRegistration

# The ProgIDs
Register-ProgId $nativeProgId       'Gearhead Mech Pro model'   $exe
Register-ProgId $formerNativeProgId 'Gearhead Pro Max model'    $exe
Register-ProgId $legacyProgId       'PrePoMax model'            $exe
Register-ProgId $historyProgId      'Gearhead Mech Pro history' $exe

# .ghp and .ghpm belong to Gearhead Mech Pro
Register-OwnedExtension $nativeExt       $nativeProgId       'application/x-gearhead-mech-pro-model'
Register-OwnedExtension $formerNativeExt $formerNativeProgId 'application/x-gearhead-pro-max-model'

# .pmx and .pmh are shared with other programs of the format: offered in "Open with", the default only on request
Add-OpenWith $legacyExt  $legacyProgId
Add-OpenWith $historyExt $historyProgId
if ($IncludePmx) { Set-Default (Join-Path $classes $legacyExt) $legacyProgId }

# The application entry, so that "Open with" shows the product name
$appKey = Join-Path $classes "Applications\$appKeyName"
Set-ItemProperty -Path (New-Item -Path $appKey -Force).PSPath -Name 'FriendlyAppName' -Value 'Gearhead Mech Pro'
Set-Default (Join-Path $appKey 'shell\open\command') ('"{0}" "%1"' -f $exe)
$supported = Join-Path $appKey 'SupportedTypes'
New-Item -Path $supported -Force | Out-Null
foreach ($ext in @($nativeExt, $formerNativeExt, $legacyExt, $historyExt)) {
    New-ItemProperty -Path $supported -Name $ext -PropertyType String -Value '' -Force | Out-Null
}

Send-AssociationChanged
Write-Host "Registered $nativeExt and $formerNativeExt (default), $legacyExt and $historyExt (Open with) for $exe"
if ($IncludePmx) { Write-Host "Gearhead Mech Pro is now also the default program for $legacyExt files." }
