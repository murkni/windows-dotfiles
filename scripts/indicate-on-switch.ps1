#!/usr/bin/env pwsh
# @vicinae.schemaVersion 1
# @vicinae.title YASB: Indicate on Switch
# @vicinae.description Show the YASB bar briefly whenever the focused komorebi workspace changes
# @vicinae.keywords ["yasb"]
# @vicinae.mode silent
$yasbc = "C:\Program Files\YASB\yasbc.exe"
$komorebic = "C:\Program Files\komorebi\bin\komorebic.exe"
& $yasbc show-bar 2>$null | Out-Null
$last = $null
while ($true) {
    try {
        $state = & $komorebic state 2>$null | ConvertFrom-Json
        $mon = $state.monitors.elements[0]
        $idx = $mon.workspaces.focused
        if ($last -ne $null -and $idx -ne $last) {
            & $yasbc show-bar 2>$null | Out-Null
        }
        $last = $idx
    } catch {}
    Start-Sleep -Milliseconds 400
}
