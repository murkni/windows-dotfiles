#!/usr/bin/env pwsh
# @vicinae.schemaVersion 1
# @vicinae.title whkd: Start
# @vicinae.description Start whkd if it is not already running
# @vicinae.keywords ["whkd"]
# @vicinae.mode silent
$whkd = 'C:\Program Files\whkd\bin\whkd.exe'
if (-not (Get-Process whkd -ErrorAction SilentlyContinue)) {
    Start-Process $whkd -WindowStyle Hidden
}
