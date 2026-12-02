#!/usr/bin/env pwsh
# @vicinae.schemaVersion 1
# @vicinae.title YASB: Stop
# @vicinae.description Stop the YASB status bar
# @vicinae.keywords ["yasb"]
# @vicinae.mode silent
$yasbc = 'C:\Program Files\YASB\yasbc.exe'
& $yasbc stop 2>$null | Out-Null