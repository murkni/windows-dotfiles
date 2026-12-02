@echo off
set "KOMOREBI_CONFIG_HOME=%USERPROFILE%\.config\komorebi"
set "PATH=%PATH%;C:\Program Files\komorebi\bin;C:\Program Files\whkd\bin;%USERPROFILE%\.config\komorebi"
"C:\Program Files\komorebi\bin\komorebic.exe" stop
timeout /t 3 /nobreak >nul
"C:\Program Files\komorebi\bin\komorebic.exe" start --whkd --masir
start "" "C:\Users\Asus\AppData\Local\Programs\PowerShell\7\pwsh.exe" -NoProfile -WindowStyle Hidden -File "%USERPROFILE%\.config\scripts\ws-indicator.ps1"
