<#
.SYNOPSIS
    Installs Gearhead Mech Pro Web as a Windows service on an on-premise server or a cloud VM.

.DESCRIPTION
    Run it as an administrator from the published folder (Publish-GearheadWeb.ps1), or name that folder with
    -InstallDirectory. It
      * creates the service GearheadMechProWeb, running as its own virtual account (NT SERVICE\GearheadMechProWeb),
        which has a user profile - the workers keep their session files in its %LOCALAPPDATA% - and no rights on the
        machine beyond what this script grants;
      * gives that account modify rights on App_Data (the workspaces) and read rights on the folder;
      * reserves the loopback URLs of the worker port range for it in http.sys, so a worker's automation endpoint
        may listen without administrator rights;
      * opens the port of the web host in Windows Firewall;
      * starts the service.

.EXAMPLE
    .\Install-GearheadWebService.ps1 -Url http://0.0.0.0:8080
.EXAMPLE
    .\Install-GearheadWebService.ps1 -Url https://0.0.0.0:443 -CertificatePath C:\certs\gearhead.pfx -CertificatePassword (Read-Host -AsSecureString)
#>
#Requires -RunAsAdministrator
[CmdletBinding()]
param(
    [string] $InstallDirectory = $PSScriptRoot,
    [string] $ServiceName = 'GearheadMechProWeb',
    [string] $Url = 'http://0.0.0.0:8080',
    [string] $CertificatePath,
    [SecureString] $CertificatePassword,
    [int] $WorkerPortStart = 18700,
    [int] $WorkerPortEnd = 18999,
    [switch] $NoFirewallRule,
    [switch] $NoUrlReservations
)

$ErrorActionPreference = 'Stop'
$InstallDirectory = (Resolve-Path $InstallDirectory).Path
$exe = Join-Path $InstallDirectory 'GearheadMechPro.Web.exe'
if (-not (Test-Path $exe)) { throw "GearheadMechPro.Web.exe is not in $InstallDirectory." }
if (-not (Test-Path (Join-Path $InstallDirectory 'app\GearheadMechPro.com'))) {
    Write-Warning "There is no worker in $InstallDirectory\app. Set Gearhead:Workers:ExecutablePath in appsettings.json."
}
$account = "NT SERVICE\$ServiceName"

if (Get-Service $ServiceName -ErrorAction SilentlyContinue) {
    throw "The service $ServiceName exists already. Run Uninstall-GearheadWebService.ps1 first."
}

Write-Host "Creating the service $ServiceName..."
# A service starts in System32, so the web host takes its own folder as the content root
$binPath = "`"$exe`" --urls $Url"
New-Service -Name $ServiceName -BinaryPathName $binPath -DisplayName 'Gearhead Mech Pro Web' `
    -Description 'Gearhead Mech Pro in the browser: FE pre- and post-processing for CalculiX.' -StartupType Automatic | Out-Null
sc.exe config $ServiceName obj= $account | Out-Null
sc.exe failure $ServiceName reset= 86400 actions= restart/5000/restart/30000/restart/60000 | Out-Null

# The environment of the service: production settings, and the certificate when the URL is https
$environment = @('ASPNETCORE_ENVIRONMENT=Production')
if ($CertificatePath) {
    $environment += "Kestrel__Certificates__Default__Path=$CertificatePath"
    if ($CertificatePassword) {
        $plain = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($CertificatePassword))
        $environment += "Kestrel__Certificates__Default__Password=$plain"
        Write-Warning 'The certificate password is kept in the service environment (registry, readable by administrators).'
    }
}
New-ItemProperty -Path "HKLM:\SYSTEM\CurrentControlSet\Services\$ServiceName" -Name Environment `
    -PropertyType MultiString -Value $environment -Force | Out-Null

Write-Host "Granting $account its folders..."
$data = Join-Path $InstallDirectory 'App_Data'
New-Item -ItemType Directory -Force $data | Out-Null
icacls $InstallDirectory /grant "${account}:(OI)(CI)RX" /T /Q | Out-Null
icacls $data /grant "${account}:(OI)(CI)M" /T /Q | Out-Null

if (-not $NoUrlReservations) {
    Write-Host "Reserving the worker endpoints 127.0.0.1:$WorkerPortStart-$WorkerPortEnd for $account..."
    for ($port = $WorkerPortStart; $port -le $WorkerPortEnd; $port++) {
        foreach ($hostName in '127.0.0.1', 'localhost') {
            netsh http delete urlacl url="http://${hostName}:$port/" 2>$null | Out-Null
            netsh http add urlacl url="http://${hostName}:$port/" user="$account" | Out-Null
        }
    }
}

if (-not $NoFirewallRule) {
    $port = ([Uri]($Url -replace '0\.0\.0\.0|\+|\*', 'localhost')).Port
    Write-Host "Opening TCP $port in Windows Firewall..."
    New-NetFirewallRule -DisplayName "Gearhead Mech Pro Web ($port)" -Direction Inbound -Protocol TCP -LocalPort $port `
        -Action Allow -Profile Domain, Private | Out-Null
}

Start-Service $ServiceName
Start-Sleep -Seconds 3
$health = ($Url -replace '0\.0\.0\.0|\+|\*', 'localhost').TrimEnd('/') + '/healthz'
try {
    $options = @{ TimeoutSec = 20 }
    if ($PSVersionTable.PSVersion.Major -ge 6) { $options.SkipCertificateCheck = $true }
    $answer = Invoke-RestMethod $health @options
    Write-Host "Health: $($answer.status) (worker found: $($answer.workerExecutable), data writable: $($answer.dataRootWritable))" -ForegroundColor Green
}
catch {
    Write-Warning "The service started but $health does not answer yet: $($_.Exception.Message). See the Application event log."
}
Write-Host "Installed. Configure sign-in in $InstallDirectory\appsettings.json (see appsettings.Production.example.json) and restart the service."
