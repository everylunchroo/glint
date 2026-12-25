$shortcut = Join-Path ([Environment]::GetFolderPath('CommonPrograms')) 'Glint.lnk'
if (Test-Path $shortcut) { Remove-Item $shortcut }
