# @vicinae.schemaVersion 1
# @vicinae.title gestures
param(
  [switch]$Enable,
  [switch]$Disable,
  [switch]$Watch,
  [int]$Interval = 4
)

$key    = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\PrecisionTouchPad'
$dir    = "$env:USERPROFILE\.config\komorebi"
$backup = Join-Path $dir 'gestures-backup.json'
$state  = Join-Path $dir 'gestures-enabled'

# Value = (vk << 16) | mods. 65535 as gesture action means "custom shortcut".
# 3 fingers up/down: window actions. 3 fingers left/right stay native (alt-tab).
# 4 fingers left/right: workspace switching.
$targets = [ordered]@{
  # keybinds-helper: Minimize window | Свернуть активное окно | Minimize the active window
  'ThreeFingerUp'   = 0x007F0000   # F16: minimize window
  # keybinds-helper: Close window | Закрыть активное окно | Close the active window
  'ThreeFingerDown' = 0x007E0000   # F15: close window
  # keybinds-helper: Next workspace | Перейти на следующий workspace | Move to the next workspace
  'FourFingerLeft'  = 0x007C0000   # F13: workspace next (whkdrc)
  # keybinds-helper: Previous workspace | Перейти на предыдущий workspace | Move to the previous workspace
  'FourFingerRight' = 0x007D0000   # F14: workspace previous (whkdrc)
  # keybinds-helper: Toggle fullscreen | Включить или отключить полноэкранный режим активного окна | Toggle fullscreen for the active window
  'FourFingerUp'    = 0x00820000   # F19: fullscreen toggle
  # keybinds-helper: Toggle floating | Переключить окно между плиткой и плавающим режимом | Switch between tiled and floating
  'FourFingerDown'  = 0x00830000   # F20: tile/float toggle
}

# 3-finger tap custom shortcut uses a separate value pair: CustomThreeFingerTap=7
# means "custom shortcut", ThreeFingerTapEnabled=65535 selects custom mode.
$tapTargets = [ordered]@{
  'ThreeFingerTapEnabled'         = 65535
  'CustomThreeFingerTap'          = 7
  # keybinds-helper: Workspace overview | Открыть обзор рабочих столов | Open the workspace overview
  'CustomThreeFingerTapKeyParams' = 0x00800000   # F17: workspace overview (whkdrc)
}

# Plain flags that must be on for the swipes to fire at all.
$flags = @('ThreeFingerSlideEnabled', 'FourFingerSlideEnabled')

function Read-Value($name) {
  $v = Get-ItemProperty -Path $key -Name $name -ErrorAction SilentlyContinue
  if ($v) { [int]$v.$name } else { $null }
}

function Read-Backup {
  $h = [ordered]@{}
  if (-not (Test-Path $backup)) { return $h }
  try {
    $o = Get-Content -Raw $backup | ConvertFrom-Json
    foreach ($p in $o.PSObject.Properties) {
      $h[$p.Name] = @{ action = $p.Value.action; keyparams = $p.Value.keyparams }
    }
  } catch {
    $h = [ordered]@{}
  }
  return $h
}

function Save-Backup {
  $saved = Read-Backup
  $changed = $false
  foreach ($n in $targets.Keys) {
    if ($null -ne $saved[$n]) { continue }
    $saved[$n] = @{
      action    = (Read-Value $n)
      keyparams = (Read-Value "${n}KeyParams")
    }
    $changed = $true
  }
  foreach ($n in $flags) {
    if ($null -ne $saved[$n]) { continue }
    $saved[$n] = @{ action = (Read-Value $n); keyparams = $null }
    $changed = $true
  }
  foreach ($n in $tapTargets.Keys) {
    if ($null -ne $saved[$n]) { continue }
    $saved[$n] = @{ action = (Read-Value $n); keyparams = $null }
    $changed = $true
  }
  if ($changed) {
    $saved | ConvertTo-Json -Depth 3 | Set-Content -Path $backup -Encoding utf8
  }
}

function Restore-Backup {
  $saved = Read-Backup
  if ($saved.Count -eq 0) { return }
  foreach ($n in @($targets.Keys) + @('ThreeFingerLeft', 'ThreeFingerRight')) {
    $e = $saved[$n]
    if ($null -eq $e) { continue }
    if ($null -ne $e.action) {
      Set-ItemProperty -Path $key -Name $n -Value ([int]$e.action) -Type DWord
    } else {
      Remove-ItemProperty -Path $key -Name $n -ErrorAction SilentlyContinue
    }
    if ($null -ne $e.keyparams) {
      Set-ItemProperty -Path $key -Name "${n}KeyParams" -Value ([int]$e.keyparams) -Type DWord
    } else {
      Remove-ItemProperty -Path $key -Name "${n}KeyParams" -ErrorAction SilentlyContinue
    }
  }
  foreach ($n in $tapTargets.Keys) {
    $e = $saved[$n]
    if ($null -eq $e) { continue }
    if ($null -ne $e.action) {
      Set-ItemProperty -Path $key -Name $n -Value ([int]$e.action) -Type DWord
    } else {
      Remove-ItemProperty -Path $key -Name $n -ErrorAction SilentlyContinue
    }
  }
  foreach ($n in $flags) {
    $e = $saved[$n]
    if ($null -eq $e) { continue }
    if ($null -ne $e.action) {
      Set-ItemProperty -Path $key -Name $n -Value ([int]$e.action) -Type DWord
    } else {
      Remove-ItemProperty -Path $key -Name $n -ErrorAction SilentlyContinue
    }
  }
}

function Enable-Gestures {
  Save-Backup
  foreach ($n in $flags) {
    Set-ItemProperty -Path $key -Name $n -Value 65535 -Type DWord
  }
  foreach ($n in $targets.Keys) {
    Set-ItemProperty -Path $key -Name $n -Value 65535 -Type DWord
    Set-ItemProperty -Path $key -Name "${n}KeyParams" -Value ([int]$targets[$n]) -Type DWord
  }
  foreach ($n in $tapTargets.Keys) {
    Set-ItemProperty -Path $key -Name $n -Value ([int]$tapTargets[$n]) -Type DWord
  }
  Set-Content -Path $state -Value 'on' -Encoding utf8
  return $true
}

function Disable-Gestures {
  if (-not (Test-Path $backup)) { return $true }
  Restore-Backup
  Remove-Item -Path $state -ErrorAction SilentlyContinue
  return $true
}

function Komorebi-Running {
  [bool](Get-Process komorebi -ErrorAction SilentlyContinue)
}

if ($Enable)  { Enable-Gestures;  return }
if ($Disable) { Disable-Gestures; return }

if ($Watch) {
  while ($true) {
    try {
      if (Komorebi-Running) { Enable-Gestures } else { Disable-Gestures }
    } catch {
      # registry hiccup must not stop the daemon
    }
    Start-Sleep -Seconds $Interval
  }
}
