# @vicinae.schemaVersion 1
# @vicinae.title wallpaper-colors
param()
$km = "C:\Program Files\komorebi\bin\komorebic.exe"
$wall = (Get-ItemProperty "HKCU:\Control Panel\Desktop").Wallpaper
if (-not (Test-Path $wall)) { exit 0 }

$env:WALLPAPER_PATH = $wall
$raw = & uv run --with pillow --with colorthief python "C:\Users\Asus\.config\scripts\palette.py" 2>$null
if (-not $raw) { exit 0 }
$colors = $raw | ConvertFrom-Json

function Hex-Rgb($h) {
  $r = [Convert]::ToInt32($h.Substring(1, 2), 16)
  $g = [Convert]::ToInt32($h.Substring(3, 2), 16)
  $b = [Convert]::ToInt32($h.Substring(5, 2), 16)
  return @($r, $g, $b)
}

foreach ($kv in $colors.PSObject.Properties) {
  $rgb = Hex-Rgb $kv.Value
  & $km border-colour $rgb[0] $rgb[1] $rgb[2] -w $kv.Name 2>$null | Out-Null
}
& $km border-colour 158 8 8 -w unfocused-locked 2>$null | Out-Null
