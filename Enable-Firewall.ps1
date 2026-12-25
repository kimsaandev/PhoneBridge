#Requires -RunAsAdministrator
$ErrorActionPreference = 'Stop'
$bridgeExe = Join-Path $PSScriptRoot 'PhoneBridge.exe'
if (-not (Test-Path -LiteralPath $bridgeExe -PathType Leaf)) {
    $bridgeExe = Join-Path $PSScriptRoot 'dist\PhoneBridge.exe'
}
if (-not (Test-Path -LiteralPath $bridgeExe -PathType Leaf)) {
    throw 'Extract the Windows release and run this script next to PhoneBridge.exe.'
}
$existingRule = Get-NetFirewallRule -Name 'PhoneBridge-Local' -ErrorAction SilentlyContinue
if ($existingRule) { $existingRule | Remove-NetFirewallRule }
New-NetFirewallRule -Name 'PhoneBridge-Local' -DisplayName 'Phone Bridge (private local network)' -Direction Inbound -Action Allow -Protocol TCP -LocalPort 7684 -Profile Private -RemoteAddress LocalSubnet -Program $bridgeExe
