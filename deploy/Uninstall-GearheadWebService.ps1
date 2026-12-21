<#
.SYNOPSIS
    Removes the Gearhead Mech Pro Web service, its URL reservations and its firewall rules. The files and the
    workspaces (App_Data) are kept.
#>
#Requires -RunAsAdministrator
[CmdletBinding()]
param(
    [string] $ServiceName = 'GearheadMechProWeb',
    [int] $WorkerPortStart = 18700,
    [int] $WorkerPortEnd = 18999
)

$ErrorActionPreference = 'Stop'
if (Get-Service $ServiceName -ErrorAction SilentlyContinue) {
    Stop-Service $ServiceName -Force -ErrorAction SilentlyContinue
    sc.exe delete $ServiceName | Out-Null
    Write-Host "Removed the service $ServiceName."
}
for ($port = $WorkerPortStart; $port -le $WorkerPortEnd; $port++) {
    foreach ($hostName in '127.0.0.1', 'localhost') { netsh http delete urlacl url="http://${hostName}:$port/" 2>$null | Out-Null }
}
Get-NetFirewallRule -DisplayName 'Gearhead Mech Pro Web (*' -ErrorAction SilentlyContinue | Remove-NetFirewallRule
Write-Host 'Done. App_Data (the workspaces) was not touched.'
