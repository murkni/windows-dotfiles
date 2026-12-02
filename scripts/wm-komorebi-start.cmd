@echo off
set "KOMOREBI_CONFIG_HOME=%USERPROFILE%\.config\komorebi"
set "PATH=%PATH%;C:\Program Files\komorebi\bin;C:\Program Files\whkd\bin;%USERPROFILE%\.config\komorebi"
tasklist /fi "imagename eq komorebi.exe" 2>nul | find /i "komorebi.exe" >nul && exit /b 0
start "" /b "C:\Program Files\komorebi\bin\komorebic.exe" start --whkd --masir
start "" "C:\Users\Asus\AppData\Local\Programs\PowerShell\7\pwsh.exe" -NoProfile -WindowStyle Hidden -File "%USERPROFILE%\.config\scripts\ws-indicator.ps1"
start "" "C:\Users\Asus\AppData\Local\Programs\PowerShell\7\pwsh.exe" -NoProfile -WindowStyle Hidden -File "%USERPROFILE%\.config\scripts\ghost-tiles.ps1"
