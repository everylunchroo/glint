$ErrorActionPreference = 'Stop'
$tools = Split-Path -Parent $MyInvocation.MyCommand.Definition
$exe = Join-Path $tools 'Glint.exe'

Get-ChocolateyWebFile -PackageName $env:ChocolateyPackageName -FileFullPath $exe `
    -Url64bit 'https://github.com/everylunchroo/glint/releases/download/v1.0.1/Glint.exe' `
    -Checksum64 'e4aa4c29bed4b9d019fa28ecec974e80161305e7dc09f21deee8e042ff1cd3f6' -ChecksumType64 'sha256'

New-Item -ItemType File -Path "$exe.gui" -Force | Out-Null # the command returns at once instead of waiting for Glint to exit
Install-ChocolateyShortcut -ShortcutFilePath (Join-Path ([Environment]::GetFolderPath('CommonPrograms')) 'Glint.lnk') -TargetPath $exe
