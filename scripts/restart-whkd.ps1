#!/usr/bin/env pwsh
# @vicinae.schemaVersion 1
# @vicinae.title whkd: Restart
# @vicinae.description Restart whkd and reload its configuration
# @vicinae.keywords ["whkd"]
# @vicinae.mode silent
$whkd = 'C:\Program Files\whkd\bin\whkd.exe'
Get-Process whkd -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 800
Start-Process $whkd -WindowStyle Hidden
