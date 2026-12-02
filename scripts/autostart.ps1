# @vicinae.schemaVersion 1
# @vicinae.title autostart
param(
  [string]$Config = "$env:USERPROFILE\.config\komorebi\autostart.json"
)

$km = 'C:\Program Files\komorebi\bin\komorebic.exe'

function Call-Komorebi([string]$argLine) {
  if (-not (Test-Path $km)) { return }
  & cmd /c "`"$km`" $argLine" 2>$null | Out-Null
}

function Test-Window([string]$processName) {
  $p = Get-Process -Name $processName -ErrorAction SilentlyContinue |
    Where-Object { $_.MainWindowHandle -ne 0 } |
    Select-Object -First 1
  return [bool]$p
}

function Wait-Window([string]$processName, [int]$seconds) {
  $deadline = (Get-Date).AddSeconds($seconds)
  while ((Get-Date) -lt $deadline) {
    if (Test-Window $processName) { return $true }
    Start-Sleep -Milliseconds 300
  }
  return $false
}

function Route-Window([string]$processName, $workspace) {
  if ($null -eq $workspace) { return }
  if (-not (Test-Window $processName)) { return }
  Call-Komorebi "eager-focus $processName.exe"
  Call-Komorebi "move-to-workspace $workspace"
}

if (-not (Test-Path $Config)) { exit 0 }
$cfg = Get-Content -Raw $Config | ConvertFrom-Json

$delay = 0
if ($null -ne $cfg.delay_seconds) { $delay = [int]$cfg.delay_seconds }
if ($delay -gt 0) { Start-Sleep -Seconds $delay }

$origWs = $null
try { $origWs = (& cmd /c "`"$km`" query focused-workspace-index" 2>$null | Out-String).Trim() } catch { }

foreach ($app in $cfg.apps) {
  if (-not $app.enabled) { continue }

  $running = [bool](Get-Process -Name $app.process -ErrorAction SilentlyContinue)
  if ($running) {
    Route-Window $app.process $app.workspace
    continue
  }

  if ($app.args -and $app.args.Count -gt 0) {
    Start-Process -FilePath $app.path -ArgumentList $app.args
  } else {
    Start-Process -FilePath $app.path
  }

  if (Wait-Window $app.process 25) {
    Start-Sleep -Milliseconds 500
    Route-Window $app.process $app.workspace
  }
}

if ($origWs -match '^\d+$') {
  Call-Komorebi "focus-workspace $origWs"
}
