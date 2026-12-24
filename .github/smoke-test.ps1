# Starts the built Glint.exe, presses Shift+PrtSc like a person would, and expects a picture in the history folder.
param([Parameter(Mandatory)][string]$Exe)

$ErrorActionPreference = 'Stop'
$folder   = Join-Path ([Environment]::GetFolderPath('MyPictures')) 'Glint'
$log      = Join-Path $env:LOCALAPPDATA 'Glint\glint.log'
$settings = Join-Path $env:LOCALAPPDATA 'Glint\settings.json'

if (Get-Process Glint -ErrorAction SilentlyContinue) { throw 'Glint is already running; exit it first.' }

Add-Type -Namespace Smoke -Name Keys -MemberDefinition '[DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, System.UIntPtr extra);'
function Send-Key([byte]$Vk, [uint32]$Flags) { [Smoke.Keys]::keybd_event($Vk, 0, $Flags, [UIntPtr]::Zero) }
function Wait-Until([scriptblock]$Condition, [int]$Seconds) {
    $end = (Get-Date).AddSeconds($Seconds)
    while (-not (& $Condition)) {
        if ((Get-Date) -gt $end) { return $false }
        Start-Sleep -Milliseconds 200
    }
    return $true
}

$started = Get-Date
$app = Start-Process $Exe -PassThru
try {
    if (-not (Wait-Until { Test-Path $settings } 30)) { throw 'Glint did not finish starting.' }
    Start-Sleep -Seconds 1
    Send-Key 0x10 0; Send-Key 0x2C 0; Send-Key 0x2C 2; Send-Key 0x10 2   # Shift down, PrtSc down, PrtSc up, Shift up

    $saved = Wait-Until { Get-ChildItem $folder -Filter *.png -ErrorAction SilentlyContinue | Where-Object { $_.LastWriteTime -ge $started -and $_.Length -gt 0 } } 15
    if (Test-Path $log) { Get-Content $log; throw 'Glint logged an error.' }
    if (-not $saved) { throw 'No capture was saved.' }
    if ($app.HasExited) { throw "Glint exited with code $($app.ExitCode)." }
    Get-ChildItem $folder | Select-Object Name, Length
}
finally {
    if (-not $app.HasExited) { Stop-Process $app -Force }
}
