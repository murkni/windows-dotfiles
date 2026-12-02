#!/usr/bin/env pwsh
# @vicinae.schemaVersion 1
# @vicinae.title YASB: Restart
# @vicinae.description Restart the YASB status bar
# @vicinae.keywords ["yasb"]
# @vicinae.mode silent
$yasbc = 'C:\Program Files\YASB\yasbc.exe'
& $yasbc stop 2>$null | Out-Null
Start-Sleep -Milliseconds 800
& $yasbc start 2>$null | Out-Null
Start-Sleep -Milliseconds 1500
& $yasbc show-bar 2>$null | Out-Null
