# @vicinae.schemaVersion 1
# @vicinae.title ws-indicator
# Shows the YASB bar whenever the focused workspace changes.
# komorebi pushes window manager events to a named pipe; we compare the
# focused workspace in each notification and reveal the bar when it differs.

$ErrorActionPreference = 'SilentlyContinue'
Add-Type -AssemblyName System.Windows.Forms
$yasbc = 'C:\Program Files\YASB\yasbc.exe'
$komorebic = 'C:\Program Files\komorebi\bin\komorebic.exe'
$pipeName = 'komorebi-workspace-indicator'

$mutex = New-Object System.Threading.Mutex($false, 'Global\komorebi_workspace_indicator')
if (-not $mutex.WaitOne(0)) { exit }

function Show-Bar {
    & $yasbc show-bar | Out-Null
    $hideTimer.Stop()
    $hideTimer.Start()
}

# YASB keeps an explicitly shown bar visible until the mouse leaves it, so the
# indicator hides the bar again on its own after a short delay unless the
# cursor is resting inside the bar band along the bottom screen edge, or
# auto_hide is turned off in config.
$hideTimer = New-Object System.Timers.Timer
$hideTimer.Interval = 1700
$hideTimer.AutoReset = $false
$null = Register-ObjectEvent -InputObject $hideTimer -EventName Elapsed -Action {
    $cfg = Get-Content "$env:USERPROFILE\.config\yasb\config.yaml" -Raw
    if ($cfg -match 'auto_hide:\s*false') { return }
    $screenHeight = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds.Height
    $cursor = [System.Windows.Forms.Cursor]::Position
    if ($cursor.Y -lt ($screenHeight - 60)) {
        & 'C:\Program Files\YASB\yasbc.exe' hide-bar | Out-Null
    }
}

$previousKey = $null
$lastShown = [DateTime]::MinValue

while ($true) {
    $pipe = New-Object System.IO.Pipes.NamedPipeServerStream(
        $pipeName,
        [System.IO.Pipes.PipeDirection]::In,
        1,
        [System.IO.Pipes.PipeTransmissionMode]::Byte,
        [System.IO.Pipes.PipeOptions]::Asynchronous
    )
    & $komorebic subscribe-pipe $pipeName | Out-Null
    $pipe.WaitForConnection()
    $reader = New-Object System.IO.StreamReader($pipe)

    while ($true) {
        $line = $reader.ReadLine()
        if ($null -eq $line) { break }
        if ($line.Length -eq 0) { continue }

        $notification = $line | ConvertFrom-Json
        if (-not $notification.state) { continue }

        $monitorIndex = $notification.state.monitors.focused
        $monitor = $notification.state.monitors.elements[$monitorIndex]
        if ($null -eq $monitor) { continue }

        $workspaceIndex = $monitor.workspaces.focused
        if ($null -eq $workspaceIndex) { continue }

        $key = "$monitorIndex/$workspaceIndex"
        if ($key -ne $previousKey) {
            if ($null -ne $previousKey) {
                $now = [DateTime]::UtcNow
                if (($now - $lastShown).TotalMilliseconds -gt 120) {
                    Show-Bar
                    $lastShown = $now
                }
            }
            $previousKey = $key
        }
    }

    $reader.Dispose()
    $pipe.Dispose()
    Start-Sleep -Milliseconds 500
}
