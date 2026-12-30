# Opt-in policy only; do not change RTC or force clock corrections.
#Requires -RunAsAdministrator
param([switch]$VerifyOnly, [switch]$ActivateRdp)
$ErrorActionPreference = 'Stop'
$terminal = 'HKLM:\SYSTEM\CurrentControlSet\Control\Terminal Server'
$rdp = Join-Path $terminal 'WinStations\RDP-Tcp'
$rdpPolicy = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows NT\Terminal Services'
$ruleName = 'Tiny11TemplateRdp'
if (-not $VerifyOnly) {
    & net.exe accounts /lockoutthreshold:0 | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Cannot turn off account lockout' }
}
if (-not $VerifyOnly -and $ActivateRdp) {
    Set-ItemProperty $terminal -Name fDenyTSConnections -Value 0
    Set-ItemProperty $rdp -Name UserAuthentication -Value 1
    if (-not (Test-Path $rdpPolicy)) { New-Item $rdpPolicy -Force | Out-Null }
    Set-ItemProperty $rdpPolicy -Name fDenyTSConnections -Value 0 -Type DWord
    # Allow all approved remote sources without disabling the firewall or embedding lab addresses.
    Set-NetFirewallProfile -Profile Domain,Private,Public -Enabled True
    $existing = Get-NetFirewallRule -Name $ruleName -ErrorAction SilentlyContinue
    if ($existing) { Remove-NetFirewallRule -Name $ruleName }
    New-NetFirewallRule -Name $ruleName -DisplayName 'Tiny11 Template RDP' -Direction Inbound -Action Allow -Enabled True -Profile Any -Protocol TCP -LocalPort 3389 -RemoteAddress Any | Out-Null
    # Settings > Remote Desktop shows Off unless the built-in Remote Desktop rules are enabled too.
    Get-NetFirewallRule -Name 'RemoteDesktop-*' | Enable-NetFirewallRule
    Set-Service TermService -StartupType Automatic
    Start-Service TermService
}
if (-not $VerifyOnly) {
    # Preserve the current NTP peer; enable only the Windows service, without resync.
    $parameters = Get-ItemProperty 'HKLM:\SYSTEM\CurrentControlSet\Services\W32Time\Parameters'
    if ([string]::IsNullOrWhiteSpace($parameters.NtpServer)) { throw 'Windows time peer policy missing' }
    Set-Service W32Time -StartupType Automatic
    Start-Service W32Time
}
if ($ActivateRdp) {
if ((Get-ItemProperty $terminal).fDenyTSConnections -ne 0 -or
    (Get-ItemProperty $rdpPolicy).fDenyTSConnections -ne 0 -or
    (Get-ItemProperty $rdp).UserAuthentication -ne 1) { throw 'RDP authentication policy mismatch' }
if (@(Get-NetFirewallProfile | Where-Object { -not $_.Enabled }).Count -gt 0) { throw 'Windows Firewall must remain enabled' }
$rule = Get-NetFirewallRule -Name $ruleName
$port = $rule | Get-NetFirewallPortFilter
$address = $rule | Get-NetFirewallAddressFilter
$builtin = @(Get-NetFirewallRule -Name 'RemoteDesktop-*')
if ($builtin.Count -eq 0 -or @($builtin | Where-Object { $_.Enabled -ne 'True' }).Count -gt 0) { throw 'Built-in Remote Desktop firewall rules must be enabled' }
if ($rule.Enabled -ne 'True' -or $rule.Direction -ne 'Inbound' -or $rule.Action -ne 'Allow' -or
    $port.Protocol -ne 'TCP' -or $port.LocalPort -ne '3389' -or $address.RemoteAddress -ne 'Any') { throw 'RDP firewall policy mismatch' }
}
$services = @('W32Time')
if ($ActivateRdp) { $services += 'TermService' }
foreach ($name in $services) {
    $service = Get-CimInstance Win32_Service -Filter "Name='$name'"
    if ($service.StartMode -ne 'Auto' -or $service.State -ne 'Running') { throw 'Guest policy service unhealthy' }
}
