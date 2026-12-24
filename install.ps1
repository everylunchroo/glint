#requires -Version 5.1
# Builds Glint from source, installs it to ~\.glint\app and starts it with Windows.
#   -Uninstall       stop Glint and remove its startup entry
param([switch]$Uninstall)

$ErrorActionPreference = 'Stop'
$Dest   = Join-Path $env:USERPROFILE '.glint\app'
$RunKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'  # same entry as the tray menu's "Start with Windows"

function Remove-OldTask {
    # Earlier versions of this script used a logon task instead of the Run key.
    Unregister-ScheduledTask -TaskName 'Glint' -Confirm:$false -ErrorAction SilentlyContinue
}

Get-Process Glint -ErrorAction SilentlyContinue | Stop-Process -Force
if ($Uninstall) {
    Remove-OldTask
    Remove-ItemProperty -Path $RunKey -Name 'Glint' -ErrorAction SilentlyContinue
    Write-Host "Glint removed from startup. Files left in $Dest."
    return
}

dotnet publish (Join-Path $PSScriptRoot 'Glint\Glint.csproj') -c Release -r win-x64 --self-contained false -o $Dest -nologo -v q
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed ($LASTEXITCODE)" }

$Exe = Join-Path $Dest 'Glint.exe'
Remove-OldTask
Set-ItemProperty -Path $RunKey -Name 'Glint' -Value "`"$Exe`""

Start-Process $Exe -WorkingDirectory $Dest
Start-Sleep -Seconds 2
if (-not (Get-Process Glint -ErrorAction SilentlyContinue)) { throw 'Glint did not start; see %LOCALAPPDATA%\Glint\glint.log' }
Write-Host "Glint installed to $Dest and running. PrtSc = region, Ctrl+PrtSc = 3s delay, Shift+PrtSc = screen."
