@echo off
set "KOMOREBI_CONFIG_HOME=%USERPROFILE%\.config\komorebi"
set KM=C:\Program Files\komorebi\bin\komorebic.exe
"%KM%" start --whkd --masir >nul 2>&1
:wait
"%KM%" query version >nul 2>&1 || (timeout /t 2 /nobreak >nul & goto wait)
copy "%APPDATA%\Microsoft\Windows\Themes\TranscodedWallpaper" "%TEMP%\komorebi-wall.jpg" >nul 2>&1
"C:\Users\Asus\.config\komorebi\matugen.exe" image "%TEMP%\komorebi-wall.jpg" -c "C:\Users\Asus\.config\matugen\config.toml" -m dark
start "" /b powershell.exe -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "C:\Users\Asus\.config\scripts\gestures.ps1" -Watch
start "" "C:\Users\Asus\AppData\Local\Programs\PowerShell\7\pwsh.exe" -NoProfile -WindowStyle Hidden -File "%USERPROFILE%\.config\scripts\ws-indicator.ps1"
start "" "C:\Users\Asus\AppData\Local\Programs\PowerShell\7\pwsh.exe" -NoProfile -WindowStyle Hidden -File "%USERPROFILE%\.config\scripts\ghost-tiles.ps1"
start "" /b powershell.exe -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "C:\Users\Asus\.config\scripts\autostart.ps1"
exit
