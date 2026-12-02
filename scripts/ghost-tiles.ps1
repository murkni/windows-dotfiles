#!/usr/bin/env pwsh
# @vicinae.schemaVersion 1
# @vicinae.title Ghost tiles watchdog
# @vicinae.keywords ["komorebi", "ghost", "tiles"]
# @vicinae.mode silent
[CmdletBinding()]
param(
    [int]$IntervalSec = 3,
    [int]$CooldownSec = 30,
    [ValidateSet('fix', 'log')][string]$Mode = 'fix'
)

$ErrorActionPreference = 'SilentlyContinue'
$komorebic = 'C:\Program Files\komorebi\bin\komorebic.exe'
$logFile = Join-Path $env:USERPROFILE '.config\scripts\ghost-tiles.log'

Add-Type @"
using System;
using System.Runtime.InteropServices;
public class GhostWin {
  [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
}
"@

function Write-Log($msg) {
    $line = '{0} {1}' -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $msg
    Add-Content -LiteralPath $logFile -Value $line -Encoding UTF8
    if ((Get-Item -LiteralPath $logFile).Length -gt 64KB) {
        $tail = Get-Content -LiteralPath $logFile -Tail 200
        Set-Content -LiteralPath $logFile -Value $tail -Encoding UTF8
    }
}

$mutex = New-Object System.Threading.Mutex($false, 'Global\komorebi_ghost_tiles_watchdog')
if (-not $mutex.WaitOne(0)) { return }
$cooldown = @{}

Write-Log 'watchdog started'

while ($true) {
    $stateRaw = & $komorebic state 2>$null
    if ($LASTEXITCODE -ne 0 -or -not $stateRaw) {
        Start-Sleep -Seconds $IntervalSec
        continue
    }

    try { $state = $stateRaw | ConvertFrom-Json } catch {
        Start-Sleep -Seconds $IntervalSec
        continue
    }

    $mon = $state.monitors.elements[$state.monitors.focused]
    if (-not $mon) { Start-Sleep -Seconds $IntervalSec; continue }
    $ws = $mon.workspaces.elements[$mon.workspaces.focused]
    if (-not $ws) { Start-Sleep -Seconds $IntervalSec; continue }

    # Do nothing while a window is maximized (tiling is suspended there)
    if ($ws.maximized_window) { Start-Sleep -Seconds $IntervalSec; continue }

    $containers = @($ws.containers.elements)
    $visible = @($containers | Where-Object {
        $_.windows.elements[0].rect.left -gt -30000 -and $_.windows.elements[0].rect.top -gt -30000
    })
    $ghosts = @($containers | Where-Object {
        $h = [IntPtr][int64]$_.windows.elements[0].hwnd
        [GhostWin]::IsIconic($h)
    })

    if ($ghosts.Count -eq 0 -or $visible.Count -eq 0) {
        Start-Sleep -Seconds $IntervalSec
        continue
    }

    foreach ($g in $ghosts) {
        $hwnd = [IntPtr][int64]$g.windows.elements[0].hwnd
        $exe = $g.windows.elements[0].exe
        $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
        if ($cooldown.ContainsKey($hwnd) -and ($now - $cooldown[$hwnd]) -lt $CooldownSec) { continue }
        $cooldown[$hwnd] = $now

        if ($Mode -eq 'log') {
            Write-Log ("ghost detected hwnd={0} exe={1} (log mode)" -f $hwnd, $exe)
            continue
        }

        # Manual workaround, automated: restore, focus, then komorebic minimize
        # (komorebic minimize removes the container and fires the Minimize event)
        [GhostWin]::ShowWindow($hwnd, 9) | Out-Null        # SW_RESTORE
        [GhostWin]::SetForegroundWindow($hwnd) | Out-Null
        Start-Sleep -Milliseconds 250
        & $komorebic eager-focus $exe 2>$null | Out-Null
        Start-Sleep -Milliseconds 150
        & $komorebic minimize 2>$null | Out-Null
        Write-Log ("ghost fixed hwnd={0} exe={1}" -f $hwnd, $exe)
    }

    Start-Sleep -Seconds $IntervalSec
}