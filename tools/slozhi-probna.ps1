# Puts the trial build on this computer: copies it, trial mode ON (nothing is turned off), Bulgarian, starts with Windows.
# Existing settings are kept. Run from a normal terminal, not from inside the Claude app (its AppData is a private copy).
$ErrorActionPreference = 'Stop'
$from = Get-ChildItem "$PSScriptRoot\..\dist" -Directory -Filter 'MaxaPC-Off-*' | Sort-Object LastWriteTime | Select-Object -Last 1
$to = "$env:LOCALAPPDATA\Programs\MaxaPC-Off"; $data = "$env:LOCALAPPDATA\MaxaPC-Off"
Get-Process 'MaxaPC-Off' -ErrorAction Ignore | Where-Object Path -eq "$to\MaxaPC-Off.exe" | Stop-Process
Start-Sleep 1
New-Item -ItemType Directory -Force $to, $data | Out-Null
Copy-Item "$($from.FullName)\*" $to -Force
if (-not (Test-Path "$data\settings.json")) { [IO.File]::WriteAllText("$data\settings.json", '{"Language":"bg","Trial":true}') }
Set-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' 'MaxaPC-Off' "`"$to\MaxaPC-Off.exe`" --tray"
Start-Process "$to\MaxaPC-Off.exe"
Start-Sleep 5
"RUNNING: " + (Get-Process 'MaxaPC-Off').Path
"AUTOSTART: " + (Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run').'MaxaPC-Off'
Get-Content "$data\settings.json" | Select-String 'Trial|Language|Enabled|MaxWait'
"ERRORS: " + (Test-Path "$data\errors.log")
"WISE: " + [bool](Get-Process WiseAutoShutdown -ErrorAction Ignore)
"DONE"
