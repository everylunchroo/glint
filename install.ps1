#requires -Version 5.1
# Builds Glint, installs it to ~\.glint\app and starts it at every logon.
#   -Uninstall       remove Glint's logon task
param([switch]$Uninstall)

$ErrorActionPreference = 'Stop'
$Dest     = Join-Path $env:USERPROFILE '.glint\app'
$TaskName = 'Glint'

if ($Uninstall) {
    Get-Process Glint -ErrorAction SilentlyContinue | Stop-Process -Force
    Unregister-ScheduledTask -TaskName $TaskName -Confirm:$false -ErrorAction SilentlyContinue
    Write-Host "Glint removed from logon. Files left in $Dest."
    return
}

Get-Process Glint -ErrorAction SilentlyContinue | Stop-Process -Force
dotnet publish (Join-Path $PSScriptRoot 'Glint\Glint.csproj') -c Release -r win-x64 --self-contained false -o $Dest -nologo -v q
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed ($LASTEXITCODE)" }

$action   = New-ScheduledTaskAction -Execute (Join-Path $Dest 'Glint.exe') -WorkingDirectory $Dest
$me       = [Security.Principal.WindowsIdentity]::GetCurrent().Name  # DOMAIN\user; a bare name is rejected
$trigger  = New-ScheduledTaskTrigger -AtLogOn -User $me
# No 72h time limit (the default would kill a tray app), normal priority (tasks default to below-normal), run on battery.
$settings = New-ScheduledTaskSettingsSet -ExecutionTimeLimit ([TimeSpan]::Zero) -Priority 4 -MultipleInstances IgnoreNew `
    -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries
Register-ScheduledTask -TaskName $TaskName -Action $action -Trigger $trigger -Settings $settings `
    -Description 'Glint screenshot tool: PrtSc to capture' -Force -ErrorAction Stop | Out-Null

Start-ScheduledTask -TaskName $TaskName
Start-Sleep -Seconds 2
if (-not (Get-Process Glint -ErrorAction SilentlyContinue)) { throw 'Glint did not start; see %LOCALAPPDATA%\Glint\glint.log' }
Write-Host "Glint installed to $Dest and running. Delete or PrtSc = region, Ctrl+PrtSc = 3s delay, Shift+PrtSc = screen."
